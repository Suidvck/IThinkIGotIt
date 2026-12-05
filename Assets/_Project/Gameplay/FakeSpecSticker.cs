using ITGI.Core;
using ITGI.Data;
using ITGI.Simulation;
using ITGI.Simulation.Defects;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Two counterfeit grades printed on the workshop 3D sticker printer.
    /// Applied on a welded contraption part to camouflage its real (black market) spec from customers.
    /// </summary>
    public enum FakeStickerGrade
    {
        AuthenticClaim100 = 0,
        PremiumForgedMot = 1
    }

    /// <summary>
    /// Fake spec sticker prop: printed at the 3D StickerPrinter tray, picked up & dragged with the
    /// physics hand (Hold LMB / E) exactly like a vehicle part, then slapped onto a welded part with
    /// [Z]. While applied it locks to the part surface (+Z face along the surface normal, pushed out
    /// 0.008 m against Z-fighting), sets <see cref="ContraptionPart.IsSpecHidden"/> = true, stores the
    /// camouflage effectiveness, and moves/rotates together with the vehicle. [X] peels it back off.
    /// </summary>
    public class FakeSpecSticker : MonoBehaviour
    {
        public const float AuthenticClaimPrice = 15;
        public const float PremiumForgedMotPrice = 25;
        public const float AuthenticClaimHideChance = 0.85f;
        public const float PremiumForgedMotHideChance = 0.95f;
        public const float SurfaceOffsetMeters = 0.008f;

        // --- Sticker_Peel_And_Single_Route_v1 §2: adhesion / peel-while-driving ---
        public const float MaxAdhesion = 100f;
        public const float AuthenticImpactThreshold = 4.5f;
        public const float PremiumImpactThreshold = 6.5f;
        public const float ImpactDamageMultiplier = 14f;
        public const float AuthenticGradeMultiplier = 1.0f;
        public const float PremiumGradeMultiplier = 0.6f;
        public const float ImpactCooldownSeconds = 0.35f;
        public const float VibrationSpeedThreshold = 7f;
        public const float VibrationAngularThreshold = 2.2f;
        public const float VibrationDamagePerSecond = 10f;
        public const float LooseWarningThreshold = 50f;
        public const float RattleSfxCooldownSeconds = 4f;
        public const string LooseWarningThai = "สติ๊กเกอร์เริ่มเผยอ! ขับระวังกระแทก";
        public const string PeeledThai = "สติ๊กเกอร์หลุดแล้ว! ลูกค้าจะจับสเปกได้";

        [Header("Grade & Camouflage")]
        [SerializeField] private FakeStickerGrade grade = FakeStickerGrade.AuthenticClaim100;
        [SerializeField] private float camouflageEffectiveness = AuthenticClaimHideChance;
        [SerializeField] private int heatReductionBonus = 0;
        [SerializeField] private bool isApplied;
        [SerializeField] private string appliedPartInstanceId = string.Empty;

        [Header("Adhesion (Sticker Peel v1)")]
        [SerializeField] private float adhesion = MaxAdhesion;
        [SerializeField] private bool peeledWhileDriving;

        private Rigidbody cachedBody;
        private Collider cachedCollider;
        private ContraptionPart appliedPart;
        private Rigidbody appliedPartBody;
        private Quaternion appliedBaseLocalRotation = Quaternion.identity;
        private float impactCooldownRemaining;
        private float rattleSfxCooldownRemaining;
        private bool looseWarningIssued;
        private float wobbleTime;
        private Vector3 lastPartVelocity;
        private bool hasLastPartVelocity;
        private SimulationManager cachedSimulation;
        private WorkshopController cachedWorkshop;

        [Header("Impact feedback audio")]
        [SerializeField] private AudioClip rattleLooseSfx;
        [SerializeField] private AudioClip peelOffSfx;

        public FakeStickerGrade Grade => grade;
        public float CamouflageEffectiveness => camouflageEffectiveness;
        public float Adhesion => adhesion;
        public float MaxAdhesionForGrade => MaxAdhesion;
        public bool IsLoose => isApplied && adhesion <= LooseWarningThreshold;
        public bool PeeledWhileDriving => peeledWhileDriving;
        public float ImpactThreshold => GetImpactThresholdFor(grade);
        public float GradeDamageMultiplier => GetGradeMultiplierFor(grade);
        public bool IsSpecHidden => isApplied;
        public bool IsApplied => isApplied;
        public int HeatReductionBonus => heatReductionBonus;
        public string AppliedPartInstanceId => appliedPartInstanceId;
        public ContraptionPart AppliedPart => appliedPart;
        public int Price => Mathf.RoundToInt(GetPriceFor(grade));
        public string GradeDisplayName => GetGradeDisplayName(grade);

        public static float GetPriceFor(FakeStickerGrade stickerGrade) =>
            stickerGrade == FakeStickerGrade.PremiumForgedMot ? PremiumForgedMotPrice : AuthenticClaimPrice;

        public static float GetHideChanceFor(FakeStickerGrade stickerGrade) =>
            stickerGrade == FakeStickerGrade.PremiumForgedMot ? PremiumForgedMotHideChance : AuthenticClaimHideChance;

        /// <summary>Impact speed (m/s) that starts eating this grade's adhesion — premium tolerates harder hits.</summary>
        public static float GetImpactThresholdFor(FakeStickerGrade stickerGrade) =>
            stickerGrade == FakeStickerGrade.PremiumForgedMot ? PremiumImpactThreshold : AuthenticImpactThreshold;

        /// <summary>Adhesion loss multiplier per m/s above the threshold — premium forgery loses 40% less.</summary>
        public static float GetGradeMultiplierFor(FakeStickerGrade stickerGrade) =>
            stickerGrade == FakeStickerGrade.PremiumForgedMot ? PremiumGradeMultiplier : AuthenticGradeMultiplier;

        /// <summary>Injected by the sticker printer so impact peel feedback can play the Art SFX.</summary>
        public void ConfigureImpactAudio(AudioClip rattleClip, AudioClip peelClip)
        {
            if (rattleClip != null) rattleLooseSfx = rattleClip;
            if (peelClip != null) peelOffSfx = peelClip;
        }

        /// <summary>
        /// True only while the contraption is being driven (Simulate mode). The sticker must never come
        /// loose while the player is still assembling it inside the workshop.
        /// </summary>
        public bool IsSimulationRunning
        {
            get
            {
                if (cachedSimulation == null)
                {
                    cachedSimulation = FindFirstObjectByType<SimulationManager>();
                }
                if (cachedSimulation != null)
                {
                    return cachedSimulation.CurrentMode == WorkshopMode.Simulate;
                }

                if (cachedWorkshop == null)
                {
                    cachedWorkshop = FindFirstObjectByType<WorkshopController>();
                }
                return cachedWorkshop != null && cachedWorkshop.CurrentMode == WorkshopMode.Simulate;
            }
        }

        /// <summary>
        /// Applies one impact of the given speed (m/s) to the adhesion. Returns true when the impact
        /// peels the sticker off entirely. Public + deterministic so tests can drive it without physics.
        /// </summary>
        public bool ApplyImpactDamage(float impactSpeed)
        {
            if (!isApplied || impactSpeed <= 0f)
            {
                return false;
            }

            float threshold = ImpactThreshold;
            if (impactSpeed <= threshold)
            {
                return false;
            }

            float damage = (impactSpeed - threshold) * ImpactDamageMultiplier * GradeDamageMultiplier;
            RemoveAdhesion(damage);
            return !isApplied;
        }

        /// <summary>
        /// External adhesion loss (route events such as rain, a wobbling wheel or a photographer).
        /// Never bypasses the normal peel rules — the sheet still detaches only when it reaches 0%.
        /// </summary>
        public bool ApplyAdhesionLoss(float amount)
        {
            if (!isApplied || amount <= 0f)
            {
                return false;
            }

            RemoveAdhesion(amount);
            return !isApplied;
        }

        /// <summary>
        /// Applies continuous vibration damage for one frame of rough driving. Only the rough-road case
        /// from the spec counts: fast part speed together with hard Y jitter / high angular velocity.
        /// </summary>
        public bool ApplyVibrationDamage(float deltaSeconds, float partSpeed, float angularSpeed)
        {
            if (!isApplied || deltaSeconds <= 0f)
            {
                return false;
            }

            if (partSpeed <= VibrationSpeedThreshold && angularSpeed <= VibrationAngularThreshold)
            {
                return false;
            }

            RemoveAdhesion(VibrationDamagePerSecond * deltaSeconds * GradeDamageMultiplier);
            return !isApplied;
        }

        private void RemoveAdhesion(float amount)
        {
            if (!isApplied || amount <= 0f)
            {
                return;
            }

            adhesion = Mathf.Clamp(adhesion - amount, 0f, MaxAdhesion);

            if (adhesion <= LooseWarningThreshold && !looseWarningIssued && adhesion > 0f)
            {
                looseWarningIssued = true;
                PlayImpactClip(rattleLooseSfx, 0.55f);
                rattleSfxCooldownRemaining = RattleSfxCooldownSeconds;
                EventBus.Publish(new WorkshopNotificationEvent(LooseWarningThai, isWarning: true));
            }

            if (adhesion <= 0f)
            {
                DetachFromImpact();
            }
        }

        public static string GetGradeDisplayName(FakeStickerGrade stickerGrade) =>
            stickerGrade == FakeStickerGrade.PremiumForgedMot
                ? "สติ๊กเกอร์ \"เกรดพรีเมียม / มอก. ปลอม\""
                : "สติ๊กเกอร์ \"แท้ศูนย์ 100%\"";

        public static string GetGradeShortTag(FakeStickerGrade stickerGrade) =>
            stickerGrade == FakeStickerGrade.PremiumForgedMot ? "มอก. ปลอม" : "แท้ศูนย์ 100%";

        private void Awake()
        {
            cachedBody = GetComponent<Rigidbody>();
            cachedCollider = GetComponent<Collider>();
        }

        private void OnDestroy()
        {
            UnsubscribeAppliedPart();
        }

        private void Update()
        {
            if (impactCooldownRemaining > 0f)
            {
                impactCooldownRemaining = Mathf.Max(0f, impactCooldownRemaining - Time.deltaTime);
            }

            if (rattleSfxCooldownRemaining > 0f)
            {
                rattleSfxCooldownRemaining = Mathf.Max(0f, rattleSfxCooldownRemaining - Time.deltaTime);
            }

            if (!isApplied)
            {
                return;
            }

            UpdateLooseWobble();

            if (!IsSimulationRunning)
            {
                return;
            }

            // Rough-road vibration: a fast + shaking vehicle grinds the adhesive loose over time.
            Rigidbody partBody = ResolveAppliedPartBody();
            if (partBody != null)
            {
                float speed = partBody.linearVelocity.magnitude;
                float angularSpeed = partBody.angularVelocity.magnitude;
                float verticalJitter = hasLastPartVelocity
                    ? Mathf.Abs(partBody.linearVelocity.y - lastPartVelocity.y)
                    : 0f;

                lastPartVelocity = partBody.linearVelocity;
                hasLastPartVelocity = true;

                if (speed > VibrationSpeedThreshold && (verticalJitter > 0.55f || angularSpeed > VibrationAngularThreshold))
                {
                    ApplyVibrationDamage(Time.deltaTime, speed, angularSpeed);
                }
            }

            // Gentle re-rattle reminder while the sheet is already lifting.
            if (isApplied && adhesion <= LooseWarningThreshold && rattleSfxCooldownRemaining <= 0f)
            {
                PlayImpactClip(rattleLooseSfx, 0.45f);
                rattleSfxCooldownRemaining = RattleSfxCooldownSeconds;
            }
        }

        private void UpdateLooseWobble()
        {
            if (adhesion > LooseWarningThreshold || adhesion <= 0f)
            {
                transform.localRotation = appliedBaseLocalRotation;
                return;
            }

            // 1%..50%: the sheet starts lifting and fluttering, stronger as it gets looser.
            float looseness = 1f - (adhesion / LooseWarningThreshold);
            wobbleTime += Time.deltaTime * (6f + looseness * 10f);
            float amplitude = 1.2f + looseness * 4.5f;
            Quaternion flutter = Quaternion.Euler(
                Mathf.Sin(wobbleTime) * amplitude,
                0f,
                Mathf.Cos(wobbleTime * 1.37f) * amplitude * 0.6f);
            transform.localRotation = appliedBaseLocalRotation * flutter;
            transform.localPosition = GetAppliedLocalPosition() + Vector3.up * (0.004f * looseness);
        }

        private Vector3 appliedBaseLocalPosition;

        private Vector3 GetAppliedLocalPosition() => appliedBaseLocalPosition;

        public void Configure(FakeStickerGrade stickerGrade)
        {
            grade = stickerGrade;
            camouflageEffectiveness = GetHideChanceFor(stickerGrade);
            heatReductionBonus = stickerGrade == FakeStickerGrade.PremiumForgedMot ? 1 : 0;
        }

        /// <summary>
        /// Locks this sticker onto the nearest surface of a welded contraption part. The printed face
        /// (+Z) follows the surface normal, pushed 0.008 m outwards to avoid Z-fighting, and the sticker
        /// becomes a child of the part so it drives/rolls together with the vehicle.
        /// </summary>
        public bool TryApplyTo(ContraptionPart target)
        {
            if (target == null || isApplied)
            {
                return false;
            }

            Vector3 stickerCenter = transform.position;
            Collider[] partsColliders = target.Colliders;

            bool hasSurface = false;
            float bestDistSq = float.MaxValue;
            Vector3 surfacePoint = target.transform.position;
            Vector3 surfaceNormal = target.transform.up;

            if (partsColliders != null)
            {
                for (int i = 0; i < partsColliders.Length; i++)
                {
                    Collider col = partsColliders[i];
                    if (col == null || !col.enabled)
                    {
                        continue;
                    }

                    Vector3 closest = col.ClosestPoint(stickerCenter);
                    float distSq = (closest - stickerCenter).sqrMagnitude;
                    if (distSq >= bestDistSq)
                    {
                        continue;
                    }

                    Vector3 outward = stickerCenter - closest;
                    Vector3 normal = outward.sqrMagnitude > 0.000001f
                        ? outward.normalized
                        : (stickerCenter - target.transform.position).normalized;

                    if (normal.sqrMagnitude < 0.0001f)
                    {
                        normal = target.transform.up;
                    }

                    bestDistSq = distSq;
                    surfacePoint = closest;
                    surfaceNormal = normal;
                    hasSurface = true;
                }
            }

            if (!hasSurface)
            {
                surfaceNormal = target.transform.up;
                surfacePoint = target.transform.position + surfaceNormal * 0.25f;
            }

            Vector3 faceForward = surfaceNormal.normalized;
            Vector3 upHint = Mathf.Abs(Vector3.Dot(faceForward, target.transform.up)) > 0.92f
                ? target.transform.forward
                : target.transform.up;
            Quaternion faceRotation = Quaternion.LookRotation(faceForward, upHint);

            cachedBody = cachedBody != null ? cachedBody : GetComponent<Rigidbody>();
            cachedCollider = cachedCollider != null ? cachedCollider : GetComponent<Collider>();

            if (cachedBody != null)
            {
                cachedBody.linearVelocity = Vector3.zero;
                cachedBody.angularVelocity = Vector3.zero;
                cachedBody.isKinematic = true;
                cachedBody.useGravity = false;
                cachedBody.detectCollisions = false;
                cachedBody.interpolation = RigidbodyInterpolation.None;
            }

            if (cachedCollider != null)
            {
                cachedCollider.enabled = false;
            }

            transform.SetParent(target.transform, worldPositionStays: true);
            transform.position = surfacePoint + faceForward * SurfaceOffsetMeters;
            transform.rotation = faceRotation;
            transform.localScale = Vector3.one;

            appliedPart = target;
            appliedPartInstanceId = target.InstanceId;
            isApplied = true;

            // Fresh slap = a fresh, fully glued sheet (re-applying a peeled sheet glues it again).
            adhesion = MaxAdhesion;
            peeledWhileDriving = false;
            looseWarningIssued = false;
            impactCooldownRemaining = 0f;
            rattleSfxCooldownRemaining = 0f;
            appliedBaseLocalRotation = transform.localRotation;
            appliedBaseLocalPosition = transform.localPosition;
            appliedPartBody = null;
            hasLastPartVelocity = false;
            SubscribeAppliedPart();

            target.SetSpecHidden(true, camouflageEffectiveness, GetGradeShortTag(grade));

            EventBus.Publish(new WorkshopNotificationEvent(
                $"แปะ {GradeDisplayName} ทับ {GetPartName(target)} แล้ว — ซ่อนสเปกจริง {Mathf.RoundToInt(camouflageEffectiveness * 100f)}%"));
            return true;
        }

        /// <summary>Peels the sticker off, restoring the part's real spec and flinging the sheet loose.</summary>
        public bool Peel()
        {
            if (!isApplied)
            {
                return false;
            }

            ReleaseFromPart(flingForward: true);
            EventBus.Publish(new WorkshopNotificationEvent("ลอกสติ๊กเกอร์ปลอมออกแล้ว — สเปกจริงกลับมาโผล่"));
            return true;
        }

        /// <summary>
        /// Adhesion hit 0% while driving: the sheet lets go on its own, becomes a free physics piece that
        /// falls to the ground (the player can walk over, grab it and slap it back on with [Z]), and the
        /// part's real spec becomes visible to <see cref="ITGI.Gameplay.Contracts.CustomerSpecInspection"/>.
        /// </summary>
        public bool DetachFromImpact()
        {
            if (!isApplied)
            {
                return false;
            }

            ReleaseFromPart(flingForward: true);
            peeledWhileDriving = true;
            PlayImpactClip(peelOffSfx, 0.75f);
            EventBus.Publish(new WorkshopNotificationEvent(PeeledThai, isWarning: true));
            return true;
        }

        private void ReleaseFromPart(bool flingForward)
        {
            ContraptionPart part = appliedPart;
            if (part != null)
            {
                part.SetSpecHidden(false, 0f, null);
            }

            UnsubscribeAppliedPart();
            transform.localRotation = appliedBaseLocalRotation;
            transform.SetParent(null, worldPositionStays: true);

            cachedBody = cachedBody != null ? cachedBody : GetComponent<Rigidbody>();
            cachedCollider = cachedCollider != null ? cachedCollider : GetComponent<Collider>();

            if (cachedBody != null)
            {
                cachedBody.interpolation = RigidbodyInterpolation.Interpolate;
                cachedBody.isKinematic = false;
                cachedBody.useGravity = true;
                cachedBody.detectCollisions = true;
                cachedBody.linearVelocity = flingForward
                    ? transform.forward * 0.7f + Vector3.up * 0.6f
                    : Vector3.up * 0.35f;
                cachedBody.angularVelocity = new Vector3(0f, 2.5f, 1.5f);
                cachedBody.WakeUp();
            }

            if (cachedCollider != null)
            {
                cachedCollider.enabled = true;
            }

            isApplied = false;
            appliedPart = null;
            appliedPartInstanceId = string.Empty;
            appliedPartBody = null;
            hasLastPartVelocity = false;
        }

        private void SubscribeAppliedPart()
        {
            if (appliedPart == null)
            {
                return;
            }

            appliedPart.ImpactOccurred -= HandleAppliedPartImpact;
            appliedPart.ImpactOccurred += HandleAppliedPartImpact;
        }

        private void UnsubscribeAppliedPart()
        {
            if (appliedPart != null)
            {
                appliedPart.ImpactOccurred -= HandleAppliedPartImpact;
            }
        }

        private void HandleAppliedPartImpact(ContraptionPart part, float impulseMagnitude)
        {
            if (!isApplied || impactCooldownRemaining > 0f || !IsSimulationRunning)
            {
                return;
            }

            // collision.impulse is N*s, so impulse / mass gives the impact speed change in m/s.
            Rigidbody body = ResolveAppliedPartBody();
            float mass = body != null ? Mathf.Max(0.05f, body.mass) : 1f;
            float impactSpeed = impulseMagnitude / mass;

            impactCooldownRemaining = ImpactCooldownSeconds;
            ApplyImpactDamage(impactSpeed);
        }

        private Rigidbody ResolveAppliedPartBody()
        {
            if (appliedPartBody != null)
            {
                return appliedPartBody;
            }

            if (appliedPart != null)
            {
                appliedPartBody = appliedPart.Rigidbody;
                if (appliedPartBody == null)
                {
                    appliedPartBody = appliedPart.GetComponentInParent<Rigidbody>();
                }
            }

            return appliedPartBody;
        }

        private void PlayImpactClip(AudioClip clip, float volume)
        {
            if (clip == null)
            {
                return;
            }

            AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }

        public static FakeSpecSticker FindAppliedOnPart(ContraptionPart part)
        {
            if (part == null)
            {
                return null;
            }

            FakeSpecSticker[] stickers = part.GetComponentsInChildren<FakeSpecSticker>(true);
            for (int i = 0; i < stickers.Length; i++)
            {
                if (stickers[i] != null && stickers[i].IsApplied)
                {
                    return stickers[i];
                }
            }

            return null;
        }

        public static int CountAppliedOnPart(ContraptionPart part)
        {
            if (part == null)
            {
                return 0;
            }

            int count = 0;
            FakeSpecSticker[] stickers = part.GetComponentsInChildren<FakeSpecSticker>(true);
            for (int i = 0; i < stickers.Length; i++)
            {
                if (stickers[i] != null && stickers[i].IsApplied)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>True when the customer can still see a real problem (smoke / broken part) through the sticker.</summary>
        public static bool HasVisibleDefect(ContraptionPart part)
        {
            if (part == null)
            {
                return false;
            }

            DefectCueController cue = part.GetComponentInChildren<DefectCueController>(true);
            return cue != null && cue.IsSmokeActive;
        }

        private static string GetPartName(ContraptionPart part)
        {
            if (part == null)
            {
                return "ชิ้นส่วน";
            }

            return part.PartData != null ? part.PartData.DisplayName : part.InstanceId;
        }
    }
}
