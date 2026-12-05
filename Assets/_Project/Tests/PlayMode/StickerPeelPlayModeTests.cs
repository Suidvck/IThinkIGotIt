using System.Collections;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    /// <summary>
    /// PlayMode coverage for Sticker_Peel_And_Single_Route_v1 §2.2/§2.3:
    /// a sticker never comes loose while the car is parked/assembled in the workshop, but a hard impact
    /// while driving tears it off into a free physics sheet that really falls to the ground, and from that
    /// moment <see cref="CustomerSpecInspection"/> catches the real spec.
    /// </summary>
    public class StickerPeelPlayModeTests
    {
        private const string StickerPrefabPath = "Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab";

        [UnityTest]
        public IEnumerator ParkedCar_StickerStaysGlued_HardImpactPeelsItAndSheetFallsToGround()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            Assert.IsNotNull(workshop, "Vehicle_Sandbox must expose the workshop controller.");
            Assert.AreEqual(WorkshopMode.Build, workshop.CurrentMode, "The scene must start parked in the workshop build mode.");
            PartCatalogSO catalog = workshop.PartCatalog;
            Assert.IsNotNull(catalog);

            PartDataSO beamData = catalog.GetById("steel_beam");
            Assert.IsNotNull(beamData);

            GameObject partGo = Object.Instantiate(beamData.Prefab, new Vector3(0f, 4f, 0f), Quaternion.identity);
            ContraptionPart part = partGo.GetComponent<ContraptionPart>();
            part.Initialize("p_play_peel", beamData, "trait_overheat");
            part.SetBuildModeState();

            GameObject prefab = Resources.Load<GameObject>("PF_FakeSpecSticker");
            GameObject stickerGo;
            if (prefab != null)
            {
                stickerGo = Object.Instantiate(prefab, new Vector3(0f, 4.3f, 0f), Quaternion.identity);
            }
            else
            {
                stickerGo = new GameObject("PF_FakeSpecSticker_Test");
                stickerGo.transform.position = new Vector3(0f, 4.3f, 0f);
                BoxCollider box = stickerGo.AddComponent<BoxCollider>();
                box.size = new Vector3(0.26f, 0.16f, 0.02f);
                Rigidbody rb = stickerGo.AddComponent<Rigidbody>();
                rb.mass = 0.4f;
                stickerGo.AddComponent<FakeSpecSticker>();
            }

            FakeSpecSticker sticker = stickerGo.GetComponent<FakeSpecSticker>();
            Assert.IsNotNull(sticker, "The sticker prefab must carry FakeSpecSticker.cs.");
            sticker.Configure(FakeStickerGrade.AuthenticClaim100);

            Assert.IsTrue(sticker.TryApplyTo(part), "The sticker must stick to the part surface.");
            Assert.IsTrue(part.IsSpecHidden);
            Assert.IsFalse(sticker.IsSimulationRunning, "A parked workshop assembly must not count as driving.");

            // 2 s parked inside the workshop: physics runs, but the sheet must stay glued at 100%.
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(sticker.IsApplied, "A sticker must never come loose while the contraption is parked in the workshop.");
            Assert.AreEqual(100f, sticker.Adhesion, 0.5f, "Parked assembly must not grind the adhesive.");

            // A 12 m/s crash tears the cheap grade off -> free falling sheet.
            float startY = sticker.transform.position.y;
            Assert.IsTrue(sticker.ApplyImpactDamage(12f), "A 12 m/s impact must peel the standard grade sheet off.");
            Assert.IsFalse(part.IsSpecHidden, "The part's real spec must be visible again right after the peel.");
            Assert.IsFalse(sticker.GetComponent<Rigidbody>().isKinematic, "The peeled sheet must become a dynamic body immediately.");

            SpecCamouflageReport report = CustomerSpecInspection.EvaluateParts(new[] { part }, "contract_play_peel", forcedRoll: 0.01f);
            Assert.AreEqual(1, report.RiskPartCount);
            Assert.AreEqual(1, report.DetectedPartCount, "Once the sticker is gone the customer catches the spec.");
            StringAssert.Contains("ไม่ได้แปะสติ๊กเกอร์", report.BuildThaiSummary());

            // The part was hovering in this test rig, so take it away: the loose sheet must drop to the meadow.
            Object.Destroy(partGo);
            yield return new WaitForSeconds(1.8f);

            Assert.Less(sticker.transform.position.y, startY - 1.0f,
                $"The peeled sheet must really fall to the ground (started {startY:F2} m, now {sticker.transform.position.y:F2} m).");
            Assert.IsFalse(sticker.GetComponent<Rigidbody>().isKinematic, "The peeled sheet must stay a dynamic physics piece.");

            Object.Destroy(stickerGo);
            yield return null;
        }
    }
}
