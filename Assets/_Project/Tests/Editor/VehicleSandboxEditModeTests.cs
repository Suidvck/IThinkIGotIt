using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Tests.Editor
{
    public class VehicleSandboxEditModeTests
    {
        [SetUp]
        public void SetUp() => EventBus.ClearAll();

        [TearDown]
        public void TearDown() => EventBus.ClearAll();

        [Test]
        public void PromptFonts_And_ThaiPartsAndContracts_AreInstalledAndLocalized()
        {
            string[] fontPaths =
            {
                CleanUITheme.PromptRegularPath,
                CleanUITheme.PromptMediumPath,
                CleanUITheme.PromptSemiBoldPath,
                CleanUITheme.PromptBoldPath
            };
            for (int i = 0; i < fontPaths.Length; i++)
            {
                Font f = AssetDatabase.LoadAssetAtPath<Font>(fontPaths[i]);
                Assert.IsNotNull(f, $"Google Font Prompt missing at {fontPaths[i]}");
            }

            PartCatalogSO parts = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNotNull(parts);
            Assert.AreEqual(33, parts.Count);
            Assert.AreEqual("ล้อเล็ก", parts.GetById("small_wheel").DisplayName);
            Assert.AreEqual("ล้อใหญ่", parts.GetById("large_wheel").DisplayName);
            Assert.AreEqual("มอเตอร์ไฟฟ้า", parts.GetById("electric_motor").DisplayName);
            Assert.AreEqual("เครื่องยนต์เบนซิน", parts.GetById("gas_engine").DisplayName);
            Assert.AreEqual("คานเหล็ก", parts.GetById("steel_beam").DisplayName);
            Assert.AreEqual("แผ่นไม้", parts.GetById("wood_plank").DisplayName);
            Assert.AreEqual("แผ่นเหล็ก", parts.GetById("metal_plate").DisplayName);
            Assert.AreEqual("เบาะคนขับ", parts.GetById("driver_seat").DisplayName);
            Assert.AreEqual("สวิตช์ควบคุม", parts.GetById("control_switch").DisplayName);
            Assert.AreEqual("กระบอกไฮดรอลิก", parts.GetById("piston").DisplayName);
            Assert.AreEqual("บานพับ", parts.GetById("hinge").DisplayName);
            Assert.AreEqual("ตลับลูกปืน", parts.GetById("bearing").DisplayName);
            Assert.AreEqual("สปริง", parts.GetById("spring").DisplayName);
            Assert.AreEqual("กันชนยาง", parts.GetById("rubber_bumper").DisplayName);
            Assert.AreEqual("เชือกสลิง", parts.GetById("rope_cable").DisplayName);
            Assert.AreEqual("รอกกว้าน", parts.GetById("winch_hook").DisplayName);
            Assert.AreEqual("ก้อนถ่วงน้ำหนัก", parts.GetById("weight_block").DisplayName);
            Assert.AreEqual("ไฟหน้าและแตร", parts.GetById("headlight_horn").DisplayName);

            // Non-vehicle contraption & furniture category (6 new Blender parts)
            Assert.AreEqual("ใบพัดพัดลมยักษ์", parts.GetById("fan_blade").DisplayName);
            Assert.AreEqual("ใบเลื่อยวงเดือน", parts.GetById("saw_blade").DisplayName);
            Assert.AreEqual("ท่อจรวด DIY", parts.GetById("rocket_thruster").DisplayName);
            Assert.AreEqual("ลังขนของ", parts.GetById("cargo_crate").DisplayName);
            Assert.AreEqual("โครงโต๊ะช่าง", parts.GetById("table_frame").DisplayName);
            Assert.AreEqual("โคมไฟโรงช่าง", parts.GetById("lamp_bulb").DisplayName);
            Assert.AreEqual(PartCategory.Machine, parts.GetById("fan_blade").Category);
            Assert.AreEqual(PartCategory.Furniture, parts.GetById("cargo_crate").Category);

            ContractCatalogSO contracts = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>("Assets/_Project/Data/ContractCatalog_M5.asset");
            Assert.IsNotNull(contracts);
            Assert.AreEqual(12, contracts.Count);
            for (int i = 0; i < contracts.Count; i++)
            {
                ContractSO c = contracts.GetAt(i);
                Assert.IsTrue(ContainsThaiCharacters(c.Title), $"Contract title must be Thai: {c.Title}");
                Assert.IsTrue(ContainsThaiCharacters(c.Description), $"Contract description must be Thai: {c.Description}");
            }
        }

        [Test]
        public void MainMenu_IsSceneZero_WithCleanThaiUiPromptFontAndDiorama()
        {
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 2, "Build settings must register MainMenu and Vehicle_Sandbox.");
            Assert.AreEqual("Assets/_Project/Scenes/MainMenu.unity", EditorBuildSettings.scenes[0].path);
            Assert.AreEqual("Assets/_Project/Scenes/Vehicle_Sandbox.unity", EditorBuildSettings.scenes[1].path);

            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            Assert.IsNotNull(RenderSettings.skybox);
            Assert.AreEqual("Custom/ITGI/StorybookSkybox", RenderSettings.skybox.shader.name);
            Assert.IsNotNull(GameObject.Find("MainMenu_Diorama"));
            Assert.IsNotNull(GameObject.Find("ShowcaseStarterBuggy"));
            Assert.IsNotNull(GameObject.Find("MainMenu_Card")?.GetComponent<CleanRoundedSurface>());

            MainMenuUI menuUi = Object.FindFirstObjectByType<MainMenuUI>();
            Assert.IsNotNull(menuUi);
            Assert.AreEqual("Vehicle_Sandbox", menuUi.GameplaySceneName);

            GameObject startBtn = GameObject.Find("StartGameButton");
            GameObject quitBtn = GameObject.Find("QuitButton");
            Assert.IsNotNull(startBtn);
            Assert.IsNotNull(quitBtn);
            Assert.AreEqual("เริ่มเกม", startBtn.GetComponentInChildren<Text>().text);
            Assert.AreEqual("ออกจากเกม", quitBtn.GetComponentInChildren<Text>().text);

            AssertAllSceneTextsUsePromptFont("MainMenu.unity");
        }

        [Test]
        public void DiegeticWorkshop_HasCleanThaiHud_PromptFont_3DShelves_3DComputer_AndProvingGround()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Vehicle_Sandbox.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            Assert.IsNotNull(RenderSettings.skybox);
            Assert.AreEqual("Custom/ITGI/StorybookSkybox", RenderSettings.skybox.shader.name);

            string[] requiredZones =
            {
                "WorkshopBay",
                "PartShelfRacks",
                "WorkshopComputerDesk",
                "Track_SingleRoute",
                "Route_S1_WarmUp",
                "Route_S2_RoughBumps",
                "Route_S3_SteepHill",
                "Route_S4_NarrowBridge",
                "Route_S5_JumpAndDelivery",
                "DeliveryZones"
            };
            for (int i = 0; i < requiredZones.Length; i++)
            {
                Assert.IsNotNull(GameObject.Find(requiredZones[i]), $"Missing expected object '{requiredZones[i]}' in Vehicle_Sandbox.");
            }

            WorkshopController controller = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            WorkshopInteractor interactor = Object.FindFirstObjectByType<WorkshopInteractor>();
            DiegeticWorkshopHUD diegeticHud = Object.FindFirstObjectByType<DiegeticWorkshopHUD>();
            WorkshopComputerTerminalUI computerTerminal = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();
            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>();

            Assert.IsNotNull(controller);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(interactor);
            Assert.IsNotNull(diegeticHud);
            Assert.IsNotNull(computerTerminal);
            Assert.IsNotNull(pauseMenu);
            Assert.IsTrue(controller.IsDiegeticWorkshopMode);
            Assert.IsTrue(buildManager.StartEmptyHanded);

            // Minimal HUD verified (zero clutter hotbar/buttons on screen)
            Assert.IsNull(Object.FindFirstObjectByType<WorkshopHUD>());
            Assert.IsNull(GameObject.Find("BuildHotbarContainer"));
            Assert.IsNull(GameObject.Find("ActionDock"));

            Assert.IsNotNull(GameObject.Find("Crosshair")?.GetComponent<CleanRoundedSurface>());
            GameObject modeBadge = GameObject.Find("ModeStatusBadge");
            Assert.IsNotNull(modeBadge?.GetComponent<CleanRoundedSurface>());
            Assert.AreEqual("โหมดประกอบรถ", modeBadge.GetComponentInChildren<Text>().text);

            // 33 Physical 3D Shelf Bays (5 racks) hosting real 3D physical LoosePhysicsPart objects (A Dusty Trip / Dead Rails style)
            ShelfPartPickup[] shelfPickups = Object.FindObjectsByType<ShelfPartPickup>(FindObjectsSortMode.None);
            Assert.AreEqual(33, shelfPickups.Length);
            HashSet<string> shelfPartIds = new HashSet<string>();
            for (int i = 0; i < shelfPickups.Length; i++)
            {
                ShelfPartPickup shelf = shelfPickups[i];
                Assert.IsNotNull(shelf.PartData);
                Assert.IsNotNull(shelf.CurrentShelfPart, $"Shelf '{shelf.PartId}' must hold a real 3D physical LoosePhysicsPart.");
                Assert.IsTrue(shelf.HasPartOnShelf, $"Shelf '{shelf.PartId}' physical part must be resting on shelf.");
                Assert.IsNotNull(shelf.CurrentShelfPart.Body, $"Shelf '{shelf.PartId}' part must have a Rigidbody.");
                Assert.IsNotNull(shelf.CurrentShelfPart.MainCollider, $"Shelf '{shelf.PartId}' part must have a BoxCollider.");
                Assert.IsTrue(shelf.CurrentShelfPart.MainCollider.enabled, $"Shelf '{shelf.PartId}' part collider must be active for direct raycast grab.");
                shelfPartIds.Add(shelf.PartId);
            }
            Assert.IsTrue(shelfPartIds.Contains("small_wheel"));
            Assert.IsTrue(shelfPartIds.Contains("driver_seat"));
            Assert.IsTrue(shelfPartIds.Contains("electric_motor"));

            // 3D Workshop Computer & Thai prompt
            WorkshopComputer computer = Object.FindFirstObjectByType<WorkshopComputer>();
            Assert.IsNotNull(computer);
            Assert.AreEqual("[E] เปิดคอมพิวเตอร์โรงรถ", computer.GetInteractPrompt(controller));

            // 100% Physics Hand Drag & Weld mode — ZERO Ghost Preview or legacy click-to-place path!
            PhysicsPartCarrier carrier = Object.FindFirstObjectByType<PhysicsPartCarrier>();
            Assert.IsNotNull(carrier, "PhysicsPartCarrier must be present on WorkshopSystems in Vehicle_Sandbox.");
            Assert.IsTrue(buildManager.IsPhysicsCarryBuildMode, "Vehicle_Sandbox must use Physics Carry & Weld build mode.");
            Assert.IsTrue(controller.IsPhysicsCarryMode);
            Assert.IsNull(buildManager.GhostValidMaterial, "Vehicle_Sandbox BuildManager must NOT reference PainterlyGhost valid material.");
            Assert.IsNull(buildManager.GhostInvalidMaterial, "Vehicle_Sandbox BuildManager must NOT reference PainterlyGhost invalid material.");
            Assert.IsFalse(buildManager.HasGhostPreviewObject, "Vehicle_Sandbox must never have a GhostPreview object.");
            Assert.IsFalse(buildManager.SelectPartByIndex(0), "Legacy SelectPartByIndex must be disabled in Vehicle_Sandbox.");
            Assert.IsFalse(buildManager.SelectPartById("small_wheel"), "Legacy SelectPartById must be disabled in Vehicle_Sandbox.");
            Assert.IsFalse(buildManager.TryPlaceSelectedPart(), "Legacy TryPlaceSelectedPart must be disabled in Vehicle_Sandbox.");
            Assert.IsFalse(buildManager.HasGhostPreviewObject, "Attempting legacy selection must NOT spawn any GhostPreview.");

            // Confirm zero Renderers in Vehicle_Sandbox use PainterlyGhost shader
            Renderer[] allRenderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Material[] mats = allRenderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && mats[m].shader != null)
                    {
                        Assert.AreNotEqual("Custom/ITGI/PainterlyGhost", mats[m].shader.name,
                            $"Renderer '{allRenderers[i].name}' in Vehicle_Sandbox must not use PainterlyGhost.");
                    }
                }
            }

            // Every single Text component (including inactive Pause/PC/Wiring/Result/Dispute modals!) MUST use Prompt font
            AssertAllSceneTextsUsePromptFont("Vehicle_Sandbox.unity");
        }

        [Test]
        public void All20BlenderFbxModels_AreWiredIntoPrefabsAndScenes_WithPainterlyWatercolorShader()
        {
            Dictionary<string, string> partToFbx = new Dictionary<string, string>
            {
                ["steel_beam"] = "SM_SteelBeam.fbx",
                ["wood_plank"] = "SM_WoodPlank.fbx",
                ["metal_plate"] = "SM_MetalPlate.fbx",
                ["weight_block"] = "SM_WeightBlock.fbx",
                ["rubber_bumper"] = "SM_RubberBumper.fbx",
                ["small_wheel"] = "SM_SmallWheel.fbx",
                ["large_wheel"] = "SM_LargeWheel.fbx",
                ["electric_motor"] = "SM_ElectricMotor.fbx",
                ["gas_engine"] = "SM_GasEngine.fbx",
                ["hinge"] = "SM_Hinge.fbx",
                ["bearing"] = "SM_Bearing.fbx",
                ["spring"] = "SM_Spring.fbx",
                ["piston"] = "SM_Piston.fbx",
                ["driver_seat"] = "SM_DriverSeat.fbx",
                ["control_switch"] = "SM_ControlSwitch.fbx",
                ["rope_cable"] = "SM_RopeCable.fbx",
                ["winch_hook"] = "SM_WinchHook.fbx",
                ["headlight_horn"] = "SM_HeadlightHorn.fbx",
                ["fan_blade"] = "SM_FanBlade.fbx",
                ["saw_blade"] = "SM_SawBlade.fbx",
                ["rocket_thruster"] = "SM_RocketThruster.fbx",
                ["cargo_crate"] = "SM_CargoCrate.fbx",
                ["table_frame"] = "SM_TableFrame.fbx",
                ["lamp_bulb"] = "SM_LampBulb.fbx"
            };

            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>("Assets/_Project/Data/PartCatalog_M1.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(33, catalog.Count);

            foreach (KeyValuePair<string, string> kvp in partToFbx)
            {
                string expectedFbxPath = $"Assets/_Project/Art/Models/{kvp.Value}";
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(expectedFbxPath), $"Missing FBX asset {expectedFbxPath}");

                PartDataSO part = catalog.GetById(kvp.Key);
                Assert.IsNotNull(part, $"Missing PartDataSO for {kvp.Key}");
                Assert.IsNotNull(part.Prefab, $"Missing Prefab for {kvp.Key}");

                MeshFilter[] filters = part.Prefab.GetComponentsInChildren<MeshFilter>(true);
                Assert.Greater(filters.Length, 0, $"Prefab {part.Prefab.name} has no MeshFilter.");

                bool foundFbxMesh = false;
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i].sharedMesh == null) continue;
                    string meshPath = AssetDatabase.GetAssetPath(filters[i].sharedMesh);
                    if (meshPath == expectedFbxPath)
                    {
                        foundFbxMesh = true;
                    }
                }
                Assert.IsTrue(foundFbxMesh, $"Prefab '{part.Prefab.name}' must reference Blender mesh '{expectedFbxPath}'.");

                MeshRenderer[] renderers = part.Prefab.GetComponentsInChildren<MeshRenderer>(true);
                Assert.Greater(renderers.Length, 0, $"Prefab '{part.Prefab.name}' has no MeshRenderer.");
                for (int r = 0; r < renderers.Length; r++)
                {
                    Material[] mats = renderers[r].sharedMaterials;
                    Assert.Greater(mats.Length, 0);
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Assert.IsNotNull(mats[m], $"Null material slot {m} on '{part.Prefab.name}'.");
                        Assert.AreEqual(
                            "Custom/ITGI/PainterlyWatercolor",
                            mats[m].shader.name,
                            $"Material '{mats[m].name}' on '{part.Prefab.name}' must use Custom/ITGI/PainterlyWatercolor.");
                    }
                }
            }

            // Verify SM_ShelfRack.fbx & SM_WorkshopComputer.fbx in Vehicle_Sandbox.unity
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Vehicle_Sandbox.unity", OpenSceneMode.Single);
            AssertHierarchyUsesFbxWithPainterlyShader(GameObject.Find("PartShelfRacks"), "Assets/_Project/Art/Models/SM_ShelfRack.fbx");
            AssertHierarchyUsesFbxWithPainterlyShader(GameObject.Find("WorkshopComputerDesk"), "Assets/_Project/Art/Models/SM_WorkshopComputer.fbx");

            // Verify SM_ShelfRack.fbx & SM_WorkshopComputer.fbx in MainMenu.unity
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssertHierarchyUsesFbxWithPainterlyShader(GameObject.Find("MainMenu_ShelfRack"), "Assets/_Project/Art/Models/SM_ShelfRack.fbx");
            AssertHierarchyUsesFbxWithPainterlyShader(GameObject.Find("MainMenu_WorkshopComputer"), "Assets/_Project/Art/Models/SM_WorkshopComputer.fbx");
        }

        [Test]
        public void MusicManager_HasAll3BgmTracks_DualLoopingSources_AndCleanThaiPromptControls()
        {
            string[] bgmPaths =
            {
                "Assets/_Project/Audio/BGM/BGM_MainMenu.wav",
                "Assets/_Project/Audio/BGM/BGM_WorkshopBuild.wav",
                "Assets/_Project/Audio/BGM/BGM_DriveTest.wav"
            };
            for (int i = 0; i < bgmPaths.Length; i++)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(bgmPaths[i]);
                Assert.IsNotNull(clip, $"Missing BGM clip at {bgmPaths[i]}");
            }

            // Verify MainMenu.unity MusicManager + bottom-right Thai mute button
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            MusicManager menuMusic = Object.FindFirstObjectByType<MusicManager>();
            AssertMusicManagerConfigured(menuMusic, "MainMenu.unity");

            MainMenuUI menuUi = Object.FindFirstObjectByType<MainMenuUI>();
            Assert.IsNotNull(menuUi);
            Assert.IsNotNull(menuUi.MusicMuteButton, "MainMenu must have a clean bottom-right Music mute button.");
            Assert.IsNotNull(menuUi.MusicMuteButtonLabel);
            Assert.IsTrue(
                menuUi.MusicMuteButtonLabel.text == "ปิดเสียงเพลง" || menuUi.MusicMuteButtonLabel.text == "เปิดเสียงเพลง",
                $"Unexpected MainMenu music toggle label: {menuUi.MusicMuteButtonLabel.text}");
            AssertAllSceneTextsUsePromptFont("MainMenu.unity");

            // Verify Vehicle_Sandbox.unity MusicManager + PauseMenuUI volume slider & mute button
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Vehicle_Sandbox.unity", OpenSceneMode.Single);
            MusicManager sandboxMusic = Object.FindFirstObjectByType<MusicManager>();
            AssertMusicManagerConfigured(sandboxMusic, "Vehicle_Sandbox.unity");

            PauseMenuUI pauseMenu = Object.FindFirstObjectByType<PauseMenuUI>();
            Assert.IsNotNull(pauseMenu);
            Assert.IsNotNull(pauseMenu.MusicVolumeSlider, "PauseMenuUI must have a Music volume slider.");
            Assert.AreEqual(0f, pauseMenu.MusicVolumeSlider.minValue, 0.001f);
            Assert.AreEqual(1f, pauseMenu.MusicVolumeSlider.maxValue, 0.001f);
            Assert.IsNotNull(pauseMenu.MusicVolumeLabel);
            Assert.IsTrue(pauseMenu.MusicVolumeLabel.text.StartsWith("ระดับเสียงเพลง"), $"Unexpected Pause volume label: {pauseMenu.MusicVolumeLabel.text}");
            Assert.IsNotNull(pauseMenu.MusicMuteButton, "PauseMenuUI must have a Music mute button.");
            Assert.IsNotNull(pauseMenu.MusicMuteButtonLabel);
            Assert.IsTrue(
                pauseMenu.MusicMuteButtonLabel.text == "ปิดเสียงเพลง" || pauseMenu.MusicMuteButtonLabel.text == "เปิดเสียงเพลง",
                $"Unexpected Pause mute label: {pauseMenu.MusicMuteButtonLabel.text}");
            AssertAllSceneTextsUsePromptFont("Vehicle_Sandbox.unity");
        }

        private static void AssertMusicManagerConfigured(MusicManager music, string sceneName)
        {
            Assert.IsNotNull(music, $"MusicManager missing in {sceneName}.");
            Assert.IsNotNull(music.MainMenuClip, $"BGM_MainMenu clip missing on MusicManager in {sceneName}.");
            Assert.IsNotNull(music.WorkshopBuildClip, $"BGM_WorkshopBuild clip missing on MusicManager in {sceneName}.");
            Assert.IsNotNull(music.DriveTestClip, $"BGM_DriveTest clip missing on MusicManager in {sceneName}.");
            Assert.AreEqual("BGM_MainMenu", music.MainMenuClip.name);
            Assert.AreEqual("BGM_WorkshopBuild", music.WorkshopBuildClip.name);
            Assert.AreEqual("BGM_DriveTest", music.DriveTestClip.name);

            Assert.IsNotNull(music.SourceA, $"Dual AudioSource A missing in {sceneName}.");
            Assert.IsNotNull(music.SourceB, $"Dual AudioSource B missing in {sceneName}.");
            Assert.AreNotSame(music.SourceA, music.SourceB, $"MusicManager in {sceneName} must use 2 distinct AudioSources for crossfade.");
            Assert.IsTrue(music.SourceA.loop, $"AudioSource A must have loop=true in {sceneName}.");
            Assert.IsTrue(music.SourceB.loop, $"AudioSource B must have loop=true in {sceneName}.");
            Assert.AreEqual(0.40f, music.DefaultMusicVolume, 0.001f);
            Assert.AreEqual(0.8f, music.CrossfadeDuration, 0.01f);
        }

        private static void AssertHierarchyUsesFbxWithPainterlyShader(GameObject root, string expectedFbxPath)
        {
            Assert.IsNotNull(root, $"Expected GameObject for '{expectedFbxPath}' not found.");
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool foundFbx = false;
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh == null) continue;
                if (AssetDatabase.GetAssetPath(filters[i].sharedMesh) == expectedFbxPath)
                {
                    foundFbx = true;
                    MeshRenderer mr = filters[i].GetComponent<MeshRenderer>();
                    Assert.IsNotNull(mr);
                    for (int m = 0; m < mr.sharedMaterials.Length; m++)
                    {
                        Assert.IsNotNull(mr.sharedMaterials[m]);
                        Assert.AreEqual("Custom/ITGI/PainterlyWatercolor", mr.sharedMaterials[m].shader.name);
                    }
                }
            }
            Assert.IsTrue(foundFbx, $"Hierarchy '{root.name}' must reference Blender FBX '{expectedFbxPath}'.");
        }

        [Test]
        public void VehiclePresetFactory_StarterCarBlueprint_IsCompleteAndPreWired()
        {
            BlueprintData bp = VehiclePresetFactory.CreateStarterCarBlueprint();
            Assert.IsNotNull(bp);
            Assert.AreEqual(11, bp.parts.Count);
            Assert.GreaterOrEqual(bp.connections.Count, 12);
            Assert.GreaterOrEqual(bp.wires.Count, 11);
        }

        private static void AssertAllSceneTextsUsePromptFont(string sceneName)
        {
            Text[] allTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(allTexts.Length, 0, $"Expected UI Text elements in {sceneName}.");
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text t = allTexts[i];
                Assert.IsNotNull(t.font, $"Null font on '{t.name}' in {sceneName}.");
                Assert.IsTrue(
                    t.font.name.StartsWith("Prompt"),
                    $"Text '{t.name}' in {sceneName} uses '{t.font.name}' instead of Google Font Prompt!");
            }
        }

        private static bool ContainsThaiCharacters(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] >= '\u0E00' && value[i] <= '\u0E7F')
                {
                    return true;
                }
            }
            return false;
        }
    }
}
