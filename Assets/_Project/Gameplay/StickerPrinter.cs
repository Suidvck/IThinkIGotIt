using ITGI.Core;
using ITGI.Data;
using System.Collections.Generic;
using ITGI.Gameplay.Economy;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// 3D sticker printer standing on the workshop computer desk. Ordered from the workshop PC
    /// ("ปริ้นสติกเกอร์ปลอม" tab, 2 grades), it hisses out a physical fake spec sticker sheet onto the
    /// front output tray where the player can drag it with the physics hand.
    /// </summary>
    public class StickerPrinter : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private PartDataSO stickerPartData;
        [SerializeField] private Transform trayOutputPoint;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip printerPrintSfx;
        [SerializeField] private AudioClip rattleLooseSfx;
        [SerializeField] private AudioClip stickerPeelSfx;

        [Header("Tuning")]
        [SerializeField] private float printDuration = 0.55f;
        [SerializeField] private float ejectSpeed = 0.06f;

        private int printCount;
        private int printedInstanceCounter;
        private bool isPrinting;
        private float cooldownRemaining;
        private FakeSpecSticker lastPrinted;
        private ParticleSystem printPuff;
        private readonly List<Collider> ambientIgnoreColliders = new List<Collider>();

        public bool IsPrinting => isPrinting;
        public int PrintCount => printCount;
        public FakeSpecSticker LastPrinted => lastPrinted;
        public Transform TrayOutputPoint => trayOutputPoint;
        public PartDataSO StickerPartData => stickerPartData;
        public WorkshopController Controller => workshopController;
        public float CooldownRemaining => cooldownRemaining;

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }
        }

        public void ConfigureReferences(
            WorkshopController controller,
            PartDataSO stickerData,
            Transform trayPoint,
            AudioSource audioSource,
            AudioClip printClip)
        {
            workshopController = controller;
            stickerPartData = stickerData;
            trayOutputPoint = trayPoint;
            sfxSource = audioSource;
            printerPrintSfx = printClip;
        }

        /// <summary>Impact/peel feedback clips handed to every printed sheet (Sticker Peel v1 §2.3).</summary>
        public void ConfigureImpactAudio(AudioClip rattleClip, AudioClip peelClip)
        {
            rattleLooseSfx = rattleClip;
            stickerPeelSfx = peelClip;
        }

        public void ConfigureRuntime(PartDataSO stickerData, Transform trayPoint)
        {
            stickerPartData = stickerData;
            if (trayPoint != null) trayOutputPoint = trayPoint;
        }

        public int GetPriceFor(FakeStickerGrade grade) => Mathf.RoundToInt(FakeSpecSticker.GetPriceFor(grade));

        public bool CanAfford(FakeStickerGrade grade)
        {
            int price = GetPriceFor(grade);
            int money = workshopController != null ? workshopController.CurrentMoney : 0;
            return money >= price;
        }

        /// <summary>Called from the workshop computer "สั่งปริ้นสติกเกอร์" button for one of the 2 grades.</summary>
        public bool TryPrint(FakeStickerGrade grade)
        {
            return TryPrint(grade, out _);
        }

        public bool TryPrint(FakeStickerGrade grade, out FakeSpecSticker printed)
        {
            printed = null;

            if (isPrinting || cooldownRemaining > 0f)
            {
                EventBus.Publish(new WorkshopNotificationEvent("เครื่องปริ้นกำลังทำงาน รอสักครู่...", isWarning: true));
                return false;
            }

            if (stickerPartData == null)
            {
                EventBus.Publish(new WorkshopNotificationEvent("เครื่องปริ้นสติ๊กเกอร์ยังไม่ได้ติดตั้งม้วนสติ๊กเกอร์", isWarning: true));
                return false;
            }

            int price = GetPriceFor(grade);
            EconomyManager economy = workshopController != null ? workshopController.Economy : null;
            if (economy != null)
            {
                if (!economy.CanAfford(price) || !economy.TrySpend(price))
                {
                    EventBus.Publish(new WorkshopNotificationEvent($"เงินไม่พอสั่งปริ้นสติ๊กเกอร์ (ต้องใช้ ฿{price})", isWarning: true));
                    return false;
                }
            }

            Transform tray = trayOutputPoint != null ? trayOutputPoint : transform;
            Vector3 spawnPos = tray.position - tray.forward * 0.12f + Vector3.up * 0.012f;
            // Upright SM_FakeSticker puts its printed face on +Z; tilt -90 deg around X so the
            // ejected sheet lies flat face-up (+Y) on the desk tray instead of balancing on its edge.
            Quaternion spawnRot = tray.rotation * Quaternion.Euler(-90f, 0f, 0f);

            printedInstanceCounter++;
            LoosePhysicsPart loose = LoosePhysicsPart.CreateFromPartData(
                stickerPartData,
                $"fake_spec_sticker_{printedInstanceCounter}",
                null,
                spawnPos,
                spawnRot,
                null);

            if (loose == null)
            {
                EventBus.Publish(new WorkshopNotificationEvent("ปริ้นสติ๊กเกอร์ไม่สำเร็จ", isWarning: true));
                return false;
            }

            loose.name = $"FakeSpecSticker_{printedInstanceCounter}";
            IgnoreAmbientCollisions(loose);
            FakeSpecSticker sticker = loose.GetComponent<FakeSpecSticker>();
            if (sticker == null)
            {
                sticker = loose.gameObject.AddComponent<FakeSpecSticker>();
            }
            sticker.Configure(grade);
            sticker.ConfigureImpactAudio(rattleLooseSfx, stickerPeelSfx);

            Rigidbody body = loose.Body;
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            PlayPrintSfx();
            EmitPrintPuff(tray.position);

            printCount++;
            isPrinting = true;
            cooldownRemaining = printDuration + 0.35f;
            lastPrinted = sticker;

            if (isActiveAndEnabled)
            {
                StartCoroutine(EjectStickerRoutine(loose, tray));
            }
            else
            {
                FinishEject(loose, tray);
            }

            EventBus.Publish(new WorkshopNotificationEvent(
                $"ปริ้น {FakeSpecSticker.GetGradeDisplayName(grade)} ฿{price} ออกที่ถาดเครื่องปริ้นแล้ว — เดินไป [คลิกซ้ายค้าง] หยิบ"));
            return true;
        }

        /// <summary>
        /// The workshop computer's interaction box covers the whole desk surface (it is a big raycast
        /// target, not a real prop collider). A fresh sheet lying on the tray would start inside it and
        /// get depenetration-kicked off the desk, so sheets ignore that box (and the printer body) only.
        /// </summary>
        private void IgnoreAmbientCollisions(LoosePhysicsPart loose)
        {
            if (loose == null) return;

            Collider sheetCollider = loose.MainCollider != null ? loose.MainCollider : loose.GetComponent<Collider>();
            if (sheetCollider == null) return;

            if (ambientIgnoreColliders.Count == 0)
            {
                WorkshopComputer[] computers = FindObjectsByType<WorkshopComputer>(FindObjectsSortMode.None);
                for (int i = 0; i < computers.Length; i++)
                {
                    if (computers[i] == null) continue;
                    Collider[] cols = computers[i].GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (cols[c] != null && !ambientIgnoreColliders.Contains(cols[c])) ambientIgnoreColliders.Add(cols[c]);
                    }
                }

                Collider[] ownColliders = GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < ownColliders.Length; c++)
                {
                    if (ownColliders[c] != null && !ambientIgnoreColliders.Contains(ownColliders[c])) ambientIgnoreColliders.Add(ownColliders[c]);
                }
            }

            for (int i = 0; i < ambientIgnoreColliders.Count; i++)
            {
                Collider other = ambientIgnoreColliders[i];
                if (other != null && other != sheetCollider)
                {
                    Physics.IgnoreCollision(sheetCollider, other, true);
                }
            }
        }

        private System.Collections.IEnumerator EjectStickerRoutine(LoosePhysicsPart loose, Transform tray)
        {
            Vector3 start = loose.transform.position;
            Vector3 end = tray.position + Vector3.up * 0.012f;
            Quaternion targetRot = tray.rotation * Quaternion.Euler(-90f, 0f, 0f);
            float elapsed = 0f;

            while (elapsed < printDuration && loose != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / printDuration);
                t = t * t * (3f - 2f * t);
                loose.transform.position = Vector3.Lerp(start, end, t);
                loose.transform.rotation = Quaternion.Slerp(loose.transform.rotation, targetRot, t);
                yield return null;
            }

            FinishEject(loose, tray);
        }

        private void FinishEject(LoosePhysicsPart loose, Transform tray)
        {
            isPrinting = false;
            if (loose == null)
            {
                return;
            }

            loose.transform.position = tray.position + Vector3.up * 0.012f;
            loose.transform.rotation = tray.rotation * Quaternion.Euler(-90f, 0f, 0f);

            Rigidbody body = loose.Body;
            if (body != null)
            {
                body.isKinematic = false;
                body.useGravity = true;
                body.linearVelocity = tray.forward * ejectSpeed;
                body.angularVelocity = Vector3.zero;
                body.WakeUp();
            }
        }

        private void PlayPrintSfx()
        {
            if (printerPrintSfx == null)
            {
                return;
            }

            if (sfxSource != null)
            {
                sfxSource.transform.position = transform.position;
                sfxSource.PlayOneShot(printerPrintSfx, 0.9f);
            }
            else
            {
                AudioSource.PlayClipAtPoint(printerPrintSfx, transform.position, 0.9f);
            }
        }

        private void EmitPrintPuff(Vector3 worldPos)
        {
            if (printPuff == null)
            {
                GameObject puffObj = new GameObject("StickerPrinterPuff");
                puffObj.transform.SetParent(transform, false);
                puffObj.transform.position = worldPos;
                printPuff = puffObj.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = printPuff.main;
                main.startLifetime = 0.55f;
                main.startSpeed = 0.28f;
                main.startSize = 0.05f;
                main.startColor = new Color(0.96f, 0.96f, 0.94f, 0.55f);
                main.maxParticles = 24;
                main.playOnAwake = false;
                ParticleSystem.EmissionModule emission = printPuff.emission;
                emission.rateOverTime = 0f;
                ParticleSystem.ShapeModule shape = printPuff.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 22f;
                shape.radius = 0.05f;
            }

            printPuff.transform.position = worldPos;
            printPuff.Clear();
            printPuff.Emit(10);
        }
    }
}
