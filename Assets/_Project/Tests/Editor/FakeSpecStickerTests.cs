using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Simulation;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITGI.Tests.Editor
{
    public class FakeSpecStickerTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab";
        private const string StickerTexturePath = "Assets/_Project/Art/Textures/Painterly/Tex_FakeSpecSticker.png";

        [SetUp]
        public void SetUp() => EventBus.ClearAll();

        [TearDown]
        public void TearDown() => EventBus.ClearAll();

        [Test]
        public void FakeStickerArtAssets_PrinterModelStickerModelTextureAndSfx_AreInstalled()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/SM_StickerPrinter.fbx"),
                "SM_StickerPrinter.fbx must exist in Art/Models.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/SM_FakeSticker.fbx"),
                "SM_FakeSticker.fbx must exist in Art/Models.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(StickerTexturePath),
                "Tex_FakeSpecSticker.png must exist.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX_PrinterPrint.wav"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX_StickerSlap.wav"));

            TextureImporter importer = AssetImporter.GetAtPath(StickerTexturePath) as TextureImporter;
            Assert.IsNotNull(importer);
            Assert.IsTrue(importer.sRGBTexture, "Fake sticker texture must import as sRGB.");
            Assert.IsTrue(importer.alphaIsTransparency, "Fake sticker texture must use AlphaIsTransparency.");
            Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode, "Fake sticker texture must be Clamp wrapped.");
        }

        [Test]
        public void FakeStickerPrefab_HasPhysicsBodyFakeStickerComponentAndMappedMaterialSlots()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "PF_FakeSpecSticker.prefab must be generated from SM_FakeSticker.fbx.");
            Assert.IsNotNull(prefab.GetComponent<Rigidbody>(), "Sticker must have a Rigidbody so the hand drag physics works.");
            Assert.IsNotNull(prefab.GetComponent<BoxCollider>(), "Sticker must have a BoxCollider to be grabbed.");
            Assert.IsNotNull(prefab.GetComponent<FakeSpecSticker>(), "Sticker prefab must carry FakeSpecSticker.cs.");

            MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.Greater(renderers.Length, 0, "Sticker prefab must render the SM_FakeSticker mesh.");

            bool foundFace = false;
            bool foundPaper = false;
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] mats = renderers[r].sharedMaterials;
                for (int s = 0; s < mats.Length; s++)
                {
                    Material mat = mats[s];
                    if (mat == null) continue;
                    if (mat.name.Contains("FakeStickerFace"))
                    {
                        foundFace = true;
                        Assert.IsTrue(mat.HasProperty("_BaseMap"), "Face material must expose _BaseMap.");
                        Texture baseMap = mat.GetTexture("_BaseMap");
                        Assert.IsNotNull(baseMap, "Face material must use Tex_FakeSpecSticker.png as _BaseMap.");
                        StringAssert.Contains("FakeSpecSticker", baseMap.name);
                    }
                    else if (mat.name.Contains("StickerPaper"))
                    {
                        foundPaper = true;
                        if (mat.HasProperty("_BaseColor"))
                        {
                            Color cream = mat.GetColor("_BaseColor");
                            Assert.Greater(cream.r, 0.85f, "Paper material must be a cream paper tone.");
                            Assert.Greater(cream.g, 0.80f);
                        }
                    }
                }
            }

            Assert.IsTrue(foundFace, "Slot Mat_FakeSticker_Face must resolve to the printed fake spec texture material.");
            Assert.IsTrue(foundPaper, "Slot Mat_Sticker_Paper must resolve to the cream paper material.");
        }

        [Test]
        public void StickerPartData_IsNonCatalogFreeSheetOfPaper()
        {
            PartDataSO data = AssetDatabase.LoadAssetAtPath<PartDataSO>("Assets/_Project/Data/PartData_FakeSpecSticker.asset");
            Assert.IsNotNull(data, "PartData_FakeSpecSticker.asset must exist for spawning loose sticker sheets.");
            Assert.AreEqual("fake_spec_sticker", data.PartId);
            Assert.IsTrue(data.DisplayName.Contains("สติ๊กเกอร์"), $"Sticker display name must be Thai, got: {data.DisplayName}");
            Assert.IsNotNull(data.Prefab, "Sticker part data must point at PF_FakeSpecSticker.prefab.");
            Assert.IsFalse(data.CanBeWelded, "Sticker sheets must not be weldable as vehicle structure.");

            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNull(catalog.GetById("fake_spec_sticker"), "Sticker must stay out of the 24-part hardware catalog.");
        }

        [Test]
        public void VehicleSandbox_HasPrinterOnComputerDesk_TrayPoint_AndThirdComputerTab()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            StickerPrinter printer = null;
            StickerPrinter[] printers = Object.FindObjectsByType<StickerPrinter>(FindObjectsSortMode.None);
            Assert.AreEqual(1, printers.Length, "Vehicle_Sandbox must contain exactly one 3D StickerPrinter.");
            printer = printers[0];

            Assert.IsNotNull(printer.TrayOutputPoint, "Printer must expose a paper output tray point.");
            Assert.IsNotNull(printer.StickerPartData, "Printer must be loaded with the fake sticker PartDataSO.");

            Transform desk = FindByName(scene.GetRootGameObjects(), "WorkshopComputerDesk");
            Assert.IsNotNull(desk, "WorkshopComputerDesk must exist.");
            Assert.Less(Vector3.Distance(printer.transform.position, desk.position), 2.0f,
                "Sticker printer must stand on/next to the workshop computer desk.");

            Transform printerModel = FindByName(scene.GetRootGameObjects(), "SM_StickerPrinter");
            Assert.IsNotNull(printerModel, "SM_StickerPrinter.fbx model must be placed inside the workshop bay.");

            // Printer must face the player standing in front of the desk: the FBX paper slot + 3-button
            // panel sit on model local +Z, which is already the desk-local +Z side where the player stands.
            Vector3 paperFaceDir = printer.transform.forward;
            Vector3 deskForward = desk.forward;
            paperFaceDir.y = 0f;
            deskForward.y = 0f;
            Assert.Greater(Vector3.Dot(paperFaceDir.normalized, deskForward.normalized), 0.9f,
                $"Printer paper slot/buttons must face the player side of the desk (dot={Vector3.Dot(paperFaceDir.normalized, deskForward.normalized):F2}).");

            // Output tray must sit OUTSIDE the solid collider so the printed sheet is never stuck inside it.
            Transform tray = printer.TrayOutputPoint;
            BoxCollider solid = null;
            BoxCollider[] colliders = printer.GetComponentsInChildren<BoxCollider>(true);
            for (int c = 0; c < colliders.Length; c++)
            {
                if (colliders[c].gameObject.name.Contains("Printer_SolidCollider")) solid = colliders[c];
            }
            Assert.IsNotNull(solid, "Printer_SolidCollider must exist.");
            Assert.IsFalse(IsInsideColliderBox(solid, tray.position),
                "Sticker tray point must be outside the printer solid collider box.");

            WorkshopComputerTerminalUI terminal = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();
            Assert.IsNotNull(terminal, "Workshop PC terminal UI must exist.");

            SerializedObject so = new SerializedObject(terminal);
            Assert.IsNotNull(so.FindProperty("stickerMainTabButton").objectReferenceValue, "3rd tab 'ปริ้นสติ๊กเกอร์ปลอม' button must be wired.");
            Assert.IsNotNull(so.FindProperty("stickerPanelRoot").objectReferenceValue, "Sticker printing panel must be wired.");
            Assert.AreEqual(2, so.FindProperty("stickerRows").arraySize, "Sticker tab must offer exactly 2 counterfeit grades.");

            string[] names = { FakeSpecSticker.GetGradeDisplayName(FakeStickerGrade.AuthenticClaim100), FakeSpecSticker.GetGradeDisplayName(FakeStickerGrade.PremiumForgedMot) };
            Assert.IsTrue(names[0].Contains("แท้ศูนย์ 100%"));
            Assert.IsTrue(names[1].Contains("มอก. ปลอม"));
        }

        [Test]
        public void FakeSpecSticker_ApplyLocksToSurfaceAndSetsIsSpecHidden_ThenPeelRestores()
        {
            GameObject host = new GameObject("StickerApplyTest");
            GameObject stickerObj = new GameObject("StickerSheet");
            try
            {
                host.AddComponent<Rigidbody>();
                BoxCollider hostCol = host.AddComponent<BoxCollider>();
                hostCol.size = new Vector3(1f, 1f, 1f);
                ContraptionPart part = host.AddComponent<ContraptionPart>();
                PartDataSO partData = AssetDatabase.LoadAssetAtPath<PartDataSO>("Assets/_Project/Data/Parts/Part_MetalPlate.asset");
                part.Initialize("bm_part_1", partData, "trait_overheat");

                stickerObj.transform.position = new Vector3(0.2f, 0.55f, 0.1f);
                stickerObj.AddComponent<BoxCollider>().size = new Vector3(0.26f, 0.01f, 0.16f);
                stickerObj.AddComponent<Rigidbody>().mass = 0.4f;
                FakeSpecSticker sticker = stickerObj.AddComponent<FakeSpecSticker>();
                sticker.Configure(FakeStickerGrade.PremiumForgedMot);

                Assert.AreEqual(0.95f, sticker.CamouflageEffectiveness, 0.0001f);
                Assert.AreEqual(25, sticker.Price);
                Assert.IsFalse(part.IsSpecHidden);

                Assert.IsTrue(sticker.TryApplyTo(part), "Sticker must apply onto the welded part surface.");

                Assert.IsTrue(part.IsSpecHidden, "IsSpecHidden must become true after slapping the sticker on.");
                Assert.AreEqual(0.95f, part.CamouflageEffectiveness, 0.0001f);
                Assert.IsTrue(sticker.IsApplied);
                Assert.AreSame(host.transform, sticker.transform.parent, "Applied sticker must be a child of the part so it drives with the car.");
                Assert.AreEqual("bm_part_1", sticker.AppliedPartInstanceId);

                // Pressed onto the +Y top face, pushed out 0.008m along the surface normal, face (+Z) pointing outward.
                Assert.AreEqual(0.508f, sticker.transform.position.y, 0.02f, "Sticker must sit 0.008m above the part surface.");
                Assert.Greater(Vector3.Dot(sticker.transform.forward, Vector3.up), 0.9f, "Sticker printed face (+Z) must follow the surface normal.");

                Rigidbody stickerBody = stickerObj.GetComponent<Rigidbody>();
                Assert.IsTrue(stickerBody.isKinematic, "Applied sticker Rigidbody must be kinematic (locked to the part).");
                Assert.IsFalse(stickerObj.GetComponent<BoxCollider>().enabled, "Applied sticker collider must be off so it cannot be grabbed mid-drive.");

                Assert.IsTrue(sticker.Peel());
                Assert.IsFalse(part.IsSpecHidden, "Peeling must restore the real (visible) spec.");
                Assert.IsNull(sticker.transform.parent);
                Assert.IsFalse(stickerBody.isKinematic);
                Assert.IsTrue(stickerObj.GetComponent<BoxCollider>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(stickerObj);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void CustomerSpecInspection_DetectsUnstickered_ButFakeStickerHides85To95Percent()
        {
            GameObject host = new GameObject("CustomerInspectionTest");
            GameObject stickerObj = null;
            try
            {
                host.AddComponent<Rigidbody>();
                host.AddComponent<BoxCollider>();
                ContraptionPart part = host.AddComponent<ContraptionPart>();
                PartDataSO partData = AssetDatabase.LoadAssetAtPath<PartDataSO>("Assets/_Project/Data/Parts/Part_MetalPlate.asset");
                part.Initialize("bm_part_2", partData, "trait_overheat");

                List<ContraptionPart> parts = new List<ContraptionPart> { part };

                SpecCamouflageReport unstickered = CustomerSpecInspection.EvaluateParts(parts, "contract_test", 0.1f);
                Assert.AreEqual(1, unstickered.RiskPartCount);
                Assert.AreEqual(0, unstickered.HiddenPartCount);
                Assert.AreEqual(1, unstickered.DetectedPartCount, "Unstickered black market part must be caught by the customer.");
                Assert.IsTrue(unstickered.BuildThaiSummary().Contains("ไม่ได้แปะสติ๊กเกอร์"));

                stickerObj = new GameObject("StickerSheet");
                stickerObj.transform.position = host.transform.position + Vector3.up * 0.55f;
                stickerObj.AddComponent<BoxCollider>();
                stickerObj.AddComponent<Rigidbody>();
                FakeSpecSticker sticker = stickerObj.AddComponent<FakeSpecSticker>();
                sticker.Configure(FakeStickerGrade.AuthenticClaim100);
                Assert.IsTrue(sticker.TryApplyTo(part));

                SpecCamouflageReport hidden = CustomerSpecInspection.EvaluateParts(parts, "contract_test", 0.5f);
                Assert.AreEqual(1, hidden.HiddenPartCount, "Roll 0.50 < 85% means the fake sticker hides the spec.");
                Assert.AreEqual(0, hidden.DetectedPartCount);
                StringAssert.Contains("ซ่อนสเปกสำเร็จ 1/1 ชิ้น", hidden.BuildThaiSummary());

                SpecCamouflageReport unlucky = CustomerSpecInspection.EvaluateParts(parts, "contract_test", 0.90f);
                Assert.AreEqual(1, unlucky.DetectedPartCount, "Roll 0.90 > 85% means the 15% catch chance fires.");
                Assert.IsTrue(unlucky.BuildThaiSummary().Contains("สติ๊กเกอร์ปลอมโดนจับได้"));

                sticker.Configure(FakeStickerGrade.PremiumForgedMot);
                SpecCamouflageReport premium = CustomerSpecInspection.EvaluateParts(parts, "contract_test", 0.90f);
                Assert.AreEqual(1, premium.HiddenPartCount, "Premium 95% sticker must hide a 0.90 roll.");
                Assert.AreEqual(1, premium.PremiumHiddenCount);
            }
            finally
            {
                if (stickerObj != null) Object.DestroyImmediate(stickerObj);
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>True when the world point is inside the collider's OBB (Bounds is the looser world AABB).</summary>
        private static bool IsInsideColliderBox(BoxCollider collider, Vector3 worldPoint)
        {
            Vector3 local = collider.transform.InverseTransformPoint(worldPoint);
            Vector3 half = collider.size * 0.5f;
            return Mathf.Abs(local.x - collider.center.x) < half.x &&
                   Mathf.Abs(local.y - collider.center.y) < half.y &&
                   Mathf.Abs(local.z - collider.center.z) < half.z;
        }

        private static Transform FindByName(GameObject[] roots, string name)
        {
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < all.Length; j++)
                {
                    if (all[j].name == name)
                    {
                        return all[j];
                    }
                }
            }

            return null;
        }
    }
}
