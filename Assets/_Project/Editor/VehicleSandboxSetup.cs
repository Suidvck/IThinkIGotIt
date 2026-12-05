using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Gameplay.Progression;
using ITGI.Gameplay.World;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using ITGI.Simulation.Defects;
using ITGI.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Editor
{
    /// <summary>
    /// Builds the Diegetic Workshop UX + Main Menu scenes in Stylized Painterly 3D:
    /// - Scene 0: MainMenu.unity (Live 3D Painterly Diorama + Logo_IThinkIGotIt.png + Start Game / Quit)
    /// - Scene 1: Vehicle_Sandbox.unity:
    ///   * Ultra-minimal Diegetic HUD (tiny Crosshair, 1-line Interact Prompt, minimal BUILD/DRIVE + Holding pill)
    ///   * Physical 3D Part Shelf Racks displaying all 18 real 3D vehicle parts ([E] Pick up)
    ///   * Physical 3D Workshop Computer Desk ([E] Use Workshop PC -> Order Parts & Client Jobs)
    ///   * Minimal Pause Menu ([Esc] -> Resume / Starter Car / Clear / Main Menu / Quit)
    ///   * 5-Zone Proving Ground (Straightaway, Speed Bumps, Jump Ramp, Steep Hill, Narrow Bridge) + Delivery Zones
    /// </summary>
    public static class VehicleSandboxSetup
    {
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        public const string VehicleSandboxScenePath = "Assets/_Project/Scenes/Vehicle_Sandbox.unity";
        private const string TownScenePath = "Assets/_Project/Scenes/Town_Greybox_MVP.unity";
        private const string WorkshopScenePath = "Assets/_Project/Scenes/Workshop_Test.unity";
        private const string PartCatalogPath = "Assets/_Project/Data/PartCatalog_M1.asset";
        private const string TraitCatalogPath = "Assets/_Project/Data/TraitCatalog_M3.asset";
        private const string ContractCatalogPath = "Assets/_Project/Data/ContractCatalog_M5.asset";
        private const string MaterialsPath = "Assets/_Project/Materials";
        private const string ArtUiPath = "Assets/_Project/Art/UI";
        private const string AudioPath = "Assets/_Project/Audio";
        private const string AudioBgmPath = "Assets/_Project/Audio/BGM";

        [MenuItem("ITGI/Setup Main Menu + Diegetic Vehicle Sandbox (Scene 0 & Scene 1)")]
        public static void BuildVehicleSandboxProject()
        {
            Debug.Log("[ITGI Sandbox Setup] Building MainMenu (Scene 0) & Diegetic Vehicle_Sandbox (Scene 1)...");

            Milestone1ProjectSetup.BuildCorePartsTraitsAndMaterials(
                out PartCatalogSO partCatalog,
                out TraitCatalogSO traitCatalog,
                out Dictionary<string, Material> materials);

            ContractCatalogSO contractCatalog = MVPProjectSetup.RebuildContractCatalog();

            ConfigureDiegeticUiSprites();
            BuildMainMenuScene(partCatalog, materials);
            BuildVehicleSandboxScene(partCatalog, materials, traitCatalog, contractCatalog);
            RegisterBuildSettingsWithMainMenuFirst();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ITGI Sandbox Setup] Complete! Scene0={MainMenuScenePath} | Scene1={VehicleSandboxScenePath} | Parts={partCatalog.Count}");
        }

        public static void BuildMainMenuScene(PartCatalogSO partCatalog, Dictionary<string, Material> materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            partCatalog = EnsurePartCatalogLoaded(partCatalog);
            EnsureMaterialsLoaded(materials);
            ConfigureStorybookLighting(materials, fogStart: 60f, fogEnd: 260f);

            // Live 3D Painterly Diorama Backdrop
            GameObject diorama = new GameObject("MainMenu_Diorama");
            CreateBox("Diorama_Meadow", diorama.transform, new Vector3(0f, -0.5f, 15f), new Vector3(160f, 1f, 160f), materials["TownGrass"], GameLayers.WorkshopFloor);
            CreateVisualDecal("Diorama_Driveway", diorama.transform, new Vector3(0f, 0.008f, 12f), new Vector3(14f, 0.01f, 52f), materials["TownRoad"]);

            // Cozy Workshop Facade in Background
            CreateBox("Facade_Walls", diorama.transform, new Vector3(0f, 3.5f, 16f), new Vector3(20f, 7f, 12f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Facade_Roof", diorama.transform, new Vector3(0f, 7.6f, 16f), new Vector3(21.6f, 1.4f, 13.8f), materials["TownRoof"], GameLayers.WorkshopFloor);
            CreateBox("Facade_Beam", diorama.transform, new Vector3(0f, 6.2f, 9.8f), new Vector3(20.4f, 0.9f, 0.7f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("Facade_PostL", diorama.transform, new Vector3(-9.5f, 3.2f, 9.8f), new Vector3(0.75f, 6.4f, 0.75f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("Facade_PostR", diorama.transform, new Vector3(9.5f, 3.2f, 9.8f), new Vector3(0.75f, 6.4f, 0.75f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateVisualDecal("Facade_Pad", diorama.transform, new Vector3(0f, 0.012f, 4f), new Vector3(9.5f, 0.012f, 9.5f), materials["IndustrialYellow"]);
            CreateVisualDecal("Facade_PadIn", diorama.transform, new Vector3(0f, 0.016f, 4f), new Vector3(8.5f, 0.012f, 8.5f), materials["WorkshopFloor"]);

            // Showcase 4-Wheel Painterly Buggy + Blender Workshop Props in front of the Workshop
            SpawnShowcaseBuggy(diorama.transform, partCatalog, new Vector3(2.4f, 0f, 3.4f), Quaternion.Euler(0f, -142f, 0f));

            GameObject menuShelf = new GameObject("MainMenu_ShelfRack");
            menuShelf.transform.SetParent(diorama.transform, false);
            menuShelf.transform.SetPositionAndRotation(new Vector3(-5.8f, 0f, 8.6f), Quaternion.Euler(0f, 22f, 0f));
            Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials("SM_ShelfRack.fbx", menuShelf.transform, materials, materials["MeshShelfRack"]);

            GameObject menuPc = new GameObject("MainMenu_WorkshopComputer");
            menuPc.transform.SetParent(diorama.transform, false);
            menuPc.transform.SetPositionAndRotation(new Vector3(6.8f, 0f, 8.4f), Quaternion.Euler(0f, -28f, 0f));
            Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials("SM_WorkshopComputer.fbx", menuPc.transform, materials, materials["MeshTownTimber"]);

            // Storybook village backdrop (new SM_Env_* Blender props) framing the workshop diorama
            CreateEnvFbxProp("MenuHouse_1", diorama.transform, "SM_Env_StorybookHouse.fbx", new Vector3(-27f, 0f, 30f), 74f, 5.0f, materials, materials["MeshRoofTile"], addSolidCollider: false);
            CreateEnvFbxProp("MenuHouse_2", diorama.transform, "SM_Env_StorybookHouse.fbx", new Vector3(27f, 0f, 33f), -78f, 4.6f, materials, materials["MeshRoofTile"], addSolidCollider: false);
            CreateEnvFbxProp("MenuHouse_3", diorama.transform, "SM_Env_StorybookHouse.fbx", new Vector3(-41f, 0f, 46f), 60f, 5.4f, materials, materials["MeshRoofTile"], addSolidCollider: false);
            CreateWindmillProp("MenuBarnWindmill", diorama.transform, new Vector3(41f, 0f, 52f), -84f, 9.6f, 34f, materials);
            CreateEnvFbxProp("MenuWaterTower", diorama.transform, "SM_Env_WaterTower.fbx", new Vector3(-15f, 0f, 44f), 18f, 9.6f, materials, materials["MeshSteelGray"], addSolidCollider: false);

            Vector3[] menuPines =
            {
                new Vector3(-14f, 0f, 9f), new Vector3(14.5f, 0f, 10f), new Vector3(-19f, 0f, 22f), new Vector3(19f, 0f, 21f),
                new Vector3(-33f, 0f, 18f), new Vector3(34f, 0f, 17f), new Vector3(-48f, 0f, 30f), new Vector3(49f, 0f, 31f),
                new Vector3(-9f, 0f, 36f), new Vector3(9f, 0f, 38f)
            };
            for (int i = 0; i < menuPines.Length; i++)
            {
                CreateEnvFbxProp($"MenuPine_{i + 1}", diorama.transform, "SM_Env_PineTree.fbx",
                    menuPines[i], (i * 41f) % 360f, i % 3 == 0 ? 10.0f : 7.4f, materials, materials["MeshFoliageGreen"], addSolidCollider: false);
            }

            for (int i = 0; i < 4; i++)
            {
                CreateEnvFbxProp($"MenuRocks_{i + 1}", diorama.transform, "SM_Env_RockCluster.fbx",
                    new Vector3(-36f + i * 24f, 0f, 58f), i * 47f, 3.4f, materials, materials["MeshStoneGray"], addSolidCollider: false);
            }

            // Camera Pivot looking gracefully over the buggy & workshop
            GameObject pivotObj = new GameObject("DioramaCameraPivot");
            pivotObj.transform.position = new Vector3(0.6f, 2.3f, 2.5f);
            pivotObj.transform.rotation = Quaternion.Euler(7f, -12f, 0f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(pivotObj.transform, false);
            camObj.transform.localPosition = new Vector3(-4.2f, 1.3f, -8.8f);
            camObj.transform.LookAt(new Vector3(1.2f, 1.8f, 4.5f));
            Camera mainCam = camObj.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.05f;
            mainCam.farClipPlane = 600f;
            mainCam.fieldOfView = 55f;
            mainCam.clearFlags = CameraClearFlags.Skybox;
            camObj.AddComponent<AudioListener>();

            // EventSystem
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            // Persistent Dual-AudioSource MusicManager (DontDestroyOnLoad across scenes)
            CreateSceneMusicManager();

            // Clean Modern Minimal Main Menu Canvas (Dark Frosted Glass + Warm Amber + Prompt Font)
            LoadPromptFonts(out Font fontRegular, out _, out Font fontSemiBold, out Font fontBold);

            GameObject canvasObj = new GameObject("MainMenu_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            MainMenuUI menuUi = canvasObj.AddComponent<MainMenuUI>();

            // Airy left-aligned frosted dark card keeping the 3D Painterly Workshop & Buggy unobstructed on the right
            GameObject menuCard = CreateCleanSurface(
                "MainMenu_Card", canvasObj.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(96f, -210f), new Vector2(536f, 210f));

            // Small amber eyebrow subtitle
            CreateAnchoredText(
                "EyebrowText", menuCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -44f), new Vector2(-72f, 26f),
                "อู่ประกอบรถอินดี้", fontSemiBold, 14, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);

            // Clean Bold Game Title
            CreateAnchoredText(
                "TitleText", menuCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -94f), new Vector2(-72f, 54f),
                "I THINK I GOT IT.", fontBold, 38, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            // Warm Amber Accent Bar
            GameObject accentBar = new GameObject("AccentBar");
            accentBar.transform.SetParent(menuCard.transform, false);
            RectTransform barRt = accentBar.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(64f, -134f);
            barRt.sizeDelta = new Vector2(56f, 4f);
            Image barImg = accentBar.AddComponent<Image>();
            barImg.color = CleanUITheme.AmberPrimary;

            // Concise Thai Tagline
            CreateAnchoredText(
                "TaglineText", menuCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -172f), new Vector2(-72f, 32f),
                "ประกอบเอง เชื่อมเอง ลุ้นให้วิ่งได้จริง", fontRegular, 17, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            // Hairline Divider
            CreateHairlineDivider("Divider", menuCard.transform, new Vector2(36f, -212f), new Vector2(-36f, -211f));

            // 2 Clean Minimal Buttons: เริ่มเกม (Primary Amber) & ออกจากเกม (Secondary Dark)
            Button startBtn = CreateCleanButton(
                "StartGameButton", menuCard.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 126f), new Vector2(368f, 56f),
                "เริ่มเกม", fontBold, 20, CleanUITheme.TextOnAmber, out _);

            Button quitBtn = CreateCleanButton(
                "QuitButton", menuCard.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 54f), new Vector2(368f, 48f),
                "ออกจากเกม", fontSemiBold, 16, CleanUITheme.TextPrimary, out _);

            // Clean unobtrusive Music Mute/Unmute button at bottom-right corner
            Button mainMenuMusicBtn = CreateCleanButton(
                "MainMenu_MusicMuteBtn", canvasObj.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-114f, 42f), new Vector2(176f, 42f),
                "ปิดเสียงเพลง", fontSemiBold, 14, CleanUITheme.TextPrimary, out Text mainMenuMusicLbl);

            menuUi.ConfigureReferences(startBtn, quitBtn, "Vehicle_Sandbox", pivotObj.transform);
            menuUi.ConfigureMusicToggle(mainMenuMusicBtn, mainMenuMusicLbl);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        public static void BuildVehicleSandboxScene(
            PartCatalogSO partCatalog,
            Dictionary<string, Material> materials,
            TraitCatalogSO traitCatalog = null,
            ContractCatalogSO contractCatalog = null)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            partCatalog = EnsurePartCatalogLoaded(partCatalog);
            if (traitCatalog == null) traitCatalog = AssetDatabase.LoadAssetAtPath<TraitCatalogSO>(TraitCatalogPath);
            if (contractCatalog == null) contractCatalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>(ContractCatalogPath);
            EnsureMaterialsLoaded(materials);
            ConfigureStorybookLighting(materials, fogStart: 70f, fogEnd: 260f, fogColor: new Color(0.95f, 0.92f, 0.84f));

            // 1. Player FPS Controller (starts in the workshop facing +Z over the BuildPad)
            GameObject playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(0f, 1.1f, -6.5f);
            playerObj.layer = GameLayers.Player;

            CharacterController cc = playerObj.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(playerObj.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Camera mainCam = camObj.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.05f;
            mainCam.farClipPlane = 1000f;
            mainCam.fieldOfView = 68f;
            // Keep the workshop view clear of the procedural red/faceted sky layer.
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.56f, 0.78f, 0.92f, 1f);
            camObj.AddComponent<AudioListener>();

            PlayerFPSController fps = playerObj.AddComponent<PlayerFPSController>();
            fps.ConfigureCameraPivot(camObj.transform);
            fps.SetPauseOwnsEscape(true);

            GameObject contraptionRoot = new GameObject("ContraptionRoot");

            // 2. Workshop Systems (Full Shop/Inventory/Contracts active under the hood for the 3D PC & Shelves!)
            GameObject systemsObj = new GameObject("WorkshopSystems");
            AudioSource sfxSource = systemsObj.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            AudioClip placeSfx = LoadClip("SFX_PartPlace.wav");
            AudioClip weldSfx = LoadClip("SFX_WeldBolt.wav");
            AudioClip removeSfx = LoadClip("SFX_PartRemove.wav");
            AudioClip simStartSfx = LoadClip("SFX_SimulateStart.wav");
            AudioClip jointBreakSfx = LoadClip("SFX_JointBreak.wav");
            AudioClip wireConnectSfx = LoadClip("SFX_WireConnect.wav");
            AudioClip pickupSfx = LoadClip("SFX_PickupPart.wav");
            AudioClip computerOpenSfx = LoadClip("SFX_ComputerOpen.wav");
            AudioClip purchaseSfx = LoadClip("SFX_Purchase.wav");
            AudioClip overheatHissSfx = LoadClip("SFX_OverheatHiss.wav");
            AudioClip rattleLooseSfx = LoadClip("SFX_RattleLoose.wav");
            AudioClip sparkSnapSfx = LoadClip("SFX_SparkSnap.wav");
            AudioClip contractAcceptSfx = LoadClip("SFX_ContractAccept.wav");
            AudioClip deliverySuccessSfx = LoadClip("SFX_DeliverySuccess.wav");
            AudioClip deliveryFailSfx = LoadClip("SFX_DeliveryFail.wav");
            AudioClip cashPayoutSfx = LoadClip("SFX_CashPayout.wav");
            AudioClip heatWarningSfx = LoadClip("SFX_HeatWarning.wav");
            AudioClip printerPrintSfx = LoadClip("SFX_PrinterPrint.wav");
            AudioClip stickerSlapSfx = LoadClip("SFX_StickerSlap.wav");
            AudioClip partRemoveSfx = LoadClip("SFX_PartRemove.wav");

            SurfaceSnapper snapper = systemsObj.AddComponent<SurfaceSnapper>();
            snapper.EnsureDefaultLayerMasks();

            DefectMonitor defectMonitor = systemsObj.AddComponent<DefectMonitor>();
            defectMonitor.ConfigureReferences(traitCatalog, materials["SmokePuff"], materials["SparkParticle"], overheatHissSfx, rattleLooseSfx, sparkSnapSfx);

            SimulationManager simManager = systemsObj.AddComponent<SimulationManager>();
            simManager.ConfigureDefectMonitor(defectMonitor);

            LocalInputSource localInput = systemsObj.AddComponent<LocalInputSource>();
            CameraModeController camController = systemsObj.AddComponent<CameraModeController>();
            camController.ConfigureReferences(mainCam, fps, playerObj.transform);

            EconomyManager economyManager = systemsObj.AddComponent<EconomyManager>();
            economyManager.Configure(initialMoney: 500, initialReputation: 50, weeklyRent: 250, sfxSource, cashPayoutSfx);

            HeatManager heatManager = systemsObj.AddComponent<HeatManager>();
            heatManager.Configure(sfxSource, heatWarningSfx, initialHeat: 0);

            DisputeManager disputeManager = systemsObj.AddComponent<DisputeManager>();
            disputeManager.ConfigureReferences(economyManager, heatManager);

            ContractManager contractManager = systemsObj.AddComponent<ContractManager>();
            contractManager.ConfigureReferences(
                contractCatalog, simManager, economyManager, heatManager, disputeManager,
                sfxSource, contractAcceptSfx, deliverySuccessSfx, deliveryFailSfx);

            // --- Cat care (Cat_Care_Route_Events_And_CoverUp_v1 §A) ---
            AudioSource catAudio = systemsObj.AddComponent<AudioSource>();
            catAudio.playOnAwake = false;
            catAudio.spatialBlend = 0.4f;
            CatCareManager catCareManager = systemsObj.AddComponent<CatCareManager>();
            catCareManager.ConfigureReferences(
                economyManager, heatManager, catAudio,
                LoadClip("SFX_CatSickMeow.wav"), LoadClip("SFX_CatPurr.wav"), LoadClip("SFX_CatHappyMeow.wav"),
                "ส้ม");

            // --- Career goals + 30-day ending (Career_Progression_And_Ending_v1) ---
            CareerProgressManager careerManager = systemsObj.AddComponent<CareerProgressManager>();

            // --- Route events while driving (Cat_Care_Route_Events_And_CoverUp_v1 §B) ---
            RouteEventEffects routeEventEffects = systemsObj.AddComponent<RouteEventEffects>();
            AudioSource routeEventAudio = systemsObj.AddComponent<AudioSource>();
            routeEventAudio.playOnAwake = false;
            routeEventAudio.spatialBlend = 0f;
            RouteEventDirector routeEventDirector = systemsObj.AddComponent<RouteEventDirector>();

            careerManager.ConfigureReferences(economyManager, heatManager, contractManager, catCareManager);

            routeEventEffects.ConfigureReferences(simManager, catCareManager, economyManager, heatManager,
                materials.ContainsKey("MeshIndustrialYellow") ? materials["MeshIndustrialYellow"] : null);
            routeEventDirector.ConfigureReferences(
                simManager, contractManager, routeEventEffects, catCareManager, economyManager, heatManager,
                routeEventAudio, LoadClip("SFX_RouteEventAlarm.wav"));

            InventoryManager inventoryManager = systemsObj.AddComponent<InventoryManager>();
            inventoryManager.ConfigureReferences(partCatalog, traitCatalog, enforceInventory: true, seedStarter: true);

            ShopManager shopManager = systemsObj.AddComponent<ShopManager>();
            shopManager.ConfigureReferences(partCatalog, traitCatalog, inventoryManager, sfxSource, purchaseSfx, initialFunds: 500, economy: economyManager, heat: heatManager);

            BuildManager buildManager = systemsObj.AddComponent<BuildManager>();
            WiringManager wiringManager = systemsObj.AddComponent<WiringManager>();
            wiringManager.ConfigureReferences(buildManager, mainCam, sfxSource, wireConnectSfx, removeSfx, materials["WireLine"]);

            buildManager.ConfigureReferences(
                partCatalog, snapper, simManager, mainCam, contraptionRoot.transform,
                null, null,
                sfxSource, placeSfx, weldSfx, removeSfx);
            buildManager.ConfigureWiringManager(wiringManager);
            buildManager.SetInventoryProvider(inventoryManager);
            buildManager.ConfigureDiegeticBuildOptions(emptyHanded: true, disableNumberKeys: true);
            buildManager.SetPhysicsCarryBuildMode(true);

            WorkshopController workshopController = systemsObj.AddComponent<WorkshopController>();
            workshopController.ConfigureReferences(
                buildManager, simManager, fps, sfxSource, simStartSfx, jointBreakSfx,
                wiringManager, camController, localInput,
                inventoryManager, shopManager, defectMonitor,
                economyManager, heatManager, disputeManager, contractManager);
            workshopController.SetVehicleSandboxMode(true);
            workshopController.SetDiegeticWorkshopMode(true, useInventoryEnforcement: true);

            Material indicatorMat = materials.ContainsKey("WeldIndicator") ? materials["WeldIndicator"] : materials["WireLine"];
            PhysicsPartCarrier physicsCarrier = systemsObj.AddComponent<PhysicsPartCarrier>();
            physicsCarrier.ConfigureReferences(
                workshopController, buildManager, mainCam, sfxSource,
                pickupSfx, weldSfx, removeSfx, placeSfx,
                indicatorMat, materials["SparkParticle"], stickerSlapSfx);
            workshopController.ConfigurePhysicsCarrier(physicsCarrier);

            WorkshopInteractor interactor = systemsObj.AddComponent<WorkshopInteractor>();
            interactor.ConfigureReferences(workshopController, buildManager, mainCam, maxRange: 5.2f);

            // 3. Diegetic Painterly Workshop Bay (3D Part Shelves + 3D Workshop PC + 3D Sticker Printer) + 5-Zone Proving Ground
            BuildProvingGroundWorld(partCatalog, materials, contractManager, pickupSfx, computerOpenSfx, printerPrintSfx, rattleLooseSfx, partRemoveSfx, out StickerPrinter stickerPrinter, out CatCompanion catCompanion);
            WireWorkshopCat(catCompanion, catCareManager, workshopController);

            // 4. EventSystem & Persistent MusicManager (singleton auto-dedupes if arriving from MainMenu)
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();
            CreateSceneMusicManager();

            // 5. Ultra-Minimal Diegetic HUD + 3D PC Terminal UI + Pause Menu + Wiring/Result Modals
            CreateDiegeticWorkshopCanvas(workshopController, partCatalog, simManager, catCareManager, routeEventDirector, careerManager, stickerPrinter);

            EditorSceneManager.SaveScene(scene, VehicleSandboxScenePath);
        }

        public static void RegisterBuildSettingsWithMainMenuFirst()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(VehicleSandboxScenePath, true)
            };

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TownScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(TownScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(WorkshopScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(WorkshopScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static void RegisterBuildSettingsWithSandboxFirst() => RegisterBuildSettingsWithMainMenuFirst();

        private static void ConfigureStorybookLighting(Dictionary<string, Material> materials, float fogStart, float fogEnd, Color? fogColor = null)
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.25f;
            dirLight.color = new Color(1.00f, 0.94f, 0.80f);
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.62f;
            lightObj.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            if (materials.TryGetValue("StorybookSkybox", out Material skyMat) && skyMat != null)
            {
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.80f, 0.87f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.98f, 0.91f, 0.78f);
            RenderSettings.ambientGroundColor = new Color(0.66f, 0.70f, 0.56f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor ?? new Color(0.95f, 0.92f, 0.84f);
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        private static void ConfigureDiegeticUiSprites()
        {
            string[] sprites =
            {
                "Logo_IThinkIGotIt.png",
                "UI_PanelRounded.png",
                "UI_ButtonWatercolor.png",
                "Btn_BuildMode.png",
                "Btn_SimulateMode.png",
                "Btn_WiringMode.png",
                "Icon_ContractPass.png",
                "Icon_ContractFail.png",
                "Icon_Heat.png",
                "Icon_Phone.png",
                "Icon_PhoneMissed.png",
                "Icon_CatHealth.png",
                "Icon_CatWeight.png",
                "Icon_CatFood.png"
            };

            for (int i = 0; i < sprites.Length; i++)
            {
                string path = $"{ArtUiPath}/{sprites[i]}";
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }
                if (sprites[i] == "UI_PanelRounded.png" || sprites[i] == "UI_ButtonWatercolor.png")
                {
                    Vector4 border = new Vector4(42f, 42f, 42f, 42f);
                    if (importer.spriteBorder != border)
                    {
                        importer.spriteBorder = border;
                        changed = true;
                    }
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        private static void BuildProvingGroundWorld(
            PartCatalogSO partCatalog,
            Dictionary<string, Material> materials,
            ContractManager contractManager,
            AudioClip pickupSfx,
            AudioClip computerOpenSfx,
            AudioClip printerPrintSfx,
            AudioClip rattleLooseSfx,
            AudioClip stickerPeelSfx,
            out StickerPrinter stickerPrinter,
            out CatCompanion catCompanion)
        {
            GameObject root = new GameObject("VehicleProvingGround");

            // Seamless 500x500m watercolor meadow ground
            // The original 500x500 meadow is left untouched (density v2 acceptance) and a matching
            // north extension carries the single 580 m route out to the new terminal pad (z = 580).
            GameObject ground = CreateBox(
                "ProvingGround_Meadow", root.transform,
                new Vector3(0f, -0.5f, 95f), new Vector3(500f, 1f, 500f),
                materials["TownGrass"], GameLayers.WorkshopFloor);
            ground.tag = "WorkshopFloor";

            GameObject groundNorth = CreateBox(
                "ProvingGround_NorthExtension", root.transform,
                new Vector3(0f, -0.5f, 490f), new Vector3(500f, 1f, 300f),
                materials["TownGrass"], GameLayers.WorkshopFloor);
            groundNorth.tag = "WorkshopFloor";

            // Low Storybook perimeter walls
            CreateBox("Border_North", root.transform, new Vector3(0f, 2.5f, 628f), new Vector3(500f, 5f, 3f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Border_South", root.transform, new Vector3(0f, 2.5f, -158f), new Vector3(500f, 5f, 3f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Border_East", root.transform, new Vector3(248f, 2.5f, 235f), new Vector3(3f, 5f, 790f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Border_West", root.transform, new Vector3(-248f, 2.5f, 235f), new Vector3(3f, 5f, 790f), materials["WorkshopWall"], GameLayers.WorkshopFloor);

            // === 1. STORYBOOK DIEGETIC WORKSHOP BAY ===
            GameObject workshop = new GameObject("WorkshopBay");
            workshop.transform.SetParent(root.transform, false);
            CreateVisualDecal("WorkshopTileFloor", workshop.transform, new Vector3(0f, 0.005f, -1f), new Vector3(22f, 0.01f, 22f), materials["WorkshopFloor"]);
            CreateVisualDecal("BuildPad_Trim", workshop.transform, new Vector3(0f, 0.011f, 0f), new Vector3(10.6f, 0.012f, 10.6f), materials["IndustrialYellow"]);
            CreateVisualDecal("BuildPad_Inner", workshop.transform, new Vector3(0f, 0.016f, 0f), new Vector3(9.5f, 0.012f, 9.5f), materials["WorkshopFloor"]);
            CreateBox("BayWall_West", workshop.transform, new Vector3(-11f, 3.5f, -1f), new Vector3(0.6f, 7f, 22f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("BayWall_East", workshop.transform, new Vector3(11f, 3.5f, -1f), new Vector3(0.6f, 7f, 22f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("BayWall_Back", workshop.transform, new Vector3(0f, 3.5f, -12f), new Vector3(22.6f, 7f, 0.6f), materials["WorkshopWall"], GameLayers.WorkshopFloor);

            // Timber framing, rafters & terracotta gable awning
            CreateBox("BayTimber_FrontBeam", workshop.transform, new Vector3(0f, 6.8f, 10f), new Vector3(22.6f, 1.0f, 0.8f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("BayTimber_PostW", workshop.transform, new Vector3(-10.5f, 3.5f, 9.8f), new Vector3(0.75f, 7f, 0.75f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("BayTimber_PostE", workshop.transform, new Vector3(10.5f, 3.5f, 9.8f), new Vector3(0.75f, 7f, 0.75f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("BayRafter_1", workshop.transform, new Vector3(0f, 6.7f, 3f), new Vector3(22f, 0.55f, 0.55f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("BayRafter_2", workshop.transform, new Vector3(0f, 6.7f, -4f), new Vector3(22f, 0.55f, 0.55f), materials["TownTimber"], GameLayers.WorkshopFloor);
            // === 1B. PHYSICAL 3D PART SHELF RACKS (ALL 18 VEHICLE PARTS!) ===
            BuildWorkshopPartShelves(workshop.transform, partCatalog, materials, pickupSfx);

            // === 1C. PHYSICAL 3D WORKSHOP COMPUTER DESK + COUNTERFEIT STICKER PRINTER ===
            BuildWorkshopComputerDesk(workshop.transform, materials, computerOpenSfx, printerPrintSfx, rattleLooseSfx, stickerPeelSfx, out stickerPrinter);

            // === 1D. WORKSHOP CAT ON ITS CUSHION (interactable with [E]) ===
            BuildWorkshopCatCompanion(workshop.transform, materials, out CatCompanion builtCat);
            catCompanion = builtCat;

            // === 2. SINGLE CONTINUOUS ROUTE (Sticker_Peel_And_Single_Route_v1 §3) ===
            // The 4 old parallel lanes (speed bumps / jump lane / steep hill lane / narrow bridge lane) are
            // collapsed into ONE continuous corridor running from the workshop door (z = 24) to the new
            // terminal delivery pad at z = 580 (~556 m of route), escalating easy -> hard over 5 sections:
            //   S1 24..100 warm-up straight | S2 100..210 staggered speed bumps | S3 210..340 steep climb+descent
            //   S4 340..465 narrow timber bridge + rock chicanes | S5 465..590 jump ramp / slow bypass -> terminal
            GameObject route = new GameObject("Track_SingleRoute");
            route.transform.SetParent(root.transform, false);

            GameObject routeS1 = CreateRouteSection("Route_S1_WarmUp", route.transform, 0, 24f, 100f);
            GameObject routeS2 = CreateRouteSection("Route_S2_RoughBumps", route.transform, 1, 100f, 210f);
            GameObject routeS3 = CreateRouteSection("Route_S3_SteepHill", route.transform, 2, 210f, 340f);
            GameObject routeS4 = CreateRouteSection("Route_S4_NarrowBridge", route.transform, 3, 340f, 465f);
            GameObject routeS5 = CreateRouteSection("Route_S5_JumpAndDelivery", route.transform, 4, 465f, 614f);

            // Garage exit plaza — the only wide apron, everything beyond it is the single corridor.
            CreateVisualDecal("GarageExit_Plaza", route.transform, new Vector3(8f, 0.006f, 24f), new Vector3(118f, 0.01f, 28f), materials["TownRoad"]);

            // --- SECTION 1 (z 24..100): wide warm-up straight, 18 m across ---
            CreateVisualDecal("S1_Road", routeS1.transform, new Vector3(0f, 0.007f, 62f), new Vector3(18f, 0.01f, 76f), materials["TownRoad"]);
            CreateVisualDecal("S1_ChevronStart", routeS1.transform, new Vector3(0f, 0.012f, 30f), new Vector3(9f, 0.01f, 1.2f), materials["IndustrialYellow"]);
            CreateGuardRailRun("S1_GuardW", routeS1.transform, -10.4f, 44f, 98f, materials);
            CreateGuardRailRun("S1_GuardE", routeS1.transform, 10.4f, 44f, 98f, materials);

            // --- SECTION 2 (z 100..210): 9 staggered speed bumps on a 14 m corridor ---
            CreateVisualDecal("S2_Road", routeS2.transform, new Vector3(0f, 0.007f, 155f), new Vector3(14f, 0.01f, 110f), materials["TownRoad"]);
            for (int i = 0; i < 9; i++)
            {
                float bumpZ = 108f + i * 11.5f;
                float bumpX = (i % 2 == 0) ? -3.4f : 3.4f;
                CreateBox($"S2_SpeedBump_{i + 1}", routeS2.transform,
                    new Vector3(bumpX, 0.10f, bumpZ), new Vector3(9.0f, 0.20f, 1.05f),
                    i % 2 == 0 ? materials["IndustrialYellow"] : materials["WarningOrange"], GameLayers.WorkshopFloor);
            }
            CreateGuardRailRun("S2_GuardW", routeS2.transform, -8.4f, 102f, 208f, materials);
            CreateGuardRailRun("S2_GuardE", routeS2.transform, 8.4f, 102f, 208f, materials);

            // --- SECTION 3 (z 210..340): 14.5 deg climb to a 10 m plateau, then the descent ---
            float climbAngle = 14.5f;
            float climbLen = 10.0f / Mathf.Sin(climbAngle * Mathf.Deg2Rad);
            float climbSpan = climbLen * Mathf.Cos(climbAngle * Mathf.Deg2Rad);
            float plateauStartZ = 210f + climbSpan;
            float plateauLength = 40f;
            float plateauEndZ = plateauStartZ + plateauLength;
            float plateauCenterZ = plateauStartZ + plateauLength * 0.5f;
            float descentEndZ = plateauEndZ + climbSpan;

            CreateVisualDecal("S3_Approach", routeS3.transform, new Vector3(0f, 0.007f, 214f), new Vector3(13f, 0.01f, 10f), materials["TownRoad"]);
            PlaceSeamlessRampZ("S3_ClimbSlope", routeS3.transform, x: 0f, zStart: 210f, yStart: 0f, length: climbLen, width: 13f, thickness: 0.8f, angleDeg: climbAngle, materials["TownRoad"]);
            CreateBox("S3_Plateau", routeS3.transform, new Vector3(0f, 5.0f, plateauCenterZ), new Vector3(26f, 10.0f, plateauLength), materials["TownGrass"], GameLayers.WorkshopFloor);
            CreateVisualDecal("S3_PlateauRoad", routeS3.transform, new Vector3(0f, 10.015f, plateauCenterZ), new Vector3(12.4f, 0.015f, plateauLength - 1.2f), materials["TownRoad"]);
            CreateVisualDecal("S3_PlateauRing", routeS3.transform, new Vector3(0f, 10.022f, plateauCenterZ), new Vector3(9.5f, 0.015f, 9.5f), materials["IndustrialYellow"]);
            PlaceSeamlessRampZ("S3_DescentSlope", routeS3.transform, x: 0f, zStart: plateauEndZ, yStart: 10.0f, length: climbLen, width: 13f, thickness: 0.8f, angleDeg: -climbAngle, materials["TownRoad"]);
            CreateVisualDecal("S3_RunOut", routeS3.transform, new Vector3(0f, 0.007f, descentEndZ + 4f), new Vector3(13f, 0.01f, 10f), materials["TownRoad"]);

            // Sloped berms guard the climb/descent, flat berms guard the plateau lip.
            for (int side = -1; side <= 1; side += 2)
            {
                float gy = 1.0f;
                PlaceSeamlessRampZ($"S3_ClimbBerm_{(side < 0 ? "W" : "E")}", routeS3.transform, x: side * 7.2f, zStart: 210f, yStart: gy, length: climbLen, width: 0.8f, thickness: 1.6f, angleDeg: climbAngle, materials["TownGrass"]);
                PlaceSeamlessRampZ($"S3_DescendBerm_{(side < 0 ? "W" : "E")}", routeS3.transform, x: side * 7.2f, zStart: plateauEndZ, yStart: 10f + gy, length: climbLen, width: 0.8f, thickness: 1.6f, angleDeg: -climbAngle, materials["TownGrass"]);
                CreateBox($"S3_PlateauBerm_{(side < 0 ? "W" : "E")}", routeS3.transform,
                    new Vector3(side * 7.2f, 10.55f, plateauCenterZ), new Vector3(0.8f, 1.1f, plateauLength), materials["TownGrass"], GameLayers.WorkshopFloor);
            }

            // --- SECTION 4 (z 340..465): 5.2 m wide timber bridge 2.6 m up, rails with a gap, rock chicanes ---
            float bridgeAngle = 8f;
            float bridgeHeight = 2.6f;
            float bridgeRampLen = bridgeHeight / Mathf.Sin(bridgeAngle * Mathf.Deg2Rad);
            float bridgeRampSpan = bridgeRampLen * Mathf.Cos(bridgeAngle * Mathf.Deg2Rad);
            float bridgeStartZ = 348f;
            float deckStartZ = bridgeStartZ + bridgeRampSpan;
            float deckLen = 51f;
            float deckEndZ = deckStartZ + deckLen;

            CreateVisualDecal("S4_Approach", routeS4.transform, new Vector3(0f, 0.007f, 344f), new Vector3(9f, 0.01f, 10f), materials["TownRoad"]);
            CreateVisualDecal("S4_RunOut", routeS4.transform, new Vector3(0f, 0.007f, deckEndZ + bridgeRampSpan + 14f), new Vector3(10f, 0.01f, 30f), materials["TownRoad"]);
            CreateVisualDecal("S4_CreekBed", routeS4.transform, new Vector3(0f, 0.018f, deckStartZ + deckLen * 0.5f), new Vector3(30f, 0.015f, 42f), materials["SteelGray"]);
            PlaceSeamlessRampZ("S4_RampIn", routeS4.transform, x: 0f, zStart: bridgeStartZ, yStart: 0f, length: bridgeRampLen, width: 5.6f, thickness: 0.45f, angleDeg: bridgeAngle, materials["TownTimber"]);
            CreateBox("S4_Deck", routeS4.transform, new Vector3(0f, bridgeHeight - 0.25f, deckStartZ + deckLen * 0.5f), new Vector3(5.2f, 0.5f, deckLen), materials["TownTimber"], GameLayers.WorkshopFloor);
            // Deck rails deliberately split so a short open notch per side tests steering discipline.
            for (int side = -1; side <= 1; side += 2)
            {
                float railX = side * 2.55f;
                float segA = 20f;
                float segB = deckLen - segA - 7f;
                CreateBox($"S4_Rail{(side < 0 ? "W" : "E")}_A", routeS4.transform, new Vector3(railX, bridgeHeight + 0.45f, deckStartZ + segA * 0.5f), new Vector3(0.32f, 0.9f, segA), materials["WarningOrange"], GameLayers.WorkshopFloor);
                CreateBox($"S4_Rail{(side < 0 ? "W" : "E")}_B", routeS4.transform, new Vector3(railX, bridgeHeight + 0.45f, deckEndZ - segB * 0.5f), new Vector3(0.32f, 0.9f, segB), materials["WarningOrange"], GameLayers.WorkshopFloor);
            }
            CreateBox("S4_Pier1", routeS4.transform, new Vector3(0f, bridgeHeight * 0.5f - 0.1f, deckStartZ + 10f), new Vector3(4.6f, bridgeHeight, 1.4f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("S4_Pier2", routeS4.transform, new Vector3(0f, bridgeHeight * 0.5f - 0.1f, deckEndZ - 10f), new Vector3(4.6f, bridgeHeight, 1.4f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            PlaceSeamlessRampZ("S4_RampOut", routeS4.transform, x: 0f, zStart: deckEndZ, yStart: bridgeHeight, length: bridgeRampLen, width: 5.6f, thickness: 0.45f, angleDeg: -bridgeAngle, materials["TownTimber"]);
            // Rock/cones chicanes squeeze the lane at both bridge mouths.
            float[] chicaneZ = { bridgeStartZ - 4f, deckEndZ + bridgeRampSpan + 4f, deckEndZ + bridgeRampSpan + 12f };
            for (int i = 0; i < chicaneZ.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    CreateBox($"S4_Chicane_{i + 1}_{(side < 0 ? "W" : "E")}", routeS4.transform,
                        new Vector3(side * (2.9f + (i % 2) * 0.5f), 0.3f, chicaneZ[i]), new Vector3(1.1f, 0.6f, 0.9f),
                        materials["MeshStoneGray"], GameLayers.WorkshopFloor);
                }
            }
            CreateGuardRailRun("S4_ApproachGuardW", routeS4.transform, -6.2f, 340f, 346f, materials);
            CreateGuardRailRun("S4_ApproachGuardE", routeS4.transform, 6.2f, 340f, 346f, materials);

            // --- SECTION 5 (z 465..590): jump ramp with a slow bypass lane, then the terminal pad ---
            CreateVisualDecal("S5_Road", routeS5.transform, new Vector3(0f, 0.007f, 539.5f), new Vector3(16f, 0.01f, 149f), materials["TownRoad"]);
            PlaceSeamlessRampZ("S5_JumpRamp", routeS5.transform, x: -4.2f, zStart: 470f, yStart: 0f, length: 8.6f, width: 7.2f, thickness: 0.5f, angleDeg: 15f, materials["WarningOrange"]);
            CreateBox("S5_JumpRampSupport", routeS5.transform, new Vector3(-4.2f, 0.55f, 477.5f), new Vector3(7.0f, 1.1f, 1.2f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateVisualDecal("S5_Landing", routeS5.transform, new Vector3(-4.2f, 0.012f, 494f), new Vector3(8.4f, 0.01f, 26f), materials["IndustrialYellow"]);
            CreateVisualDecal("S5_BypassLane", routeS5.transform, new Vector3(5.6f, 0.014f, 486f), new Vector3(4.4f, 0.01f, 40f), materials["TownTimber"]);
            for (int i = 0; i < 7; i++)
            {
                float coneZ = 467f + i * 6f;
                CreateBox($"S5_BypassCone_{i + 1}", routeS5.transform, new Vector3(3.2f, 0.35f, coneZ), new Vector3(0.35f, 0.7f, 0.35f), materials["WarningOrange"], GameLayers.WorkshopFloor);
                CreateBox($"S5_BypassEdge_{i + 1}", routeS5.transform, new Vector3(8.0f, 0.25f, coneZ), new Vector3(0.25f, 0.5f, 0.9f), materials["MeshStoneGray"], GameLayers.WorkshopFloor);
            }
            CreateVisualDecal("S5_TerminalApproach", routeS5.transform, new Vector3(0f, 0.012f, 584f), new Vector3(17f, 0.01f, 60f), materials["TownRoad"]);
            CreateGuardRailRun("S5_GuardW", routeS5.transform, -8.6f, 467f, 575f, materials);
            CreateGuardRailRun("S5_GuardE", routeS5.transform, 8.6f, 467f, 575f, materials);

            // --- Every route section carries a SingleRouteSection marker so tests can prove continuity ---
            CreateVisualDecal("Route_TerminalPad", route.transform, new Vector3(0f, 0.012f, 604f), new Vector3(22f, 0.01f, 22f), materials["IndustrialYellow"]);

            // Distance posts + flags now run the whole 550 m instead of the old 200 m.
            for (int m = 1; m <= 12; m++)
            {
                float z = m * 50f;
                float postX = (z > 340f && z < 440f) ? 7.4f : 10.5f;
                CreateBox($"DistancePostL_{m * 50}m", route.transform, new Vector3(-postX, 2.2f, z), new Vector3(0.6f, 4.4f, 0.6f), materials["TownTimber"], GameLayers.WorkshopFloor);
                CreateBox($"DistancePostR_{m * 50}m", route.transform, new Vector3(postX, 2.2f, z), new Vector3(0.6f, 4.4f, 0.6f), materials["TownTimber"], GameLayers.WorkshopFloor);
                CreateBox($"DistanceFlag_{m * 50}m", route.transform, new Vector3(postX, 4.1f, z), new Vector3(2.0f, 0.8f, 0.25f), m % 2 == 0 ? materials["IndustrialYellow"] : materials["WarningOrange"], GameLayers.WorkshopFloor);
            }

            // === 3. DELIVERY ZONES — all of them sit ON the single route (v1 §3.3) ===
            GameObject zones = new GameObject("DeliveryZones");
            zones.transform.SetParent(root.transform, false);
            CreateDeliveryZone("Zone_CraneLiftPad", "Crane Lift Pad", new Vector3(0f, 0f, 70f), new Vector3(12f, 6f, 12f), zones.transform, materials, contractManager);
            CreateDeliveryZone("Zone_HilltopTower", "Hilltop Tower", new Vector3(0f, 10f, plateauCenterZ), new Vector3(14f, 6f, 14f), zones.transform, materials, contractManager);
            CreateDeliveryZone("Zone_BridgeDepot", "Bridge Depot", new Vector3(0f, 0f, 448f), new Vector3(14f, 6f, 14f), zones.transform, materials, contractManager);
            CreateDeliveryZone("Zone_DockA", "Dock A", new Vector3(0f, 0f, 604f), new Vector3(20f, 6f, 20f), zones.transform, materials, contractManager);

            // === 8. STORYBOOK TOWN & COUNTRYSIDE SET DRESSING (12 Blender environment models) ===
            DressStorybookWorld(root.transform, materials);

            // === 9. LEVEL DENSITY PASS V2 (6 Set Pieces >= 220 props, Terrain Relief, Decals, Sky & 3D Ambience) ===
            AddTerrainRelief(root.transform, materials);
            DressLivingWorldV2(root.transform, materials);

            // === 10. STAGE DENSITY v3 (P1 layered density + P2 horizon/city backdrop) ===
            DressStageDensityV3(root.transform, materials);
            AddHorizonBackdropV3(root.transform, materials);
        }

        /// <summary>
        /// Fills the countryside with the 6 SM_Env_* Storybook props so the proving ground never looks
        /// empty: village houses, spinning barn windmills, water-tower landmarks, roadside fences with
        /// lamps, ~36 pine trees and rock clusters, all ringed by soft green hills that close the horizon.
        /// Nothing is placed on the road, the 5 obstacle lanes, the workshop bay or the delivery zones.
        /// </summary>
        private static void DressStorybookWorld(Transform worldRoot, Dictionary<string, Material> materials)
        {
            GameObject scenery = new GameObject("StorybookScenery");
            scenery.transform.SetParent(worldRoot, false);

            Material houseRoofFallback = materials["MeshRoofTile"];

            // 1. Village: 6 storybook houses lined along the road, facing it
            Vector3[] housePositions =
            {
                new Vector3(-70f, 0f, 44f), new Vector3(-88f, 0f, 84f), new Vector3(-72f, 0f, 132f),
                new Vector3(74f, 0f, 52f), new Vector3(92f, 0f, 106f), new Vector3(78f, 0f, 178f)
            };
            float[] houseYaws = { 88f, 74f, 96f, -80f, -96f, -84f };
            float[] houseHeights = { 5.2f, 4.6f, 5.6f, 5.0f, 5.4f, 4.8f };
            for (int i = 0; i < housePositions.Length; i++)
            {
                CreateEnvFbxProp(
                    $"StorybookHouse_{i + 1}", scenery.transform, "SM_Env_StorybookHouse.fbx",
                    housePositions[i], houseYaws[i], houseHeights[i], materials, houseRoofFallback,
                    addSolidCollider: true, extraScaleXZ: 1.0f);
            }

            // 2. Barn windmills with rotating sails (2)
            CreateWindmillProp("BarnWindmill_1", scenery.transform, new Vector3(-100f, 0f, 22f), 90f, 9.8f, 38f, materials);
            CreateWindmillProp("BarnWindmill_2", scenery.transform, new Vector3(104f, 0f, 208f), -90f, 9.2f, -46f, materials);

            // 3. Water towers as landmarks (2 — WaterTower_1 pulled closer to ~150 m per Density Pass v2)
            CreateEnvFbxProp("WaterTower_1", scenery.transform, "SM_Env_WaterTower.fbx",
                new Vector3(-64f, 0f, 152f), 24f, 10.5f, materials, materials["MeshSteelGray"], addSolidCollider: true);
            CreateEnvFbxProp("WaterTower_2", scenery.transform, "SM_Env_WaterTower.fbx",
                new Vector3(108f, 0f, 34f), -32f, 9.8f, materials, materials["MeshSteelGray"], addSolidCollider: true);

            // 4. Fences + lamps: both sides of the main road and around the workshop bay
            // Upright SM_Env_FenceAndLamp is 3.76 m tall (streetlamp post ~3.8 m, wooden fence ~1.2 m).
            for (int i = 0; i < 13; i++)
            {
                float z = 40f + i * 16f;
                CreateEnvFbxProp($"FenceRoadL_{i}", scenery.transform, "SM_Env_FenceAndLamp.fbx",
                    new Vector3(-13.2f, 0f, z), 90f, 3.8f, materials, materials["MeshTownTimber"], addSolidCollider: false);
                CreateEnvFbxProp($"FenceRoadR_{i}", scenery.transform, "SM_Env_FenceAndLamp.fbx",
                    new Vector3(13.2f, 0f, z + 8f), -90f, 3.8f, materials, materials["MeshTownTimber"], addSolidCollider: false);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = -10f + i * 6.5f;
                CreateEnvFbxProp($"FenceYardL_{i}", scenery.transform, "SM_Env_FenceAndLamp.fbx",
                    new Vector3(-13.4f, 0f, z), 90f, 3.8f, materials, materials["MeshTownTimber"], addSolidCollider: false);
                CreateEnvFbxProp($"FenceYardR_{i}", scenery.transform, "SM_Env_FenceAndLamp.fbx",
                    new Vector3(13.4f, 0f, z), -90f, 3.8f, materials, materials["MeshTownTimber"], addSolidCollider: false);
            }

            // 5. 36 pine trees, 2 size families, replacing the old round sphere trees
            Vector3[] pinePositions =
            {
                new Vector3(-22f, 0f, -22f), new Vector3(22f, 0f, -22f), new Vector3(-26f, 0f, 12f), new Vector3(26f, 0f, 14f),
                new Vector3(-20f, 0f, 60f), new Vector3(20f, 0f, 72f), new Vector3(-22f, 0f, 96f), new Vector3(20f, 0f, 108f),
                new Vector3(-21f, 0f, 140f), new Vector3(21f, 0f, 152f), new Vector3(-24f, 0f, 184f), new Vector3(22f, 0f, 196f),
                new Vector3(-20f, 0f, 228f), new Vector3(20f, 0f, 236f), new Vector3(-46f, 0f, 24f), new Vector3(46f, 0f, 30f),
                new Vector3(-46f, 0f, 78f), new Vector3(42f, 0f, 92f), new Vector3(-48f, 0f, 136f), new Vector3(44f, 0f, 148f),
                new Vector3(-44f, 0f, 196f), new Vector3(46f, 0f, 214f), new Vector3(-58f, 0f, 62f), new Vector3(60f, 0f, 76f),
                new Vector3(-58f, 0f, 168f), new Vector3(62f, 0f, 186f), new Vector3(-24f, 0f, 268f), new Vector3(30f, 0f, 272f),
                new Vector3(-108f, 0f, 62f), new Vector3(-104f, 0f, 148f), new Vector3(112f, 0f, 84f), new Vector3(116f, 0f, 162f),
                new Vector3(-12f, 0f, -34f), new Vector3(12f, 0f, -34f), new Vector3(-34f, 0f, -40f), new Vector3(34f, 0f, -42f)
            };
            for (int i = 0; i < pinePositions.Length; i++)
            {
                float height = i % 3 == 0 ? 10.5f : (i % 3 == 1 ? 7.6f : 8.9f);
                CreateEnvFbxProp($"PineTree_{i + 1}", scenery.transform, "SM_Env_PineTree.fbx",
                    pinePositions[i], (i * 37f) % 360f, height, materials, materials["MeshFoliageGreen"], addSolidCollider: false);
            }

            // 6. Rock clusters scattered around the outskirts
            Vector3[] rockPositions =
            {
                new Vector3(-118f, 0f, 96f), new Vector3(120f, 0f, 132f), new Vector3(-96f, 0f, 240f),
                new Vector3(88f, 0f, 252f), new Vector3(-44f, 0f, -26f), new Vector3(46f, 0f, -28f),
                new Vector3(-136f, 0f, 168f), new Vector3(134f, 0f, 52f)
            };
            for (int i = 0; i < rockPositions.Length; i++)
            {
                CreateEnvFbxProp($"RockCluster_{i + 1}", scenery.transform, "SM_Env_RockCluster.fbx",
                    rockPositions[i], (i * 53f) % 360f, 3.2f + (i % 3) * 1.2f, materials, materials["MeshStoneGray"], addSolidCollider: false);
            }

            // 7. Rolling green hills all the way around the horizon (360 degrees)
            // Hand-placed ring of soft hills that closes the horizon 360 degrees WITHOUT covering the
            // road corridor (|x| <= 16), the far turnaround / Dock A zone (z <= 250) or the test lanes.
            GameObject hills = new GameObject("HorizonHills");
            hills.transform.SetParent(scenery.transform, false);
            Vector3[] hillPositions =
            {
                new Vector3(-205f, 0f, -40f), new Vector3(-232f, 0f, 70f), new Vector3(-215f, 0f, 165f), new Vector3(-198f, 0f, 262f),
                new Vector3(205f, 0f, -50f), new Vector3(236f, 0f, 78f), new Vector3(212f, 0f, 172f), new Vector3(200f, 0f, 268f),
                new Vector3(-196f, 0f, 330f), new Vector3(196f, 0f, 336f),
                new Vector3(-120f, 0f, 392f), new Vector3(95f, 0f, 404f), new Vector3(120f, 0f, 392f),
                new Vector3(-120f, 0f, -168f), new Vector3(0f, 0f, -182f), new Vector3(120f, 0f, -168f)
            };
            Vector3 horizonCenter = new Vector3(0f, 0f, 110f);
            for (int i = 0; i < hillPositions.Length; i++)
            {
                GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"Hill_{i + 1}";
                Object.DestroyImmediate(hill.GetComponent<Collider>());
                hill.transform.SetParent(hills.transform, false);
                // Density Pass v2: pull horizon hills 20 m closer and shrink height by 20% for a stronger silhouette.
                Vector3 toCenter = (horizonCenter - hillPositions[i]);
                toCenter.y = 0f;
                Vector3 pulledPos = hillPositions[i] + toCenter.normalized * 20f;
                float width = 92f + (i % 4) * 22f;
                if (Mathf.Abs(pulledPos.x) - width * 0.5f < 12f && pulledPos.z > -40f && pulledPos.z < 620f)
                {
                    pulledPos.x = (pulledPos.x >= 0f ? 1f : -1f) * (width * 0.5f + 16f);
                    Debug.Log($"[ITGI HorizonHills] Moved Hill_{i + 1} outside route corridor to x={pulledPos.x:F1}.");
                }
                hill.transform.position = pulledPos + Vector3.down * 6.4f;
                float height = (30f + (i % 3) * 9f) * 0.80f;
                hill.transform.localScale = new Vector3(width, height, width);
                MeshRenderer hr = hill.GetComponent<MeshRenderer>();
                if (hr != null) hr.sharedMaterial = i % 2 == 0 ? materials["TownGrass"] : materials["MeshFoliageGreen"];
                MarkStaticBatchingRecursive(hill);
            }
        }

        /// <summary>
        /// Returns true if a world XZ position (inflated by optional margin) lies inside any restricted
        /// gameplay corridor from Level_Density_Pass_v2.md (main road, garage exit plaza, jump lane,
        /// steep hill + plateau, narrow bridge, delivery zones, or workshop bay).
        /// </summary>
        public static bool IsInRestrictedZone(Vector3 pos, float margin = 0f)
        {
            float x = pos.x;
            float z = pos.z;

            // 1. Single continuous route corridor: |x| <= 10.5, z in [11, 600] (Sticker Peel v1 §3)
            if (Mathf.Abs(x) <= 10.5f + margin && z >= 11f - margin && z <= 600f + margin) return true;

            // 2. GarageExit_Plaza: x in [-51, 67], z in [10, 38]
            if (x >= -51f - margin && x <= 67f + margin && z >= 10f - margin && z <= 38f + margin) return true;

            // 3. Jump ramp lane: x in [21, 35], z in [35, 181]
            if (x >= 21f - margin && x <= 35f + margin && z >= 35f - margin && z <= 181f + margin) return true;

            // 4. Steep hill lane (x in [-38, -26], z in [30, 188]) + actual SteepHill_Plateau (x in [-49, -15], z in [111, 146.5])
            if (x >= -38f - margin && x <= -26f + margin && z >= 30f - margin && z <= 188f + margin) return true;
            if (x >= -49f - margin && x <= -15f + margin && z >= 111f - margin && z <= 146.5f + margin) return true;

            // 5. Narrow bridge corridor: x in [50.5, 61.5], z in [35, 201]
            if (x >= 50.5f - margin && x <= 61.5f + margin && z >= 35f - margin && z <= 201f + margin) return true;

            // 6. Delivery zones (Dock A 18x18, Bridge Depot 16x16 actual & spec, Hilltop 18x18 actual & spec, Crane Pad 14x14)
            if (Mathf.Abs(x) <= 9f + margin && Mathf.Abs(z - 246f) <= 9f + margin) return true;
            if (Mathf.Abs(x - 56f) <= 8f + margin && (Mathf.Abs(z - 161f) <= 8f + margin || Mathf.Abs(z - 217f) <= 8f + margin)) return true;
            if (Mathf.Abs(x + 32f) <= 9f + margin && (Mathf.Abs(z - 128.65f) <= 9f + margin || Mathf.Abs(z - 110f) <= 9f + margin)) return true;
            if (Mathf.Abs(x + 24f) <= 7f + margin && Mathf.Abs(z - 20f) <= 7f + margin) return true;

            // 7. Workshop bay: |x| <= 11, z <= 11
            if (Mathf.Abs(x) <= 11f + margin && z <= 11f + margin) return true;

            return false;
        }

        /// <summary>
        /// Stage Density Pass v3 — P1: layered roadside density (L1 1.5-6 m, L2 7-20 m, L3 22-60 m,
        /// L4 70-220 m) over the five themed stretches of the single route (§1.3/§1.4), plus spectators,
        /// grandstands, parked trucks, flag banners, gravel shoulders and the extra ground decals (§1.5/§1.6).
        /// Only ADDS props: every Level Density v2 object stays untouched.
        /// </summary>
        private static void DressStageDensityV3(Transform worldRoot, Dictionary<string, Material> materials)
        {
            GameObject stageRoot = new GameObject("StageDensityV3");
            stageRoot.transform.SetParent(worldRoot, false);

            Material rustMat = materials.ContainsKey("MeshRustMetal") ? materials["MeshRustMetal"] : materials["MeshSteelDark"];
            Material signMat = materials.ContainsKey("MeshSignPaint") ? materials["MeshSignPaint"] : materials["OffWhite"];
            Material grassCardMat = materials.ContainsKey("GrassCard") ? materials["GrassCard"] : materials["MeshFoliageGreen"];
            Material concreteMat = materials.ContainsKey("MeshConcreteGray") ? materials["MeshConcreteGray"] : materials["MeshStoneGray"];

            // ---------- 1.6 gravel shoulders, both sides of the whole route ----------
            GameObject shoulders = new GameObject("StageV3_GravelShoulders");
            shoulders.transform.SetParent(stageRoot.transform, false);
            CreateVisualDecal("ShoulderWest", shoulders.transform, new Vector3(-10.1f, 0.009f, 312f), new Vector3(2f, 0.012f, 576f), materials["TownRoad"]);
            CreateVisualDecal("ShoulderEast", shoulders.transform, new Vector3(10.1f, 0.009f, 312f), new Vector3(2f, 0.012f, 576f), materials["TownRoad"]);

            // ---------- 1.3 L1: roadside band every 7 m, alternating sides ----------
            GameObject l1 = new GameObject("StageV3_L1_Roadside");
            l1.transform.SetParent(stageRoot.transform, false);
            int l1Index = 0;
            for (float z = 26f; z <= 596f; z += 7f)
            {
                l1Index++;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (((l1Index + (side > 0 ? 1 : 0)) % 2) != 0) continue; // alternate sides
                    float x = side * (11.2f + ((l1Index * 3 + (side > 0 ? 1 : 0)) % 4) * 0.9f);
                    Vector3 pos = new Vector3(x, 0f, z + (side > 0 ? 3.5f : 0f));
                    int kind = (l1Index + (side > 0 ? 2 : 0)) % 6;
                    GameObject created = null;
                    switch (kind)
                    {
                        case 0:
                            created = PlaceDensityFbxProp($"StageV3_L1_Cone_{l1Index}", l1.transform, "SM_Prop_TrafficCone.fbx",
                                pos, l1Index * 23f, 0.72f, materials, materials["WarningOrange"], addCollider: false);
                            break;
                        case 1:
                            created = PlaceDensityFbxProp($"StageV3_L1_Barrel_{l1Index}", l1.transform, "SM_Prop_Barrel.fbx",
                                pos, l1Index * 31f, 0.95f, materials, rustMat, addCollider: false);
                            break;
                        case 2:
                            created = PlaceDensityFbxProp($"StageV3_L1_Tyres_{l1Index}", l1.transform, "SM_Prop_TyrePile.fbx",
                                pos, l1Index * 41f, 1.45f, materials, materials["MeshRubberDark"], addCollider: false);
                            break;
                        case 3:
                            created = PlaceDensityFbxProp($"StageV3_L1_Sign_{l1Index}", l1.transform, "SM_Prop_Signpost.fbx",
                                pos, side > 0 ? -90f : 90f, 2.6f, materials, signMat, addCollider: false);
                            break;
                        case 4:
                            created = PlaceDensityFbxProp($"StageV3_L1_TireWall_{l1Index}", l1.transform, "SM_Prop_TireWallSegment.fbx",
                                pos, side > 0 ? -90f : 90f, 1.2f, materials, materials["MeshRubberDark"], addCollider: false);
                            break;
                        default:
                            created = PlaceDensityFbxProp($"StageV3_L1_Bush_{l1Index}", l1.transform, "SM_Prop_BushCluster.fbx",
                                pos, l1Index * 53f, 1.25f, materials, materials["MeshFoliageGreen"], addCollider: false);
                            break;
                    }
                }
            }

            // ---------- 1.3 L2: second row every 14 m ----------
            GameObject l2 = new GameObject("StageV3_L2_BackRow");
            l2.transform.SetParent(stageRoot.transform, false);
            int l2Index = 0;
            for (float z = 40f; z <= 590f; z += 14f)
            {
                l2Index++;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (16.5f + ((l2Index * 5 + (side > 0 ? 2 : 0)) % 4) * 1.8f);
                    Vector3 pos = new Vector3(x, 0f, z + (side > 0 ? 6f : 0f));
                    int kind = (l2Index + (side > 0 ? 1 : 0)) % 5;
                    GameObject created = null;
                    switch (kind)
                    {
                        case 0:
                            created = PlaceDensityFbxProp($"StageV3_L2_Hay_{l2Index}", l2.transform, "SM_Prop_HayBale.fbx",
                                pos, l2Index * 37f, 1.85f, materials, materials["MeshIndustrialYellow"], addCollider: l2Index % 5 == 0);
                            break;
                        case 1:
                            created = PlaceDensityFbxProp($"StageV3_L2_Crate_{l2Index}", l2.transform, "SM_Prop_CrateStack.fbx",
                                pos, l2Index * 44f, 1.65f, materials, materials["MeshWoodPlank"], addCollider: l2Index % 4 == 0);
                            break;
                        case 2:
                            created = PlaceDensityFbxProp($"StageV3_L2_Truck_{l2Index}", l2.transform, "SM_Prop_ParkedTruck.fbx",
                                pos, side > 0 ? -90f : 90f, 1.96f, materials, materials["MeshPaintRed"], addCollider: false);
                            break;
                        case 3:
                            created = PlaceDensityFbxProp($"StageV3_L2_Fence_{l2Index}", l2.transform, "SM_Env_FenceAndLamp.fbx",
                                pos, side > 0 ? -90f : 90f, 3.8f, materials, materials["MeshTownTimber"], addCollider: false);
                            break;
                        default:
                            created = PlaceDensityFbxProp($"StageV3_L2_Scrap_{l2Index}", l2.transform, "SM_Prop_ScrapPile.fbx",
                                pos, l2Index * 61f, 1.25f, materials, rustMat, addCollider: false);
                            break;
                    }
                }
            }

            // ---------- 1.3 L3: backdrop row every 36 m ----------
            GameObject l3 = new GameObject("StageV3_L3_Backdrop");
            l3.transform.SetParent(stageRoot.transform, false);
            int l3Index = 0;
            for (float z = 60f; z <= 580f; z += 36f)
            {
                l3Index++;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (28f + ((l3Index * 7 + (side > 0 ? 3 : 0)) % 5) * 6f);
                    Vector3 pos = new Vector3(x, 0f, z + (side > 0 ? 12f : 0f));
                    int kind = (l3Index + (side > 0 ? 2 : 0)) % 5;
                    GameObject created = null;
                    switch (kind)
                    {
                        case 0:
                            created = PlaceDensityFbxProp($"StageV3_L3_House_{l3Index}", l3.transform, "SM_Env_StorybookHouse.fbx",
                                pos, l3Index * 29f, 5.0f, materials, materials["MeshRoofTile"], addCollider: true);
                            break;
                        case 1:
                            created = PlaceDensityFbxProp($"StageV3_L3_WaterTower_{l3Index}", l3.transform, "SM_Env_WaterTower.fbx",
                                pos, l3Index * 47f, 9.6f, materials, materials["MeshSteelGray"], addCollider: true);
                            break;
                        case 2:
                            created = PlaceDensityFbxProp($"StageV3_L3_Market_{l3Index}", l3.transform, "SM_Prop_MarketStall.fbx",
                                pos, l3Index * 33f, 2.75f, materials, materials["MeshPaintTeal"], addCollider: false);
                            break;
                        case 3:
                            created = PlaceDensityFbxProp($"StageV3_L3_Silo_{l3Index}", l3.transform, "SM_Prop_Silo.fbx",
                                pos, l3Index * 51f, 7.8f, materials, concreteMat, addCollider: true);
                            break;
                        default:
                            created = PlaceDensityFbxProp($"StageV3_L3_Pine_{l3Index}", l3.transform, "SM_Env_PineTree.fbx",
                                pos, l3Index * 67f, 9.5f, materials, materials["MeshFoliageGreen"], addCollider: false);
                            break;
                    }
                }
            }

            // ---------- 1.4 the five themed stretches ----------
            BuildThemeStartPlaza(stageRoot.transform, materials, rustMat, signMat);
            BuildThemeForestBumps(stageRoot.transform, materials, signMat);
            BuildThemeSteepHill(stageRoot.transform, materials, signMat, grassCardMat);
            BuildThemeCanalVillage(stageRoot.transform, materials, signMat);
            BuildThemeRailYard(stageRoot.transform, materials, rustMat, signMat);

            // ---------- 1.5 spectators, grandstands, party life ----------
            GameObject life = new GameObject("StageV3_LifeAndCrowd");
            life.transform.SetParent(stageRoot.transform, false);

            for (int i = 0; i < 26; i++)
            {
                float z = 60f + i * 20f;
                int side = (i % 2 == 0) ? -1 : 1;
                Vector3 pos = new Vector3(side * (12.5f + (i % 3) * 1.6f), 0f, z);
                PlaceDensityFbxProp($"StageV3_Spectator_{i + 1}", life.transform, "SM_Prop_Spectator.fbx",
                    pos, (i * 37f) % 360f, 1.75f, materials, materials["MeshRetroBeige"], addCollider: false);
            }

            PlaceDensityFbxProp("StageV3_GrandStand_Hill", life.transform, "SM_Env_GrandStand.fbx",
                new Vector3(-14.5f, 0f, 250f), 90f, 1.07f, materials, materials["MeshTownTimber"], addCollider: true);
            PlaceDensityFbxProp("StageV3_GrandStand_Dock", life.transform, "SM_Env_GrandStand.fbx",
                new Vector3(14.5f, 0f, 560f), -90f, 1.07f, materials, materials["MeshTownTimber"], addCollider: true);

            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = new Vector3((i % 2 == 0 ? -1f : 1f) * (17f + i * 1.5f), 0f, 120f + i * 120f);
                PlaceDensityFbxProp($"StageV3_ParkedTruck_{i + 1}", life.transform, "SM_Prop_ParkedTruck.fbx",
                    pos, i % 2 == 0 ? 90f : -90f, 1.96f, materials,
                    i % 2 == 0 ? materials["MeshPaintTeal"] : materials["MeshPaintRed"], addCollider: false);
            }

            for (int i = 0; i < 12; i++)
            {
                float z = (i < 6) ? 28f + i * 4f : 300f + (i - 6) * 45f;
                int side = (i % 2 == 0) ? -1 : 1;
                PlaceDensityFbxProp($"StageV3_FlagBanner_{i + 1}", life.transform, "SM_Prop_FlagBanner.fbx",
                    new Vector3(side * 12.5f, 0f, z), side > 0 ? -90f : 90f, 3.3f, materials,
                    materials["MeshPaintRed"], addCollider: false);
            }

            PlaceDensityFbxProp("StageV3_GateArch_Start", life.transform, "SM_Prop_GateArch.fbx",
                new Vector3(0f, 0f, 30f), 0f, 4.6f, materials, materials["MeshIndustrialYellow"], addCollider: false);
            PlaceDensityFbxProp("StageV3_GateArch_Dock", life.transform, "SM_Prop_GateArch.fbx",
                new Vector3(0f, 0f, 590f), 180f, 4.6f, materials, materials["MeshIndustrialYellow"], addCollider: false);

            // ---------- 1.6 extra road wear + puddles + sand ----------
            GameObject wear = new GameObject("StageV3_RoadWear");
            wear.transform.SetParent(stageRoot.transform, false);
            Material oilMat = materials.ContainsKey("DecalOil") ? materials["DecalOil"] : materials["Charcoal"];
            Material dirtMat = materials.ContainsKey("DecalDirt") ? materials["DecalDirt"] : materials["TownRoad"];
            Material roadWearMat = materials.ContainsKey("DecalRoadWear") ? materials["DecalRoadWear"] : materials["Charcoal"];

            for (int i = 0; i < 40; i++)
            {
                float z = 30f + i * 14f;
                float x = (i % 2 == 0 ? -2.6f : 2.6f) + ((i % 3) - 1) * 0.8f;
                CreateFlatQuadDecal($"StageV3_TireMark_{i + 1}", wear.transform, new Vector3(x, 0.013f, z),
                    (i % 4 == 0 ? 5f : -4f), new Vector2(2.4f, 9f), roadWearMat);
            }
            for (int i = 0; i < 20; i++)
            {
                float z = 45f + i * 27f;
                float x = (i % 2 == 0 ? -4.5f : 4.5f);
                CreateFlatQuadDecal($"StageV3_OilStain_{i + 1}", wear.transform, new Vector3(x, 0.014f, z),
                    i * 41f, new Vector2(2.2f, 1.8f), oilMat);
            }
            for (int i = 0; i < 6; i++)
            {
                CreateFlatQuadDecal($"StageV3_Puddle_{i + 1}", wear.transform,
                    new Vector3((i % 2 == 0 ? -6.2f : 6.2f), 0.011f, 70f + i * 88f), i * 55f,
                    new Vector2(3.4f, 2.0f), materials["MeshPaintTeal"]);
            }
            for (int i = 0; i < 3; i++)
            {
                CreateSandPileProp($"StageV3_SandPile_{i + 1}", wear.transform,
                    new Vector3((i % 2 == 0 ? -12.5f : 12.5f), 0f, 180f + i * 140f), 3.2f, 1.2f, materials);
            }

            Debug.Log("[ITGI StageV3] Layered roadside density + theme props + crowd + wear decals built.");
        }


        // ------------------------------------------------------------------ theme builders (P1 §1.4)

        private static void BuildThemeStartPlaza(Transform parent, Dictionary<string, Material> materials, Material rustMat, Material signMat)
        {
            GameObject theme = new GameObject("StageV3_Theme1_StartPlaza");
            theme.transform.SetParent(parent, false);

            // 3 market stalls, 2 carts, 6 benches, 8 flags along the start apron (z 0..60).
            for (int i = 0; i < 3; i++)
            {
                PlaceDensityFbxProp($"StageV3_T1_Stall_{i + 1}", theme.transform, "SM_Prop_MarketStall.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (14f + i * 2f), 0f, 18f + i * 12f),
                    i % 2 == 0 ? 90f : -90f, 2.75f, materials, materials["MeshPaintTeal"], addCollider: true);
            }
            for (int i = 0; i < 2; i++)
            {
                CreateMarketBenchProp($"StageV3_T1_Cart_{i + 1}", theme.transform,
                    new Vector3((i == 0 ? -1f : 1f) * 15f, 0f, 34f + i * 8f), i == 0 ? 90f : -90f, materials);
            }
            for (int i = 0; i < 6; i++)
            {
                CreateMarketBenchProp($"StageV3_T1_Bench_{i + 1}", theme.transform,
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (13f + (i % 3) * 1.2f), 0f, 12f + i * 8f),
                    i % 2 == 0 ? 90f : -90f, materials);
            }
            for (int i = 0; i < 8; i++)
            {
                PlaceDensityFbxProp($"StageV3_T1_Flag_{i + 1}", theme.transform, "SM_Prop_FlagBanner.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * 12.8f, 0f, 8f + i * 6.5f), 0f, 3.2f, materials,
                    materials["MeshIndustrialYellow"], addCollider: false);
            }
        }

        private static void BuildThemeForestBumps(Transform parent, Dictionary<string, Material> materials, Material signMat)
        {
            GameObject theme = new GameObject("StageV3_Theme2_FarmForest");
            theme.transform.SetParent(parent, false);

            // 10 hay bales, 2 paddock fence runs, 12 pines, 2 carts, 6 fertiliser sacks (z 60..190).
            for (int i = 0; i < 10; i++)
            {
                PlaceDensityFbxProp($"StageV3_T2_Hay_{i + 1}", theme.transform, "SM_Prop_HayBale.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (13.5f + (i % 4) * 1.5f), 0f, 66f + i * 12f),
                    i * 37f, 1.85f, materials, materials["MeshIndustrialYellow"], addCollider: i % 5 == 0);
            }
            for (int i = 0; i < 5; i++)
            {
                CreateSimpleWoodenFence($"StageV3_T2_PaddockA_{i + 1}", theme.transform,
                    new Vector3(-18f, 0f, 78f + i * 6f), 0f, materials);
                CreateSimpleWoodenFence($"StageV3_T2_PaddockB_{i + 1}", theme.transform,
                    new Vector3(18f, 0f, 96f + i * 6f), 0f, materials);
            }
            for (int i = 0; i < 12; i++)
            {
                PlaceDensityFbxProp($"StageV3_T2_Pine_{i + 1}", theme.transform, "SM_Env_PineTree.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (24f + (i % 5) * 4f), 0f, 62f + i * 11f),
                    i * 53f, 9.2f + (i % 3), materials, materials["MeshFoliageGreen"], addCollider: false);
            }
            for (int i = 0; i < 2; i++)
            {
                PlaceDensityFbxProp($"StageV3_T2_Cart_{i + 1}", theme.transform, "SM_Prop_CrateStack.fbx",
                    new Vector3((i == 0 ? -1f : 1f) * 15f, 0f, 110f + i * 40f), i * 60f, 1.65f,
                    materials, materials["MeshWoodPlank"], addCollider: true);
            }
            for (int i = 0; i < 6; i++)
            {
                PlaceDensityFbxProp($"StageV3_T2_Sack_{i + 1}", theme.transform, "SM_Prop_Silo.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (14f + (i % 3) * 1.2f), 0f, 70f + i * 18f),
                    i * 29f, 1.1f, materials, materials["MeshWoodPlank"], addCollider: false);
            }
        }

        private static void BuildThemeSteepHill(Transform parent, Dictionary<string, Material> materials, Material signMat, Material grassCardMat)
        {
            GameObject theme = new GameObject("StageV3_Theme3_SteepHill");
            theme.transform.SetParent(parent, false);

            // Spectator stand + 12 spectators + water tank + four "30%" signs + 20 wildflowers (z 190..320).
            PlaceDensityFbxProp("StageV3_T3_GrandStand", theme.transform, "SM_Env_GrandStand.fbx",
                new Vector3(-15f, 0f, 236f), 90f, 1.07f, materials, materials["MeshTownTimber"], addCollider: true);

            for (int i = 0; i < 12; i++)
            {
                PlaceDensityFbxProp($"StageV3_T3_Spectator_{i + 1}", theme.transform, "SM_Prop_Spectator.fbx",
                    new Vector3(-15.5f + (i % 3) * 1.4f, 0f, 228f + (i / 3) * 2.2f), (i * 47f) % 360f, 1.75f,
                    materials, materials["MeshRetroBeige"], addCollider: false);
            }
            PlaceDensityFbxProp("StageV3_T3_WaterTank", theme.transform, "SM_Env_WaterTower.fbx",
                new Vector3(22f, 0f, 268f), -40f, 9.6f, materials, materials["MeshSteelGray"], addCollider: true);

            for (int i = 0; i < 4; i++)
            {
                PlaceDensityFbxProp($"StageV3_T3_Sign30_{i + 1}", theme.transform, "SM_Prop_Signpost.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * 12.2f, 0f, 205f + i * 26f),
                    i % 2 == 0 ? 90f : -90f, 2.6f, materials, materials["WarningOrange"], addCollider: false);
            }
            for (int i = 0; i < 20; i++)
            {
                PlaceDensityFbxProp($"StageV3_T3_Flower_{i + 1}", theme.transform, "SM_Prop_GrassTuft.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (11.5f + (i % 4) * 1.6f), 0f, 196f + i * 6f),
                    i * 43f, 0.8f, materials, grassCardMat, addCollider: false, castShadows: false);
            }
        }

        private static void BuildThemeCanalVillage(Transform parent, Dictionary<string, Material> materials, Material signMat)
        {
            GameObject theme = new GameObject("StageV3_Theme4_CanalVillage");
            theme.transform.SetParent(parent, false);

            // 4 village houses, 4 market stalls, 1 pier, 10 lanterns, 6 drying cloths (z 320..450).
            for (int i = 0; i < 4; i++)
            {
                PlaceDensityFbxProp($"StageV3_T4_House_{i + 1}", theme.transform, "SM_Env_StorybookHouse.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (22f + (i % 3) * 5f), 0f, 330f + i * 30f),
                    i % 2 == 0 ? 90f : -90f, 5.0f, materials, materials["MeshRoofTile"], addCollider: true);
            }
            for (int i = 0; i < 4; i++)
            {
                PlaceDensityFbxProp($"StageV3_T4_Stall_{i + 1}", theme.transform, "SM_Prop_MarketStall.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (13.5f + (i % 2) * 1.5f), 0f, 340f + i * 26f),
                    i % 2 == 0 ? 90f : -90f, 2.75f, materials, materials["MeshPaintTeal"], addCollider: false);
            }
            CreateSimpleWoodenFence("StageV3_T4_Pier", theme.transform, new Vector3(20f, 0f, 386f), 90f, materials);
            for (int i = 0; i < 10; i++)
            {
                PlaceDensityFbxProp($"StageV3_T4_Lantern_{i + 1}", theme.transform, "SM_Env_FenceAndLamp.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * 11.8f, 0f, 326f + i * 12f),
                    i % 2 == 0 ? 90f : -90f, 3.8f, materials, materials["MeshTownTimber"], addCollider: false);
            }
            for (int i = 0; i < 6; i++)
            {
                CreateBuntingStringProp($"StageV3_T4_Cloth_{i + 1}", theme.transform,
                    new Vector3(-13f, 0f, 334f + i * 18f), new Vector3(-8f, 0f, 334f + i * 18f), materials);
            }
        }

        private static void BuildThemeRailYard(Transform parent, Dictionary<string, Material> materials, Material rustMat, Material signMat)
        {
            GameObject theme = new GameObject("StageV3_Theme5_RailYard");
            theme.transform.SetParent(parent, false);

            // 3 containers, 2 broken rail pieces, 12 loose wheels, 3 switch signs, 1 repair shed (z 450..580).
            for (int i = 0; i < 3; i++)
            {
                CreateShippingContainerProp($"StageV3_T5_Container_{i + 1}", theme.transform,
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (18f + i * 2f), 0f, 462f + i * 34f),
                    i % 2 == 0 ? 90f : -90f,
                    i == 0 ? materials["MeshPaintRed"] : (i == 1 ? materials["MeshPaintTeal"] : materials["MeshIndustrialYellow"]),
                    materials, addCollider: true);
            }
            for (int i = 0; i < 2; i++)
            {
                CreateVisualDecal($"StageV3_T5_Rail_{i + 1}", theme.transform,
                    new Vector3((i == 0 ? -1f : 1f) * 20f, 0.02f, 500f + i * 20f), new Vector3(1.2f, 0.03f, 60f), rustMat);
                CreateBox($"StageV3_T5_Sleeper_{i + 1}", theme.transform,
                    new Vector3((i == 0 ? -1f : 1f) * 20f, 0.08f, 500f + i * 20f), new Vector3(2.6f, 0.14f, 56f),
                    materials["MeshWoodPlank"], GameLayers.WorkshopFloor);
            }
            for (int i = 0; i < 12; i++)
            {
                PlaceDensityFbxProp($"StageV3_T5_Tyre_{i + 1}", theme.transform, "SM_Prop_TyrePile.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (12.5f + (i % 4) * 1.4f), 0f, 456f + i * 10f),
                    i * 31f, 1.35f, materials, materials["MeshRubberDark"], addCollider: false);
            }
            for (int i = 0; i < 3; i++)
            {
                PlaceDensityFbxProp($"StageV3_T5_Switch_{i + 1}", theme.transform, "SM_Prop_Signpost.fbx",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * 12f, 0f, 470f + i * 36f),
                    i % 2 == 0 ? 90f : -90f, 2.6f, materials, materials["MeshIndustrialYellow"], addCollider: false);
            }
            PlaceDensityFbxProp("StageV3_T5_RepairShed", theme.transform, "SM_Prop_Silo.fbx",
                new Vector3(-26f, 0f, 540f), 20f, 6.5f, materials, rustMat, addCollider: true);
        }

        /// <summary>
        /// Stage Density Pass v3 — P2 horizon: 14 near hills (60-120 m, 8-18 m tall), 10 far hills
        /// (200-320 m, 25-45 m) and 16 background town blocks (120-220 m, 8-22 m) on both sides.
        /// </summary>
        private static void AddHorizonBackdropV3(Transform worldRoot, Dictionary<string, Material> materials)
        {
            GameObject horizon = new GameObject("StageV3_HorizonBackdrop");
            horizon.transform.SetParent(worldRoot, false);

            Vector3 centre = new Vector3(0f, 0f, 300f);
            Material grassMat = materials["TownGrass"];
            Material foliageMat = materials["MeshFoliageGreen"];

            for (int i = 0; i < 14; i++)
            {
                float angle = (i * (360f / 14f) + 9f) * Mathf.Deg2Rad;
                float radius = 60f + (i % 4) * 20f;
                float height = 8f + (i % 4) * 3.3f;
                float width = 34f + (i % 3) * 8f;
                Vector3 pos = centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (IsInRestrictedZone(pos, width * 0.5f + 2f)) continue;

                GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"StageV3_NearHill_{i + 1}";
                Object.DestroyImmediate(hill.GetComponent<Collider>());
                hill.transform.SetParent(horizon.transform, false);
                hill.transform.position = new Vector3(pos.x, -height * 0.25f, pos.z);
                hill.transform.localScale = new Vector3(width, height * 2f, width);
                MeshRenderer mr = hill.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = (i % 2 == 0) ? foliageMat : grassMat;
                MarkStaticBatchingRecursive(hill);
            }

            for (int i = 0; i < 10; i++)
            {
                float angle = (i * 36f + 18f) * Mathf.Deg2Rad;
                float radius = 200f + (i % 3) * 40f;
                float height = 25f + (i % 3) * 10f;
                Vector3 pos = centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"StageV3_FarHill_{i + 1}";
                Object.DestroyImmediate(hill.GetComponent<Collider>());
                hill.transform.SetParent(horizon.transform, false);
                float width = 90f + (i % 4) * 26f;
                hill.transform.position = new Vector3(pos.x, -height * 0.3f, pos.z);
                hill.transform.localScale = new Vector3(width, height * 2f, width);
                MeshRenderer mr = hill.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = (i % 2 == 0) ? grassMat : foliageMat;
                MarkStaticBatchingRecursive(hill);
            }

            GameObject city = new GameObject("StageV3_BackTown");
            city.transform.SetParent(horizon.transform, false);
            for (int i = 0; i < 16; i++)
            {
                int side = (i % 2 == 0) ? -1 : 1;
                float radius = 120f + ((i / 2) % 6) * 16f;
                float height = 8f + (i % 5) * 3.5f;
                float z = 40f + i * 34f;
                Vector3 pos = new Vector3(side * radius, 0f, z);

                GameObject block = CreateBox($"StageV3_CityBlock_{i + 1}", city.transform,
                    new Vector3(pos.x, height * 0.5f, pos.z), new Vector3(18f, height, 14f),
                    i % 3 == 0 ? materials["MeshStoneGray"] : materials["WorkshopWall"], GameLayers.WorkshopFloor);
                CreateBox($"StageV3_CityRoof_{i + 1}", block.transform,
                    new Vector3(pos.x, height + 0.6f, pos.z), new Vector3(19f, 1.2f, 15f),
                    materials["TownRoof"], GameLayers.WorkshopFloor);
                MarkStaticBatchingRecursive(block);
            }

            Debug.Log("[ITGI StageV3] Horizon backdrop: near hills / far hills / back town built.");
        }

        /// <summary>
        /// Level Density Pass v2 — Terrain Relief:
        /// Adds 28 rolling ground mounds (height 1.2-3.2 m), roadside shallow ditches at x = ±15.5 (z 40..240),
        /// and 10 mid-range hills (r = 135..162 m, height 12-20 m) WITHOUT altering the main 500x500 ground collider.
        /// </summary>
        private static void AddTerrainRelief(Transform worldRoot, Dictionary<string, Material> materials)
        {
            GameObject reliefRoot = new GameObject("LivingWorldV2_TerrainRelief");
            reliefRoot.transform.SetParent(worldRoot, false);

            Material grassMat = materials["TownGrass"];
            Material foliageMat = materials["MeshFoliageGreen"];
            Material dirtMat = materials["TownRoad"];

            // 1. 26 Rolling Ground Mounds (spec: 24-30 mounds, height 1.2-3.2 m, lower near roads, zero overlap with set pieces)
            GameObject moundsRoot = new GameObject("TerrainMounds");
            moundsRoot.transform.SetParent(reliefRoot.transform, false);

            // (x, z, radius, height, hasCollider)
            (float x, float z, float r, float h, bool col)[] moundSpecs =
            {
                // West corridor (x -40..-64, skips SP1 Junkyard z -69..-35, Plaza z 10..38 & SteepHill Plateau z 111..146)
                (-64f, -18f, 6.5f, 1.8f, true),  (-42f, -12f, 5.5f, 1.5f, false),
                (-54f,  48f, 5.5f, 1.6f, false), (-58f,  74f, 7.0f, 2.2f, true),
                (-56f,  98f, 5.5f, 1.7f, false), (-52f, 168f, 6.5f, 2.0f, true),
                (-56f, 196f, 7.5f, 2.4f, true),  (-48f, 224f, 6.5f, 1.9f, false),
                (-52f, 256f, 8.0f, 2.6f, true),  (-44f, 286f, 8.5f, 2.8f, false),
                // Outer west relief
                (-92f, -18f, 9.5f, 2.9f, false), (-106f,  52f, 9.0f, 2.8f, false),
                (-98f, 176f, 9.5f, 3.1f, false), (-86f, 236f, 8.5f, 2.6f, false),
                (-96f, 282f, 10.0f, 3.2f, false),
                // East inner strip between Jump Lane (x=35) and Narrow Bridge (x=50.5) -> radius <= 4.5 m
                (43f,  48f, 4.2f, 1.3f, false),  (43f,  84f, 4.2f, 1.4f, false),
                (43f, 124f, 4.4f, 1.5f, false),
                (44f, 246f, 6.5f, 2.1f, true),   (46f, 282f, 8.0f, 2.5f, false),
                // Outer east relief
                (76f, -34f, 8.5f, 2.5f, true),   (78f,  -8f, 7.5f, 2.2f, false),
                (82f,  46f, 6.5f, 1.8f, false),  (84f, 138f, 8.5f, 2.7f, true),
                (84f, 238f, 8.5f, 2.8f, true),   (88f, 278f, 9.5f, 3.1f, false)
            };

            for (int i = 0; i < moundSpecs.Length; i++)
            {
                var m = moundSpecs[i];
                Vector3 pos = new Vector3(m.x, 0f, m.z);
                if (IsInRestrictedZone(pos, m.r + 0.8f))
                {
                    Debug.LogWarning($"[ITGI DensityV2] Skipped TerrainMound_{i + 1} at {pos} (restricted zone overlap).");
                    continue;
                }

                GameObject mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mound.name = $"TerrainMound_{i + 1}";
                mound.transform.SetParent(moundsRoot.transform, false);
                // Sphere radius = 0.5 -> scale Y = h*2, center at y = -h*0.18 so smooth hump rises ~0.82*h..h above y=0
                mound.transform.position = new Vector3(m.x, -m.h * 0.15f, m.z);
                mound.transform.localScale = new Vector3(m.r * 2f, m.h * 2f, m.r * 2f);
                mound.layer = GameLayers.WorkshopFloor;

                Collider sc = mound.GetComponent<Collider>();
                if (!m.col && sc != null)
                {
                    Object.DestroyImmediate(sc);
                }

                MeshRenderer mr = mound.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = (i % 3 == 0) ? foliageMat : grassMat;
                MarkStaticBatchingRecursive(mound);
            }

            // 2. Roadside Shallow Ditches at x = ±15.5, z = 40..226 (stops cleanly before FarEnd_Turnaround at z=227)
            GameObject ditchesRoot = new GameObject("RoadsideDitches");
            ditchesRoot.transform.SetParent(reliefRoot.transform, false);
            // East ditch runs continuous z 40..226; West ditch splits cleanly around SteepHill_Plateau (z 111..146.5).
            CreateRoadsideDitchSegment("RoadsideDitch_East", ditchesRoot.transform, 15.5f, 40f, 226f, grassMat, dirtMat);
            CreateRoadsideDitchSegment("RoadsideDitch_WestSouth", ditchesRoot.transform, -15.5f, 40f, 108f, grassMat, dirtMat);
            CreateRoadsideDitchSegment("RoadsideDitch_WestNorth", ditchesRoot.transform, -15.5f, 149f, 226f, grassMat, dirtMat);

            // 3. 10 Mid-Range Hills at radius 135-162 m around proving-ground center (0, 0, 110), height 12-20 m
            GameObject midHillsRoot = new GameObject("MidRangeHills");
            midHillsRoot.transform.SetParent(reliefRoot.transform, false);
            Vector3 ringCenter = new Vector3(0f, 0f, 110f);
            float[] midAnglesDeg = { -160f, -125f, -88f, -48f, -15f, 22f, 58f, 95f, 132f, 168f };
            float[] midRadii = { 148f, 142f, 155f, 140f, 152f, 146f, 160f, 144f, 150f, 158f };
            float[] midHeights = { 14f, 17f, 15f, 19f, 13f, 16f, 20f, 15f, 18f, 14f };

            for (int i = 0; i < midAnglesDeg.Length; i++)
            {
                float rad = midAnglesDeg[i] * Mathf.Deg2Rad;
                Vector3 pos = ringCenter + new Vector3(Mathf.Cos(rad) * midRadii[i], 0f, Mathf.Sin(rad) * midRadii[i]);
                if (IsInRestrictedZone(pos, 18f)) continue;

                GameObject mh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mh.name = $"MidHill_{i + 1}";
                Object.DestroyImmediate(mh.GetComponent<Collider>());
                mh.transform.SetParent(midHillsRoot.transform, false);
                float width = 52f + (i % 3) * 10f;
                float h = midHeights[i];
                mh.transform.position = new Vector3(pos.x, -h * 0.25f, pos.z);
                mh.transform.localScale = new Vector3(width, h * 2f, width);
                MeshRenderer mr = mh.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = (i % 2 == 0) ? foliageMat : grassMat;
                MarkStaticBatchingRecursive(mh);
            }
        }

        private static void CreateRoadsideDitchSegment(
            string name,
            Transform parent,
            float centerX,
            float zStart,
            float zEnd,
            Material grassMat,
            Material bedMat)
        {
            float len = zEnd - zStart;
            if (len < 4f) return;
            float zMid = (zStart + zEnd) * 0.5f;

            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.position = new Vector3(centerX, 0f, zMid);

            // Darkened earthen channel strip along the ditch bottom (3 m wide footprint, visual only)
            GameObject bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bed.name = $"{name}_ChannelBed";
            Object.DestroyImmediate(bed.GetComponent<Collider>());
            bed.transform.SetParent(seg.transform, false);
            bed.transform.localPosition = new Vector3(0f, 0.014f, 0f);
            bed.transform.localScale = new Vector3(2.2f, 0.015f, len);
            MeshRenderer bedMr = bed.GetComponent<MeshRenderer>();
            if (bedMr != null)
            {
                bedMr.sharedMaterial = bedMat;
                bedMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Two gentle 0.55 m sloped embankment shoulders with colliders so cars genuinely dip into/climb out of the 3 m channel
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bank.name = side < 0 ? $"{name}_BankW" : $"{name}_BankE";
                bank.transform.SetParent(seg.transform, false);
                bank.layer = GameLayers.WorkshopFloor;
                bank.transform.localPosition = new Vector3(side * 1.45f, 0.14f, 0f);
                bank.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 14f);
                bank.transform.localScale = new Vector3(1.15f, 0.55f, len);
                MeshRenderer bankMr = bank.GetComponent<MeshRenderer>();
                if (bankMr != null) bankMr.sharedMaterial = grassMat;
            }

            MarkStaticBatchingRecursive(seg);
        }

        /// <summary>
        /// Level Density Pass v2 — Living Countryside:
        /// Places 6 themed set pieces (>= 220 props total, using Art's 15 SM_Prop_* / SM_Env_* Blender FBX models),
        /// ground decals & road markings, vertical landmarks (5 power pylons + sagging wires, 3 billboards, 2 smokestacks),
        /// drifting cloud billboards, 2 circling bird flocks, and layered 3D ambient audio.
        /// </summary>
        private static void DressLivingWorldV2(Transform worldRoot, Dictionary<string, Material> materials)
        {
            GameObject livingRoot = new GameObject("LivingWorldV2");
            livingRoot.transform.SetParent(worldRoot, false);

            GameObject propsRoot = new GameObject("LivingWorldV2_Props");
            propsRoot.transform.SetParent(livingRoot.transform, false);

            System.Random rng = new System.Random(202605);
            int placedProps = 0;

            Material rustMat = materials.ContainsKey("MeshRustMetal") ? materials["MeshRustMetal"] : materials["MeshSteelDark"];
            Material concreteMat = materials.ContainsKey("MeshConcreteGray") ? materials["MeshConcreteGray"] : materials["MeshStoneGray"];
            Material signMat = materials.ContainsKey("MeshSignPaint") ? materials["MeshSignPaint"] : materials["OffWhite"];
            Material grassCardMat = materials.ContainsKey("GrassCard") ? materials["GrassCard"] : materials["MeshFoliageGreen"];
            Material cloudCardMat = materials.ContainsKey("CloudCard") ? materials["CloudCard"] : materials["OffWhite"];

            // =========================================================================
            // SP1: JUNKYARD around (-56, 0, -52), footprint 40x34 (x -76..-36, z -69..-35)
            // =========================================================================
            GameObject sp1 = new GameObject("SetPiece_SP1_Junkyard");
            sp1.transform.SetParent(propsRoot.transform, false);

            // 8 Scrap Piles (3 large colliders)
            Vector3[] sp1Scrap =
            {
                new Vector3(-68f, 0f, -62f), new Vector3(-56f, 0f, -64f), new Vector3(-44f, 0f, -60f), new Vector3(-66f, 0f, -48f),
                new Vector3(-52f, 0f, -50f), new Vector3(-42f, 0f, -46f), new Vector3(-60f, 0f, -40f), new Vector3(-48f, 0f, -38f)
            };
            for (int i = 0; i < sp1Scrap.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP1_ScrapPile_{i + 1}", sp1.transform, "SM_Prop_ScrapPile.fbx",
                    sp1Scrap[i], (i * 47f) % 360f, 1.25f + (i % 3) * 0.22f, materials, rustMat, addCollider: i < 3) != null)
                    placedProps++;
            }

            // 20 Barrels in clusters (3 cluster anchor colliders)
            for (int i = 0; i < 20; i++)
            {
                int cluster = i / 5;
                float cx = -70f + cluster * 9.5f;
                float cz = -56f + (cluster % 2) * 12f;
                float angle = (i % 5) * 72f * Mathf.Deg2Rad;
                float rad = (i % 5 == 0) ? 0f : 0.85f + (i % 2) * 0.35f;
                Vector3 bPos = new Vector3(cx + Mathf.Cos(angle) * rad, 0f, cz + Mathf.Sin(angle) * rad);
                if (PlaceDensityFbxProp($"SP1_Barrel_{i + 1}", sp1.transform, "SM_Prop_Barrel.fbx",
                    bPos, (i * 33f) % 360f, 0.92f + (i % 3) * 0.06f, materials, rustMat, addCollider: (i % 7 == 0)) != null)
                    placedProps++;
            }

            // 4 Tyre Piles (2 colliders)
            Vector3[] sp1Tyres =
            {
                new Vector3(-72f, 0f, -42f), new Vector3(-58f, 0f, -56f), new Vector3(-46f, 0f, -54f), new Vector3(-39f, 0f, -41f)
            };
            for (int i = 0; i < sp1Tyres.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP1_TyrePile_{i + 1}", sp1.transform, "SM_Prop_TyrePile.fbx",
                    sp1Tyres[i], i * 55f, 1.55f + (i % 2) * 0.25f, materials, materials["MeshRubberDark"], addCollider: i < 2) != null)
                    placedProps++;
            }

            // 4 Crate Stacks (2 colliders)
            Vector3[] sp1Crates =
            {
                new Vector3(-64f, 0f, -54f), new Vector3(-50f, 0f, -62f), new Vector3(-40f, 0f, -52f), new Vector3(-62f, 0f, -38f)
            };
            for (int i = 0; i < sp1Crates.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP1_CrateStack_{i + 1}", sp1.transform, "SM_Prop_CrateStack.fbx",
                    sp1Crates[i], i * 40f + 15f, 1.65f, materials, materials["MeshWoodPlank"], addCollider: i < 2) != null)
                    placedProps++;
            }

            // 3 Wrecked Car Hulls (all 3 with colliders)
            Vector3[] sp1Hulls =
            {
                new Vector3(-66f, 0f, -58f), new Vector3(-54f, 0f, -44f), new Vector3(-42f, 0f, -64f)
            };
            float[] sp1HullYaws = { 28f, -112f, 65f };
            for (int i = 0; i < sp1Hulls.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP1_WreckedHull_{i + 1}", sp1.transform, "SM_Prop_WreckedHull.fbx",
                    sp1Hulls[i], sp1HullYaws[i], 1.75f, materials, rustMat, addCollider: true) != null)
                    placedProps++;
            }

            // 1 Junkyard Signpost + 8 Perimeter Fences
            if (PlaceDensityFbxProp("SP1_JunkyardSign", sp1.transform, "SM_Prop_Signpost.fbx",
                new Vector3(-37f, 0f, -36f), 42f, 2.6f, materials, signMat, addCollider: false) != null) placedProps++;

            Vector3[] sp1Fences =
            {
                new Vector3(-75f, 0f, -62f), new Vector3(-75f, 0f, -48f),
                new Vector3(-64f, 0f, -69f), new Vector3(-48f, 0f, -69f),
                new Vector3(-36f, 0f, -62f), new Vector3(-36f, 0f, -48f),
                new Vector3(-66f, 0f, -35f), new Vector3(-46f, 0f, -35f)
            };
            float[] sp1FenceYaws = { 90f, 90f, 0f, 0f, -90f, -90f, 180f, 180f };
            for (int i = 0; i < sp1Fences.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP1_Fence_{i + 1}", sp1.transform, "SM_Env_FenceAndLamp.fbx",
                    sp1Fences[i], sp1FenceYaws[i], 3.8f, materials, materials["MeshTownTimber"], addCollider: false) != null)
                    placedProps++;
            }

            // =========================================================================
            // SP2: EUROPEAN BARN FARM around (88, 0, 78), footprint 44x40 (x 66..110, z 58..98)
            // =========================================================================
            GameObject sp2 = new GameObject("SetPiece_SP2_BarnFarm");
            sp2.transform.SetParent(propsRoot.transform, false);

            // 2 Grain Silos (both with colliders)
            if (PlaceDensityFbxProp("SP2_Silo_1", sp2.transform, "SM_Prop_Silo.fbx",
                new Vector3(96f, 0f, 88f), -20f, 8.2f, materials, concreteMat, addCollider: true) != null) placedProps++;
            if (PlaceDensityFbxProp("SP2_Silo_2", sp2.transform, "SM_Prop_Silo.fbx",
                new Vector3(102f, 0f, 84f), 15f, 7.6f, materials, concreteMat, addCollider: true) != null) placedProps++;

            // 12 Hay Bales (4 colliders)
            Vector3[] sp2Hay =
            {
                new Vector3(72f, 0f, 68f), new Vector3(76f, 0f, 66f), new Vector3(74f, 0f, 73f), new Vector3(80f, 0f, 70f),
                new Vector3(84f, 0f, 64f), new Vector3(90f, 0f, 66f), new Vector3(95f, 0f, 69f), new Vector3(100f, 0f, 72f),
                new Vector3(78f, 0f, 86f), new Vector3(83f, 0f, 89f), new Vector3(88f, 0f, 92f), new Vector3(72f, 0f, 90f)
            };
            for (int i = 0; i < sp2Hay.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP2_HayBale_{i + 1}", sp2.transform, "SM_Prop_HayBale.fbx",
                    sp2Hay[i], (i * 39f) % 360f, 1.85f, materials, materials["MeshIndustrialYellow"], addCollider: i < 4) != null)
                    placedProps++;
            }

            // 2 Water Troughs (primitive timber + steel water bed, collider)
            if (CreateWaterTroughProp("SP2_WaterTrough_1", sp2.transform, new Vector3(82f, 0f, 78f), 12f, materials, addCollider: true) != null) placedProps++;
            if (CreateWaterTroughProp("SP2_WaterTrough_2", sp2.transform, new Vector3(92f, 0f, 76f), -75f, materials, addCollider: true) != null) placedProps++;

            // 10 Paddock Wooden Fence Segments (no collider)
            for (int i = 0; i < 5; i++)
            {
                float fx = 70f + i * 7.5f;
                if (CreateSimpleWoodenFence($"SP2_PaddockFenceS_{i + 1}", sp2.transform, new Vector3(fx, 0f, 60f), 0f, materials) != null) placedProps++;
                if (CreateSimpleWoodenFence($"SP2_PaddockFenceN_{i + 1}", sp2.transform, new Vector3(fx, 0f, 96f), 0f, materials) != null) placedProps++;
            }

            // 4 Farm Pines + 6 Farm Bushes + 2 Crate Stacks (colliders)
            Vector3[] sp2Trees =
            {
                new Vector3(68f, 0f, 76f), new Vector3(107f, 0f, 64f), new Vector3(108f, 0f, 94f), new Vector3(69f, 0f, 95f)
            };
            for (int i = 0; i < sp2Trees.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP2_FarmPine_{i + 1}", sp2.transform, "SM_Env_PineTree.fbx",
                    sp2Trees[i], i * 67f, 8.2f + (i % 2) * 1.6f, materials, materials["MeshFoliageGreen"], addCollider: false) != null)
                    placedProps++;
            }
            Vector3[] sp2Bushes =
            {
                new Vector3(70f, 0f, 63f), new Vector3(86f, 0f, 62f), new Vector3(104f, 0f, 68f),
                new Vector3(105f, 0f, 78f), new Vector3(94f, 0f, 94f), new Vector3(74f, 0f, 94f)
            };
            for (int i = 0; i < sp2Bushes.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP2_Bush_{i + 1}", sp2.transform, "SM_Prop_BushCluster.fbx",
                    sp2Bushes[i], i * 51f, 1.3f + (i % 2) * 0.35f, materials, materials["MeshFoliageGreen"], addCollider: false) != null)
                    placedProps++;
            }
            if (PlaceDensityFbxProp("SP2_CrateStack_1", sp2.transform, "SM_Prop_CrateStack.fbx",
                new Vector3(90f, 0f, 84f), 22f, 1.65f, materials, materials["MeshWoodPlank"], addCollider: true) != null) placedProps++;
            if (PlaceDensityFbxProp("SP2_CrateStack_2", sp2.transform, "SM_Prop_CrateStack.fbx",
                new Vector3(86f, 0f, 72f), -44f, 1.55f, materials, materials["MeshWoodPlank"], addCollider: true) != null) placedProps++;

            // =========================================================================
            // SP3: VILLAGE MARKET STREET around (-78, 0, 128), footprint 38x46 (x -97..-59, z 105..151)
            // (Avoids StorybookHouse_3 at (-72, 132) cleanly)
            // =========================================================================
            GameObject sp3 = new GameObject("SetPiece_SP3_VillageMarket");
            sp3.transform.SetParent(propsRoot.transform, false);

            // 4 Market Stalls (all 4 with colliders)
            (Vector3 pos, float yaw)[] sp3Stalls =
            {
                (new Vector3(-86f, 0f, 114f),  90f),
                (new Vector3(-86f, 0f, 126f),  90f),
                (new Vector3(-86f, 0f, 138f),  90f),
                (new Vector3(-66f, 0f, 114f), -90f)
            };
            for (int i = 0; i < sp3Stalls.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP3_MarketStall_{i + 1}", sp3.transform, "SM_Prop_MarketStall.fbx",
                    sp3Stalls[i].pos, sp3Stalls[i].yaw, 2.75f, materials, materials["MeshPaintTeal"], addCollider: true) != null)
                    placedProps++;
            }

            // 6 Wooden Benches (no collider)
            Vector3[] sp3Benches =
            {
                new Vector3(-80f, 0f, 108f), new Vector3(-72f, 0f, 108f), new Vector3(-80f, 0f, 120f),
                new Vector3(-80f, 0f, 144f), new Vector3(-72f, 0f, 146f), new Vector3(-64f, 0f, 122f)
            };
            for (int i = 0; i < sp3Benches.Length; i++)
            {
                if (CreateMarketBenchProp($"SP3_Bench_{i + 1}", sp3.transform, sp3Benches[i], (i % 2 == 0) ? 90f : 0f, materials) != null)
                    placedProps++;
            }

            // 10 Flower Planters (no collider)
            for (int i = 0; i < 10; i++)
            {
                float px = (i < 5) ? -91f : -62f;
                float pz = 108f + (i % 5) * 9.5f;
                if (CreateFlowerPlanterProp($"SP3_Planter_{i + 1}", sp3.transform, new Vector3(px, 0f, pz), i * 36f, materials) != null)
                    placedProps++;
            }

            // 2 Overhead Festive Bunting Strings
            if (CreateBuntingStringProp("SP3_Bunting_1", sp3.transform, new Vector3(-88f, 0f, 118f), new Vector3(-64f, 0f, 118f), materials) != null) placedProps++;
            if (CreateBuntingStringProp("SP3_Bunting_2", sp3.transform, new Vector3(-88f, 0f, 142f), new Vector3(-64f, 0f, 142f), materials) != null) placedProps++;

            // 4 Signposts
            Vector3[] sp3Signs =
            {
                new Vector3(-61f, 0f, 107f), new Vector3(-92f, 0f, 107f), new Vector3(-61f, 0f, 148f), new Vector3(-92f, 0f, 148f)
            };
            for (int i = 0; i < sp3Signs.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP3_Signpost_{i + 1}", sp3.transform, "SM_Prop_Signpost.fbx",
                    sp3Signs[i], i * 85f, 2.55f, materials, signMat, addCollider: false) != null)
                    placedProps++;
            }

            // 6 Market Street Lamps + 2 Crate Stacks (colliders) + 4 Barrels
            Vector3[] sp3Lamps =
            {
                new Vector3(-76f, 0f, 106f), new Vector3(-76f, 0f, 122f), new Vector3(-76f, 0f, 148f),
                new Vector3(-94f, 0f, 116f), new Vector3(-94f, 0f, 132f), new Vector3(-60f, 0f, 134f)
            };
            for (int i = 0; i < sp3Lamps.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP3_StreetLamp_{i + 1}", sp3.transform, "SM_Env_FenceAndLamp.fbx",
                    sp3Lamps[i], (i % 2 == 0) ? 90f : -90f, 3.8f, materials, materials["MeshTownTimber"], addCollider: false) != null)
                    placedProps++;
            }
            if (PlaceDensityFbxProp("SP3_CrateStack_1", sp3.transform, "SM_Prop_CrateStack.fbx",
                new Vector3(-90f, 0f, 122f), 14f, 1.6f, materials, materials["MeshWoodPlank"], addCollider: true) != null) placedProps++;
            if (PlaceDensityFbxProp("SP3_CrateStack_2", sp3.transform, "SM_Prop_CrateStack.fbx",
                new Vector3(-64f, 0f, 110f), -25f, 1.6f, materials, materials["MeshWoodPlank"], addCollider: true) != null) placedProps++;
            for (int i = 0; i < 4; i++)
            {
                if (PlaceDensityFbxProp($"SP3_Barrel_{i + 1}", sp3.transform, "SM_Prop_Barrel.fbx",
                    new Vector3(-89f + (i % 2) * 26f, 0f, 111f + (i / 2) * 26f), i * 60f, 0.92f, materials, rustMat, addCollider: false) != null)
                    placedProps++;
            }

            // =========================================================================
            // SP4: CONSTRUCTION SITE around (102, 0, 196), footprint 40x38 (x 82..122, z 177..215)
            // (Avoids BarnWindmill_2 at (104, 208) and StorybookHouse_6 at (78, 178))
            // =========================================================================
            GameObject sp4 = new GameObject("SetPiece_SP4_ConstructionSite");
            sp4.transform.SetParent(propsRoot.transform, false);

            // 1 Tall L-Shaped Construction Crane (14 m tall + dangling hook, collider)
            if (CreateConstructionCraneProp("SP4_TowerCrane", sp4.transform, new Vector3(94f, 0f, 194f), -125f, materials, addCollider: true) != null)
                placedProps++;

            // 2 Scaffolding Towers (colliders)
            if (CreateScaffoldingProp("SP4_Scaffolding_1", sp4.transform, new Vector3(114f, 0f, 186f), 0f, materials, addCollider: true) != null) placedProps++;
            if (CreateScaffoldingProp("SP4_Scaffolding_2", sp4.transform, new Vector3(88f, 0f, 206f), 90f, materials, addCollider: true) != null) placedProps++;

            // 3 Shipping Containers (colliders)
            if (CreateShippingContainerProp("SP4_Container_1", sp4.transform, new Vector3(112f, 0f, 196f), 8f, materials["MeshPaintRed"], materials, addCollider: true) != null) placedProps++;
            if (CreateShippingContainerProp("SP4_Container_2", sp4.transform, new Vector3(112f, 0f, 180f), -12f, materials["MeshPaintTeal"], materials, addCollider: true) != null) placedProps++;
            if (CreateShippingContainerProp("SP4_Container_3", sp4.transform, new Vector3(86f, 0f, 184f), 85f, materials["MeshIndustrialYellow"], materials, addCollider: true) != null) placedProps++;

            // 20 Traffic Cones around construction perimeter (no collider)
            for (int i = 0; i < 20; i++)
            {
                float t = i / 20f;
                float angle = t * Mathf.PI * 2f;
                Vector3 cPos = new Vector3(98f + Mathf.Cos(angle) * 16.5f, 0f, 192f + Mathf.Sin(angle) * 14.5f);
                if (Vector2.Distance(new Vector2(cPos.x, cPos.z), new Vector2(104f, 208f)) < 6.5f) cPos.z -= 7f;
                if (PlaceDensityFbxProp($"SP4_TrafficCone_{i + 1}", sp4.transform, "SM_Prop_TrafficCone.fbx",
                    cPos, i * 18f, 0.72f, materials, materials["WarningOrange"], addCollider: false) != null)
                    placedProps++;
            }

            // 3 Sand Piles (no collider) + 2 Warning Signposts
            Vector3[] sp4Sand =
            {
                new Vector3(96f, 0f, 182f), new Vector3(104f, 0f, 188f), new Vector3(92f, 0f, 200f)
            };
            for (int i = 0; i < sp4Sand.Length; i++)
            {
                if (CreateSandPileProp($"SP4_SandPile_{i + 1}", sp4.transform, sp4Sand[i], 3.2f + i * 0.45f, 1.35f + i * 0.2f, materials) != null)
                    placedProps++;
            }
            if (PlaceDensityFbxProp("SP4_WarningSign_1", sp4.transform, "SM_Prop_Signpost.fbx",
                new Vector3(83f, 0f, 190f), -90f, 2.6f, materials, signMat, addCollider: false) != null) placedProps++;
            if (PlaceDensityFbxProp("SP4_WarningSign_2", sp4.transform, "SM_Prop_Signpost.fbx",
                new Vector3(83f, 0f, 200f), -90f, 2.6f, materials, signMat, addCollider: false) != null) placedProps++;

            // =========================================================================
            // SP5: DOCK A OUTER RING around (0, 0, 246), r = 28..35 m outside Turnaround & Zone_DockA
            // =========================================================================
            GameObject sp5 = new GameObject("SetPiece_SP5_DockA");
            sp5.transform.SetParent(propsRoot.transform, false);

            // 4 Shipping Containers framing Dock A (all 4 with colliders, outside turnaround x [-26..26], z [227..265])
            if (CreateShippingContainerProp("SP5_Container_W1", sp5.transform, new Vector3(-30f, 0f, 236f), 90f, materials["MeshPaintTeal"], materials, addCollider: true) != null) placedProps++;
            if (CreateShippingContainerProp("SP5_Container_W2", sp5.transform, new Vector3(-30f, 0f, 256f), 90f, materials["MeshPaintRed"], materials, addCollider: true) != null) placedProps++;
            if (CreateShippingContainerProp("SP5_Container_E1", sp5.transform, new Vector3(30f, 0f, 236f), 90f, materials["MeshIndustrialYellow"], materials, addCollider: true) != null) placedProps++;
            if (CreateShippingContainerProp("SP5_Container_N1", sp5.transform, new Vector3(0f, 0f, 272f), 0f, materials["MeshPaintRed"], materials, addCollider: true) != null) placedProps++;

            // 4 Floodlight Towers at Dock A corners (2 colliders)
            Vector3[] sp5Lights =
            {
                new Vector3(-28f, 0f, 228f), new Vector3(28f, 0f, 228f),
                new Vector3(-28f, 0f, 268f), new Vector3(28f, 0f, 268f)
            };
            float[] sp5LightYaws = { 45f, -45f, 135f, -135f };
            for (int i = 0; i < sp5Lights.Length; i++)
            {
                if (CreateFloodlightTowerProp($"SP5_Floodlight_{i + 1}", sp5.transform, sp5Lights[i], sp5LightYaws[i], materials, addCollider: i < 2) != null)
                    placedProps++;
            }

            // 10 Cargo Crate Stacks around Dock A perimeter (4 colliders)
            Vector3[] sp5Crates =
            {
                new Vector3(-28f, 0f, 245f), new Vector3(-31f, 0f, 249f), new Vector3(29f, 0f, 246f), new Vector3(30f, 0f, 255f),
                new Vector3(-18f, 0f, 269f), new Vector3(-11f, 0f, 270f), new Vector3(11f, 0f, 270f), new Vector3(18f, 0f, 269f),
                new Vector3(-20f, 0f, 224f), new Vector3(20f, 0f, 224f)
            };
            for (int i = 0; i < sp5Crates.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP5_CargoCrate_{i + 1}", sp5.transform, "SM_Prop_CrateStack.fbx",
                    sp5Crates[i], i * 35f, 1.75f, materials, materials["MeshWoodPlank"], addCollider: i < 4) != null)
                    placedProps++;
            }

            // 6 Dock Barrels + 4 Entrance Gate Fences/Posts
            Vector3[] sp5Barrels =
            {
                new Vector3(-27f, 0f, 232f), new Vector3(-28.2f, 0f, 233f), new Vector3(27f, 0f, 232f),
                new Vector3(28.2f, 0f, 233f), new Vector3(-7f, 0f, 270f), new Vector3(7f, 0f, 270f)
            };
            for (int i = 0; i < sp5Barrels.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP5_Barrel_{i + 1}", sp5.transform, "SM_Prop_Barrel.fbx",
                    sp5Barrels[i], i * 50f, 0.95f, materials, rustMat, addCollider: false) != null)
                    placedProps++;
            }
            Vector3[] sp5Gate =
            {
                new Vector3(-14f, 0f, 226f), new Vector3(14f, 0f, 226f),
                new Vector3(-22f, 0f, 226f), new Vector3(22f, 0f, 226f)
            };
            for (int i = 0; i < sp5Gate.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP5_GateFence_{i + 1}", sp5.transform, "SM_Env_FenceAndLamp.fbx",
                    sp5Gate[i], 0f, 3.8f, materials, materials["MeshTownTimber"], addCollider: false) != null)
                    placedProps++;
            }

            // =========================================================================
            // SP6: CONTINUOUS ROADSIDE PROPS (both sides x = ±11.2..±18.5, z = 39.5..248, gap <= 7 m!)
            // =========================================================================
            GameObject sp6 = new GameObject("SetPiece_SP6_RoadsideCorridor");
            sp6.transform.SetParent(propsRoot.transform, false);

            int roadIdx = 0;
            for (float z = 39.5f; z <= 248.5f; z += 6.5f)
            {
                roadIdx++;
                for (int side = -1; side <= 1; side += 2)
                {
                    // Along SteepHill_Plateau (z 110..147, west side x = -15), hug x = -12.0..-13.8 to stay clear.
                    bool nearWestPlateau = (side < 0 && z >= 109f && z <= 148f);
                    float xOffset = nearWestPlateau
                        ? 11.8f + ((roadIdx + (side > 0 ? 1 : 0)) % 3) * 0.7f
                        : 11.8f + ((roadIdx * 3 + (side > 0 ? 2 : 0)) % 5) * 1.35f;
                    Vector3 rPos = new Vector3(side * xOffset, 0f, z + (side > 0 ? 1.8f : 0f));

                    int kind = (roadIdx + (side > 0 ? 1 : 0)) % 6;
                    GameObject created = null;
                    if (kind == 0 || kind == 3)
                    {
                        created = PlaceDensityFbxProp($"SP6_Bush_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                            "SM_Prop_BushCluster.fbx", rPos, (roadIdx * 53f) % 360f, 1.15f + (roadIdx % 3) * 0.25f,
                            materials, materials["MeshFoliageGreen"], addCollider: false);
                    }
                    else if (kind == 1 || kind == 4)
                    {
                        created = PlaceDensityFbxProp($"SP6_GrassTuft_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                            "SM_Prop_GrassTuft.fbx", rPos, (roadIdx * 41f) % 360f, 0.72f + (roadIdx % 3) * 0.14f,
                            materials, grassCardMat, addCollider: false, castShadows: false);
                    }
                    else if (kind == 2)
                    {
                        // Accent prop every ~20 m: cone, barrel, tyre pile, or mailbox
                        int sub = (roadIdx / 3) % 4;
                        if (sub == 0)
                        {
                            created = PlaceDensityFbxProp($"SP6_Cone_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                                "SM_Prop_TrafficCone.fbx", new Vector3(side * 11.4f, 0f, z), roadIdx * 23f, 0.70f,
                                materials, materials["WarningOrange"], addCollider: false);
                        }
                        else if (sub == 1)
                        {
                            created = PlaceDensityFbxProp($"SP6_Barrel_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                                "SM_Prop_Barrel.fbx", new Vector3(side * (nearWestPlateau ? 12.6f : 13.8f), 0f, z), roadIdx * 37f, 0.92f,
                                materials, rustMat, addCollider: false);
                        }
                        else if (sub == 2)
                        {
                            created = CreateMailboxProp($"SP6_Mailbox_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                                new Vector3(side * 12.2f, 0f, z), side > 0 ? -90f : 90f, materials);
                        }
                        else
                        {
                            created = PlaceDensityFbxProp($"SP6_TyrePile_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                                "SM_Prop_TyrePile.fbx", new Vector3(side * (nearWestPlateau ? 12.8f : 17.5f), 0f, z), roadIdx * 29f, 1.35f,
                                materials, materials["MeshRubberDark"], addCollider: false);
                        }
                    }
                    else
                    {
                        // Extra grass + wildflower tuft cluster
                        created = PlaceDensityFbxProp($"SP6_GrassCluster_{roadIdx}_{(side > 0 ? "R" : "L")}", sp6.transform,
                            "SM_Prop_GrassTuft.fbx", rPos, (roadIdx * 79f) % 360f, 0.85f,
                            materials, grassCardMat, addCollider: false, castShadows: false);
                    }

                    if (created != null) placedProps++;
                }
            }

            // 4 Roadside Distance Signposts (50m, 100m, 150m, 200m) + Garage south-flank bushes (z = 8, |x| = 14..32)
            for (int m = 1; m <= 4; m++)
            {
                if (PlaceDensityFbxProp($"SP6_DistSign_{m * 50}m", sp6.transform, "SM_Prop_Signpost.fbx",
                    new Vector3(-12.4f, 0f, m * 50f + 2.5f), 90f, 2.55f, materials, signMat, addCollider: false) != null)
                    placedProps++;
            }
            float[] plazaEdgeX = { -42f, -30f, -18f, 18f, 30f, 42f };
            for (int i = 0; i < plazaEdgeX.Length; i++)
            {
                if (PlaceDensityFbxProp($"SP6_PlazaBush_{i + 1}", sp6.transform, "SM_Prop_BushCluster.fbx",
                    new Vector3(plazaEdgeX[i], 0f, 8.2f), i * 61f, 1.35f, materials, materials["MeshFoliageGreen"], addCollider: false) != null)
                    placedProps++;
                if (PlaceDensityFbxProp($"SP6_PlazaGrass_{i + 1}", sp6.transform, "SM_Prop_GrassTuft.fbx",
                    new Vector3(plazaEdgeX[i] + 1.8f, 0f, 8.4f), i * 43f, 0.80f, materials, grassCardMat, addCollider: false, castShadows: false) != null)
                    placedProps++;
            }

            // --- SP7: northern roadside extension so the new z 306..578 route stretch is never empty ---
            GameObject sp7 = new GameObject("SetPiece_SP7_NorthRoadside");
            sp7.transform.SetParent(propsRoot.transform, false);

            int northIdx = 0;
            for (float z = 306f; z <= 600f; z += 8f)
            {
                northIdx++;
                for (int side = -1; side <= 1; side += 2)
                {
                    float xOffset = 11.8f + ((northIdx * 3 + (side > 0 ? 2 : 0)) % 4) * 1.5f;
                    Vector3 nPos = new Vector3(side * xOffset, 0f, z + (side > 0 ? 2.4f : 0f));
                    int kind = (northIdx + (side > 0 ? 1 : 0)) % 5;
                    GameObject created = null;
                    switch (kind)
                    {
                        case 0:
                            created = PlaceDensityFbxProp($"SP7_Bush_{northIdx}_{(side > 0 ? "R" : "L")}", sp7.transform,
                                "SM_Prop_BushCluster.fbx", nPos, (northIdx * 47f) % 360f, 1.2f + (northIdx % 3) * 0.22f,
                                materials, materials["MeshFoliageGreen"], addCollider: false);
                            break;
                        case 1:
                            created = PlaceDensityFbxProp($"SP7_Grass_{northIdx}_{(side > 0 ? "R" : "L")}", sp7.transform,
                                "SM_Prop_GrassTuft.fbx", nPos, (northIdx * 37f) % 360f, 0.78f,
                                materials, grassCardMat, addCollider: false, castShadows: false);
                            break;
                        case 2:
                            created = PlaceDensityFbxProp($"SP7_Barrel_{northIdx}_{(side > 0 ? "R" : "L")}", sp7.transform,
                                "SM_Prop_Barrel.fbx", nPos, northIdx * 29f, 0.92f, materials, rustMat, addCollider: false);
                            break;
                        case 3:
                            created = PlaceDensityFbxProp($"SP7_Cone_{northIdx}_{(side > 0 ? "R" : "L")}", sp7.transform,
                                "SM_Prop_TrafficCone.fbx", nPos, northIdx * 21f, 0.72f, materials, materials["WarningOrange"], addCollider: false);
                            break;
                        default:
                            created = PlaceDensityFbxProp($"SP7_Signpost_{northIdx}_{(side > 0 ? "R" : "L")}", sp7.transform,
                                "SM_Prop_Signpost.fbx", nPos, side > 0 ? -90f : 90f, 2.55f, materials, signMat, addCollider: false);
                            break;
                    }

                    if (created != null) placedProps++;
                }
            }

            // =========================================================================
            // VERTICAL LANDMARKS (Spec §4): 5 Power Pylons + Wires, 3 Billboards, 2 Smokestacks
            // =========================================================================
            GameObject landmarksRoot = new GameObject("LivingWorldV2_Landmarks");
            landmarksRoot.transform.SetParent(propsRoot.transform, false);

            // 5 Power Pylons along x = -55 (clear of Plaza x=-51, Crane Pad, Steep Hill Plateau x=-49, and Houses x=-70)
            float[] pylonZ = { 20f, 70f, 120f, 170f, 220f };
            Vector3[] pylonPositions = new Vector3[pylonZ.Length];
            for (int i = 0; i < pylonZ.Length; i++)
            {
                pylonPositions[i] = new Vector3(-55f, 0f, pylonZ[i]);
                if (PlaceDensityFbxProp($"Landmark_PowerPylon_{i + 1}", landmarksRoot.transform, "SM_Prop_PowerPylon.fbx",
                    pylonPositions[i], 0f, 9.2f, materials, materials["MeshSteelGray"], addCollider: true) != null)
                    placedProps++;
            }

            // Overhead sagging power wires connecting each consecutive pylon pair (2 cables per span)
            GameObject wiresRoot = new GameObject("PowerLines");
            wiresRoot.transform.SetParent(landmarksRoot.transform, false);
            for (int i = 0; i < pylonPositions.Length - 1; i++)
            {
                for (int wSide = -1; wSide <= 1; wSide += 2)
                {
                    Vector3 a = pylonPositions[i] + new Vector3(wSide * 2.15f, 8.65f, 0f);
                    Vector3 b = pylonPositions[i + 1] + new Vector3(wSide * 2.15f, 8.65f, 0f);
                    CreatePowerLineSpan($"PowerWire_{i + 1}_{(wSide < 0 ? "W" : "E")}", wiresRoot.transform, a, b, 1.55f, materials["WireLine"]);
                }
            }

            // 3 Roadside Hoarding Billboards (6x3 m on 2 posts) at z = 45, 145, 235
            (Vector3 pos, float yaw)[] billboardSpecs =
            {
                (new Vector3(-19.5f, 0f, 45f),  68f),
                (new Vector3( 17.8f, 0f, 145f), -76f),
                (new Vector3( 41.0f, 0f, 235f), -58f)
            };
            for (int i = 0; i < billboardSpecs.Length; i++)
            {
                if (PlaceDensityFbxProp($"Landmark_Billboard_{i + 1}", landmarksRoot.transform, "SM_Prop_Billboard.fbx",
                    billboardSpecs[i].pos, billboardSpecs[i].yaw, 5.1f, materials, signMat, addCollider: true) != null)
                    placedProps++;
            }

            // 2 Smokestacks with lightweight rising smoke particles
            if (CreateSmokestackProp("Landmark_Smokestack_1", landmarksRoot.transform, new Vector3(-38f, 0f, -40f), 11.0f, materials, addCollider: true) != null) placedProps++;
            if (CreateSmokestackProp("Landmark_Smokestack_2", landmarksRoot.transform, new Vector3(16.5f, 0f, -14f), 9.5f, materials, addCollider: true) != null) placedProps++;

            // =========================================================================
            // GROUND DECALS & ROAD MARKINGS (Spec §3)
            // =========================================================================
            BuildGroundDecalsAndRoadMarkings(livingRoot.transform, materials, rng);

            // =========================================================================
            // SKY: 14 CLOUDS + 2 CIRCLING BIRD FLOCKS (Spec §5)
            // =========================================================================
            BuildSkyCloudsAndBirds(livingRoot.transform, materials, cloudCardMat);

            // =========================================================================
            // 3D AMBIENT WORLD AUDIO: 4 Loops + 4 Randomized 3D One-Shots (Spec §6)
            // =========================================================================
            BuildAmbientWorldAudio(livingRoot.transform);

            Debug.Log($"[ITGI DensityV2] Placed {placedProps} new LivingWorldV2 props across 6 set pieces + landmarks.");
        }

        private static GameObject PlaceDensityFbxProp(
            string name,
            Transform parent,
            string fbxFileName,
            Vector3 basePos,
            float yawDegrees,
            float targetHeight,
            Dictionary<string, Material> materials,
            Material fallbackMat,
            bool addCollider,
            bool castShadows = true)
        {
            float clearance = addCollider ? 1.8f : 0.25f;
            if (IsInRestrictedZone(basePos, clearance))
            {
                Debug.LogWarning($"[ITGI DensityV2] Blocked prop '{name}' at {basePos} (inside restricted zone, margin={clearance}).");
                return null;
            }

            GameObject obj = CreateEnvFbxProp(
                name, parent, fbxFileName, basePos, yawDegrees, targetHeight,
                materials, fallbackMat, addSolidCollider: addCollider);

            if (!castShadows)
            {
                MeshRenderer[] renderers = obj.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            MarkStaticBatchingRecursive(obj);
            return obj;
        }

        private static GameObject CreateShippingContainerProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Material paintMat, Dictionary<string, Material> materials, bool addCollider)
        {
            if (IsInRestrictedZone(basePos, addCollider ? 2.5f : 0.5f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            CreatePrimitivePart("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.35f, 0f), new Vector3(6.0f, 2.7f, 2.45f), paintMat, keepCollider: addCollider);
            CreatePrimitivePart("TopRim", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.72f, 0f), new Vector3(6.12f, 0.14f, 2.55f), materials["MeshSteelDark"], keepCollider: false);
            for (int r = -2; r <= 2; r++)
            {
                CreatePrimitivePart($"Rib_{r + 2}", PrimitiveType.Cube, root.transform, new Vector3(r * 1.15f, 1.35f, 0f), new Vector3(0.16f, 2.6f, 2.54f), materials["MeshSteelDark"], keepCollider: false);
            }
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateConstructionCraneProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials, bool addCollider)
        {
            if (IsInRestrictedZone(basePos, 2.5f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            Material yellow = materials["MeshIndustrialYellow"];
            Material dark = materials["MeshSteelDark"];
            Material concrete = materials.ContainsKey("MeshConcreteGray") ? materials["MeshConcreteGray"] : materials["MeshStoneGray"];

            CreatePrimitivePart("ConcreteBase", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1.0f, 3.2f), concrete, keepCollider: addCollider);
            CreatePrimitivePart("Mast", PrimitiveType.Cube, root.transform, new Vector3(0f, 7.5f, 0f), new Vector3(1.1f, 14.0f, 1.1f), yellow, keepCollider: false);
            CreatePrimitivePart("Cab", PrimitiveType.Cube, root.transform, new Vector3(0.95f, 13.0f, 0f), new Vector3(1.4f, 1.6f, 1.3f), materials["MeshPaintRed"], keepCollider: false);
            CreatePrimitivePart("Jib", PrimitiveType.Cube, root.transform, new Vector3(0f, 14.2f, 4.5f), new Vector3(0.9f, 0.9f, 16.0f), yellow, keepCollider: false);
            CreatePrimitivePart("Counterweight", PrimitiveType.Cube, root.transform, new Vector3(0f, 13.8f, -3.2f), new Vector3(1.6f, 1.4f, 2.2f), concrete, keepCollider: false);
            CreatePrimitivePart("HookCable", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 9.8f, 10.5f), new Vector3(0.08f, 4.2f, 0.08f), dark, keepCollider: false);
            CreatePrimitivePart("HookBlock", PrimitiveType.Cube, root.transform, new Vector3(0f, 5.4f, 10.5f), new Vector3(0.75f, 0.65f, 0.55f), materials["WarningOrange"], keepCollider: false);

            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateScaffoldingProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials, bool addCollider)
        {
            if (IsInRestrictedZone(basePos, 2.0f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            Material steel = materials["MeshSteelGray"];
            Material plank = materials["MeshWoodPlank"];
            float[] px = { -1.8f, 1.8f };
            float[] pz = { -0.8f, 0.8f };
            for (int ix = 0; ix < 2; ix++)
            for (int iz = 0; iz < 2; iz++)
            {
                CreatePrimitivePart($"Post_{ix}_{iz}", PrimitiveType.Cylinder, root.transform, new Vector3(px[ix], 2.8f, pz[iz]), new Vector3(0.12f, 2.8f, 0.12f), steel, keepCollider: false);
            }
            CreatePrimitivePart("Deck_1", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.2f, 0f), new Vector3(4.0f, 0.14f, 1.8f), plank, keepCollider: false);
            CreatePrimitivePart("Deck_2", PrimitiveType.Cube, root.transform, new Vector3(0f, 4.4f, 0f), new Vector3(4.0f, 0.14f, 1.8f), plank, keepCollider: false);

            if (addCollider)
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 2.8f, 0f);
                col.size = new Vector3(4.0f, 5.6f, 1.8f);
            }
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateFloodlightTowerProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials, bool addCollider)
        {
            if (IsInRestrictedZone(basePos, addCollider ? 1.8f : 0.5f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            CreatePrimitivePart("Base", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.9f), materials["MeshSteelDark"], keepCollider: addCollider);
            CreatePrimitivePart("Pole", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 4.5f, 0f), new Vector3(0.22f, 4.2f, 0.22f), materials["MeshSteelGray"], keepCollider: false);
            CreatePrimitivePart("Head", PrimitiveType.Cube, root.transform, new Vector3(0f, 8.6f, 0.2f), new Vector3(1.5f, 0.55f, 0.45f), materials["MeshSteelDark"], keepCollider: false);
            CreatePrimitivePart("LampFace", PrimitiveType.Cube, root.transform, new Vector3(0f, 8.6f, 0.44f), new Vector3(1.3f, 0.38f, 0.08f), materials["MeshHeadlightGlass"], keepCollider: false);

            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateWaterTroughProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials, bool addCollider)
        {
            if (IsInRestrictedZone(basePos, addCollider ? 1.8f : 0.5f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            CreatePrimitivePart("Tub", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(2.4f, 0.7f, 0.95f), materials["MeshTownTimber"], keepCollider: addCollider);
            CreatePrimitivePart("Water", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.64f, 0f), new Vector3(2.1f, 0.14f, 0.72f), materials["MeshPaintTeal"], keepCollider: false);
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateSimpleWoodenFence(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials)
        {
            if (IsInRestrictedZone(basePos, 0.4f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            Material wood = materials["MeshTownTimber"];
            CreatePrimitivePart("PostL", PrimitiveType.Cube, root.transform, new Vector3(-2.6f, 0.65f, 0f), new Vector3(0.22f, 1.3f, 0.22f), wood, keepCollider: false);
            CreatePrimitivePart("PostR", PrimitiveType.Cube, root.transform, new Vector3( 2.6f, 0.65f, 0f), new Vector3(0.22f, 1.3f, 0.22f), wood, keepCollider: false);
            CreatePrimitivePart("RailTop", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(5.6f, 0.16f, 0.10f), wood, keepCollider: false);
            CreatePrimitivePart("RailLow", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(5.6f, 0.16f, 0.10f), wood, keepCollider: false);
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateMarketBenchProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials)
        {
            if (IsInRestrictedZone(basePos, 0.4f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            CreatePrimitivePart("Seat", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.85f, 0.12f, 0.52f), materials["MeshWoodPlank"], keepCollider: false);
            CreatePrimitivePart("Back", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.84f, -0.22f), new Vector3(1.85f, 0.34f, 0.08f), materials["MeshWoodPlank"], keepCollider: false);
            CreatePrimitivePart("LegL", PrimitiveType.Cube, root.transform, new Vector3(-0.72f, 0.23f, 0f), new Vector3(0.14f, 0.46f, 0.48f), materials["MeshSteelDark"], keepCollider: false);
            CreatePrimitivePart("LegR", PrimitiveType.Cube, root.transform, new Vector3( 0.72f, 0.23f, 0f), new Vector3(0.14f, 0.46f, 0.48f), materials["MeshSteelDark"], keepCollider: false);
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateFlowerPlanterProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials)
        {
            if (IsInRestrictedZone(basePos, 0.4f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            CreatePrimitivePart("Pot", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.62f, 0.26f, 0.62f), materials["MeshRoofTile"], keepCollider: false);
            CreatePrimitivePart("Foliage", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.74f, 0.52f, 0.74f), materials["MeshFoliageGreen"], keepCollider: false);
            CreatePrimitivePart("Blossom", PrimitiveType.Sphere, root.transform, new Vector3(0.14f, 0.88f, 0.08f), new Vector3(0.24f, 0.20f, 0.24f), materials["MeshIndustrialYellow"], keepCollider: false);
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateBuntingStringProp(
            string name, Transform parent, Vector3 postA, Vector3 postB, Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            CreatePrimitivePart("PostA", PrimitiveType.Cylinder, root.transform, postA + Vector3.up * 2.1f, new Vector3(0.12f, 2.1f, 0.12f), materials["MeshTownTimber"], keepCollider: false);
            CreatePrimitivePart("PostB", PrimitiveType.Cylinder, root.transform, postB + Vector3.up * 2.1f, new Vector3(0.12f, 2.1f, 0.12f), materials["MeshTownTimber"], keepCollider: false);

            Material[] flagMats = { materials["MeshPaintRed"], materials["MeshIndustrialYellow"], materials["MeshPaintTeal"], materials["MeshSignPaint"] };
            int flags = 10;
            for (int i = 1; i < flags; i++)
            {
                float t = i / (float)flags;
                Vector3 p = Vector3.Lerp(postA + Vector3.up * 4.0f, postB + Vector3.up * 4.0f, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.65f;
                GameObject flag = CreatePrimitivePart($"Flag_{i}", PrimitiveType.Cube, root.transform, p, new Vector3(0.36f, 0.44f, 0.05f), flagMats[i % flagMats.Length], keepCollider: false);
                flag.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateSandPileProp(
            string name, Transform parent, Vector3 basePos, float radius, float height, Dictionary<string, Material> materials)
        {
            if (IsInRestrictedZone(basePos, radius)) return null;
            GameObject mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mound.name = name;
            Object.DestroyImmediate(mound.GetComponent<Collider>());
            mound.transform.SetParent(parent, false);
            mound.transform.position = new Vector3(basePos.x, -height * 0.22f, basePos.z);
            mound.transform.localScale = new Vector3(radius * 2f, height * 2f, radius * 2f);
            MeshRenderer mr = mound.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = materials["MeshRetroBeige"];
            MarkStaticBatchingRecursive(mound);
            return mound;
        }

        private static GameObject CreateMailboxProp(
            string name, Transform parent, Vector3 basePos, float yawDegrees, Dictionary<string, Material> materials)
        {
            if (IsInRestrictedZone(basePos, 0.4f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            CreatePrimitivePart("Post", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.14f, 1.16f, 0.14f), materials["MeshTownTimber"], keepCollider: false);
            CreatePrimitivePart("Box", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.30f, 0.28f, 0.54f), materials["MeshPaintRed"], keepCollider: false);
            CreatePrimitivePart("Flag", PrimitiveType.Cube, root.transform, new Vector3(0.17f, 1.36f, 0.08f), new Vector3(0.04f, 0.22f, 0.10f), materials["MeshIndustrialYellow"], keepCollider: false);
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);
            return root;
        }

        private static GameObject CreateSmokestackProp(
            string name, Transform parent, Vector3 basePos, float height, Dictionary<string, Material> materials, bool addCollider)
        {
            if (IsInRestrictedZone(basePos, addCollider ? 1.8f : 0.6f)) return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            Material rust = materials.ContainsKey("MeshRustMetal") ? materials["MeshRustMetal"] : materials["MeshSteelDark"];
            CreatePrimitivePart("BasePlinth", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(2.2f, 1.8f, 2.2f), materials["MeshRoofTile"], keepCollider: addCollider);
            CreatePrimitivePart("StackTube", PrimitiveType.Cylinder, root.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(1.1f, height * 0.5f, 1.1f), rust, keepCollider: false);
            CreatePrimitivePart("RimCap", PrimitiveType.Cylinder, root.transform, new Vector3(0f, height + 0.15f, 0f), new Vector3(1.35f, 0.22f, 1.35f), materials["MeshSteelDark"], keepCollider: false);
            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            MarkStaticBatchingRecursive(root);

            // Lightweight rising smoke plume (max 18 particles, 4/sec -> negligible CPU)
            GameObject smokeObj = new GameObject($"{name}_SmokeVfx");
            smokeObj.transform.SetParent(root.transform, false);
            smokeObj.transform.localPosition = new Vector3(0f, height + 0.35f, 0f);
            smokeObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 4.2f;
            main.startSpeed = 1.35f;
            main.startSize = 1.4f;
            main.startColor = new Color(0.92f, 0.90f, 0.86f, 0.38f);
            main.maxParticles = 18;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 3.5f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.35f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));

            ParticleSystemRenderer psr = smokeObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null && materials.ContainsKey("SmokePuff")) psr.sharedMaterial = materials["SmokePuff"];

            return root;
        }

        private static void CreatePowerLineSpan(
            string name, Transform parent, Vector3 start, Vector3 end, float sagMeters, Material wireMat)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.08f;
            lr.sharedMaterial = wireMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            const int segments = 12;
            lr.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sagMeters;
                lr.SetPosition(i, p);
            }
        }

        private static void BuildGroundDecalsAndRoadMarkings(Transform livingRoot, Dictionary<string, Material> materials, System.Random rng)
        {
            GameObject decalsRoot = new GameObject("LivingWorldV2_Decals");
            decalsRoot.transform.SetParent(livingRoot, false);

            Material grassDark = materials.ContainsKey("DecalGrassDark") ? materials["DecalGrassDark"] : materials["TownGrass"];
            Material grassLight = materials.ContainsKey("DecalGrassLight") ? materials["DecalGrassLight"] : materials["MeshFoliageGreen"];
            Material dirtMat = materials.ContainsKey("DecalDirt") ? materials["DecalDirt"] : materials["TownRoad"];
            Material oilMat = materials.ContainsKey("DecalOil") ? materials["DecalOil"] : materials["Charcoal"];
            Material roadWearMat = materials.ContainsKey("DecalRoadWear") ? materials["DecalRoadWear"] : materials["Charcoal"];
            Material paintWhite = materials.ContainsKey("RoadPaintWhite") ? materials["RoadPaintWhite"] : materials["OffWhite"];

            // 1. 40 Grass Patches (dark/light meadow decals at y = 0.008)
            int grassPlaced = 0;
            int attempts = 0;
            while (grassPlaced < 40 && attempts < 400)
            {
                attempts++;
                float x = (float)(rng.NextDouble() * 240.0 - 120.0);
                float z = (float)(rng.NextDouble() * 310.0 - 50.0);
                Vector3 pos = new Vector3(x, 0.008f, z);
                if (IsInRestrictedZone(pos, 1.5f)) continue;

                float scale = 5.5f + (float)rng.NextDouble() * 7.5f;
                CreateFlatQuadDecal($"Decal_GrassPatch_{grassPlaced + 1}", decalsRoot.transform, pos,
                    (float)(rng.NextDouble() * 360.0), new Vector2(scale, scale * (0.75f + (float)rng.NextDouble() * 0.4f)),
                    (grassPlaced % 2 == 0) ? grassDark : grassLight);
                grassPlaced++;
            }

            // 2. 12 Oil Stains (workshop exit, Junkyard SP1, Construction SP4, Dock A SP5)
            Vector3[] oilSpots =
            {
                new Vector3(-2.5f, 0.019f, 14f), new Vector3(3.2f, 0.019f, 22f), new Vector3(-8f, 0.019f, 29f),
                new Vector3(-54f, 0.014f, -50f), new Vector3(-62f, 0.014f, -45f), new Vector3(-46f, 0.014f, -57f),
                new Vector3(95f, 0.014f, 190f), new Vector3(106f, 0.014f, 198f), new Vector3(88f, 0.014f, 194f),
                new Vector3(-12f, 0.019f, 244f), new Vector3(10f, 0.019f, 252f), new Vector3(2f, 0.019f, 234f)
            };
            for (int i = 0; i < oilSpots.Length; i++)
            {
                CreateFlatQuadDecal($"Decal_OilStain_{i + 1}", decalsRoot.transform, oilSpots[i], i * 47f,
                    new Vector2(2.0f + (i % 3) * 0.6f, 1.6f + (i % 2) * 0.5f), oilMat);
            }

            // 3. 16 Tire Marks / Road Wear Strips along main road & approach lanes
            for (int i = 0; i < 16; i++)
            {
                float z = 44f + i * 12.2f;
                float x = (i % 2 == 0 ? -2.8f : 2.8f) + ((i % 3) - 1) * 0.6f;
                CreateFlatQuadDecal($"Decal_TireMark_{i + 1}", decalsRoot.transform, new Vector3(x, 0.014f, z),
                    (i % 4 == 0 ? 4f : -3f), new Vector2(2.6f, 9.5f), roadWearMat);
            }

            // 4. 10 Plow / Dirt Tracks around Farm SP2 & Construction SP4
            for (int i = 0; i < 10; i++)
            {
                bool isFarm = i < 6;
                Vector3 dPos = isFarm
                    ? new Vector3(74f + (i % 3) * 10f, 0.011f, 66f + (i / 3) * 18f)
                    : new Vector3(90f + ((i - 6) % 2) * 14f, 0.011f, 184f + ((i - 6) / 2) * 14f);
                CreateFlatQuadDecal($"Decal_PlowTrack_{i + 1}", decalsRoot.transform, dPos, isFarm ? 12f : -18f,
                    new Vector2(4.2f, 11.0f), dirtMat);
            }

            // 5. Road Markings: center dashes every 8 m, 2 white edge lines (x = ±9.2), arrows (z 30/130/220), stop lines, ground distance labels
            GameObject markingsRoot = new GameObject("RoadMarkings");
            markingsRoot.transform.SetParent(decalsRoot.transform, false);

            // Center dashed line every 8 m (z 40..224)
            int dashIdx = 0;
            for (float z = 40f; z <= 224f; z += 8f)
            {
                dashIdx++;
                CreateVisualDecal($"RoadDash_{dashIdx}", markingsRoot.transform, new Vector3(0f, 0.015f, z),
                    new Vector3(0.32f, 0.008f, 3.8f), paintWhite);
            }

            // Two crisp white edge lines at x = ±9.2 along main straight (z 38..227)
            CreateVisualDecal("RoadEdgeLine_W", markingsRoot.transform, new Vector3(-9.2f, 0.015f, 132.5f), new Vector3(0.24f, 0.008f, 189f), paintWhite);
            CreateVisualDecal("RoadEdgeLine_E", markingsRoot.transform, new Vector3( 9.2f, 0.015f, 132.5f), new Vector3(0.24f, 0.008f, 189f), paintWhite);

            // 3 Forward Direction Arrows at z = 30, 130, 220
            float[] arrowZ = { 30f, 130f, 220f };
            for (int i = 0; i < arrowZ.Length; i++)
            {
                CreateRoadArrow($"RoadArrow_{Mathf.RoundToInt(arrowZ[i])}m", markingsRoot.transform, new Vector3(0f, 0.016f, arrowZ[i]), paintWhite);
            }

            // Stop Lines before intersections / turnaround
            CreateVisualDecal("RoadStopLine_Plaza", markingsRoot.transform, new Vector3(0f, 0.016f, 38.4f), new Vector3(17.6f, 0.008f, 0.65f), paintWhite);
            CreateVisualDecal("RoadStopLine_Mid", markingsRoot.transform, new Vector3(0f, 0.016f, 68.5f), new Vector3(17.6f, 0.008f, 0.55f), paintWhite);
            CreateVisualDecal("RoadStopLine_DockA", markingsRoot.transform, new Vector3(0f, 0.016f, 226.5f), new Vector3(17.6f, 0.008f, 0.70f), paintWhite);

            // Painted Ground Distance Markers ("50m", "100m", "150m", "200m")
            LoadPromptFonts(out _, out _, out _, out Font promptBold);
            for (int m = 1; m <= 4; m++)
            {
                float z = m * 50f;
                CreateVisualDecal($"GroundDistBar_{m * 50}m", markingsRoot.transform, new Vector3(-4.8f, 0.016f, z - 2.2f), new Vector3(4.2f, 0.008f, 0.35f), paintWhite);
                GameObject labelObj = new GameObject($"GroundDistText_{m * 50}m");
                labelObj.transform.SetParent(markingsRoot.transform, false);
                labelObj.transform.position = new Vector3(-4.8f, 0.020f, z);
                labelObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                TextMesh tm = labelObj.AddComponent<TextMesh>();
                tm.text = $"{m * 50} m";
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.fontSize = 48;
                tm.characterSize = 0.24f;
                tm.color = new Color(0.95f, 0.94f, 0.88f, 0.92f);
                if (promptBold != null)
                {
                    tm.font = promptBold;
                    MeshRenderer tmr = labelObj.GetComponent<MeshRenderer>();
                    if (tmr != null) tmr.sharedMaterial = promptBold.material;
                }
            }

            MarkStaticBatchingRecursive(decalsRoot);
        }

        private static void CreateRoadArrow(string name, Transform parent, Vector3 pos, Material paintMat)
        {
            GameObject arrow = new GameObject(name);
            arrow.transform.SetParent(parent, false);
            arrow.transform.position = pos;

            CreateVisualDecal("Shaft", arrow.transform, new Vector3(0f, 0f, -1.2f), new Vector3(0.42f, 0.008f, 3.2f), paintMat);
            GameObject headL = CreateVisualDecal("HeadL", arrow.transform, new Vector3(-0.62f, 0f, 0.55f), new Vector3(0.42f, 0.008f, 1.85f), paintMat);
            headL.transform.localRotation = Quaternion.Euler(0f, 38f, 0f);
            GameObject headR = CreateVisualDecal("HeadR", arrow.transform, new Vector3( 0.62f, 0f, 0.55f), new Vector3(0.42f, 0.008f, 1.85f), paintMat);
            headR.transform.localRotation = Quaternion.Euler(0f, -38f, 0f);
        }

        private static GameObject CreateFlatQuadDecal(string name, Transform parent, Vector3 pos, float yawDegrees, Vector2 size, Material mat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos;
            quad.transform.rotation = Quaternion.Euler(90f, yawDegrees, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return quad;
        }

        private static void BuildSkyCloudsAndBirds(Transform livingRoot, Dictionary<string, Material> materials, Material cloudCardMat)
        {
            GameObject skyRoot = new GameObject("LivingWorldV2_Sky");
            skyRoot.transform.SetParent(livingRoot, false);

            // 1. 14 Cloud Billboards (SM_Env_CloudBillboard.fbx, y = 62..106, r = 90..290 m, slow wind drift)
            GameObject cloudsRoot = new GameObject("SkyClouds");
            cloudsRoot.transform.SetParent(skyRoot.transform, false);
            Vector3 skyCenter = new Vector3(0f, 0f, 110f);

            // Stage v3 P2: keep the 26 clouds high enough to leave the horizon and sky visible from the player.
            const int cloudCount = 26;
            for (int i = 0; i < cloudCount; i++)
            {
                float angle = (i * (360f / cloudCount) + (i % 2) * 11f) * Mathf.Deg2Rad;
                float radius = (i < 11) ? (85f + i * 9f) : (180f + (i - 11) * 11f);
                float y = 75f + (i % 5) * 6f;
                Vector3 pos = skyCenter + new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);

                GameObject cloudRoot = new GameObject($"SkyCloud_{i + 1}");
                cloudRoot.transform.SetParent(cloudsRoot.transform, false);
                cloudRoot.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, i * 29f, 0f));

                GameObject fbx = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                    "Env/SM_Env_CloudBillboard.fbx", cloudRoot.transform, materials, cloudCardMat, stripColliders: true);
                if (fbx != null)
                {
                    float scaleXZ = 3.2f + (i % 4) * 1.15f;
                    float scaleY = 2.1f + (i % 3) * 0.65f;
                    fbx.transform.localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
                    MeshRenderer[] mrs = fbx.GetComponentsInChildren<MeshRenderer>(true);
                    for (int r = 0; r < mrs.Length; r++)
                    {
                        mrs[r].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mrs[r].receiveShadows = false;
                    }
                }

                AmbientCloudDrifter drifter = cloudRoot.AddComponent<AmbientCloudDrifter>();
                drifter.Configure(new Vector3(0.85f + (i % 3) * 0.25f, 0f, 0.28f), 0.55f + (i % 3) * 0.2f, 320f, skyCenter, i * 0.7f);
            }

            // Keep the gameplay sky unobstructed: this oversized billboard layer reads as a red ceiling from the workshop camera.
            cloudsRoot.SetActive(false);

            // 2. 2 Circling Bird Flocks (6 stylized V-wing birds each at y = 34 & y = 42, zero Canvas)
            GameObject birdsRoot = new GameObject("SkyBirdFlocks");
            birdsRoot.transform.SetParent(skyRoot.transform, false);
            CreateBirdFlock("BirdFlock_1", birdsRoot.transform, new Vector3(-28f, 35f, 95f), 46f, 13f, 6, materials["Charcoal"], 0f);
            CreateBirdFlock("BirdFlock_2", birdsRoot.transform, new Vector3(36f, 42f, 175f), 54f, -11f, 6, materials["Charcoal"], 140f);
            // Stage v3 P2: five flocks in total so the sky has life along the whole route.
            CreateBirdFlock("BirdFlock_3", birdsRoot.transform, new Vector3(-18f, 40f, 300f), 58f, 9f, 6, materials["Charcoal"], 60f);
            CreateBirdFlock("BirdFlock_4", birdsRoot.transform, new Vector3(26f, 38f, 455f), 62f, -8f, 6, materials["Charcoal"], 210f);
            CreateBirdFlock("BirdFlock_5", birdsRoot.transform, new Vector3(0f, 44f, 560f), 50f, 12f, 6, materials["Charcoal"], 300f);
        }

        private static void CreateBirdFlock(
            string name, Transform parent, Vector3 orbitCenter, float radius, float speedDeg, int birdCount, Material birdMat, float startAngle)
        {
            GameObject flockObj = new GameObject(name);
            flockObj.transform.SetParent(parent, false);
            Transform[] birdTransforms = new Transform[birdCount];

            for (int i = 0; i < birdCount; i++)
            {
                GameObject bird = new GameObject($"Bird_{i + 1}");
                bird.transform.SetParent(flockObj.transform, false);
                int row = (i + 1) / 2;
                int side = (i % 2 == 0) ? -1 : 1;
                bird.transform.localPosition = new Vector3(i == 0 ? 0f : side * row * 2.1f, (i % 3 - 1) * 0.6f, -row * 1.9f);

                GameObject wingL = CreatePrimitivePart("WingL", PrimitiveType.Cube, bird.transform, new Vector3(-0.34f, 0.05f, 0f), new Vector3(0.75f, 0.06f, 0.26f), birdMat, keepCollider: false);
                wingL.transform.localRotation = Quaternion.Euler(0f, 12f, -18f);
                GameObject wingR = CreatePrimitivePart("WingR", PrimitiveType.Cube, bird.transform, new Vector3( 0.34f, 0.05f, 0f), new Vector3(0.75f, 0.06f, 0.26f), birdMat, keepCollider: false);
                wingR.transform.localRotation = Quaternion.Euler(0f, -12f, 18f);

                MeshRenderer[] mrs = bird.GetComponentsInChildren<MeshRenderer>(true);
                for (int r = 0; r < mrs.Length; r++)
                {
                    mrs[r].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mrs[r].receiveShadows = false;
                }
                birdTransforms[i] = bird.transform;
            }

            AmbientBirdFlock flock = flockObj.AddComponent<AmbientBirdFlock>();
            flock.Configure(orbitCenter, radius, speedDeg, 1.6f, birdTransforms, startAngle);
        }

        private static void BuildAmbientWorldAudio(Transform livingRoot)
        {
            GameObject audioRoot = new GameObject("AmbientWorldAudio");
            audioRoot.transform.SetParent(livingRoot, false);

            AmbientWorldAudio amb = audioRoot.AddComponent<AmbientWorldAudio>();

            AudioSource birdsSrc = CreateAmbientLoopChild(audioRoot.transform, "Loop_Amb_Birds", new Vector3(0f, 8f, 110f));
            AudioSource windSrc = CreateAmbientLoopChild(audioRoot.transform, "Loop_Amb_Wind", new Vector3(0f, 12f, 120f));
            AudioSource townSrc = CreateAmbientLoopChild(audioRoot.transform, "Loop_Amb_TownFar", new Vector3(-78f, 4f, 128f));
            AudioSource workshopSrc = CreateAmbientLoopChild(audioRoot.transform, "Loop_Amb_WorkshopHum", new Vector3(0f, 2f, -2f));

            amb.ConfigureLoops(
                LoadClip("Amb_Birds.wav"), birdsSrc,
                LoadClip("Amb_Wind.wav"), windSrc,
                LoadClip("Amb_TownFar.wav"), townSrc,
                LoadClip("Amb_WorkshopHum.wav"), workshopSrc);

            AmbientWorldAudio.OneShotSlot[] oneShots =
            {
                new AmbientWorldAudio.OneShotSlot
                {
                    label = "CowMoo_Farm",
                    clip = LoadClip("SFX_CowMoo.wav"),
                    worldPosition = new Vector3(88f, 2f, 78f),
                    minIntervalSeconds = 14f,
                    maxIntervalSeconds = 28f,
                    volume = 0.15f,
                    minDistance = 16f,
                    maxDistance = 170f
                },
                new AmbientWorldAudio.OneShotSlot
                {
                    label = "CrowCaw_Countryside",
                    clip = LoadClip("SFX_CrowCaw.wav"),
                    worldPosition = new Vector3(-56f, 8f, -45f),
                    minIntervalSeconds = 12f,
                    maxIntervalSeconds = 26f,
                    volume = 0.14f,
                    minDistance = 14f,
                    maxDistance = 160f
                },
                new AmbientWorldAudio.OneShotSlot
                {
                    label = "MetalClang_Construction",
                    clip = LoadClip("SFX_MetalClang.wav"),
                    worldPosition = new Vector3(102f, 5f, 196f),
                    minIntervalSeconds = 15f,
                    maxIntervalSeconds = 30f,
                    volume = 0.16f,
                    minDistance = 18f,
                    maxDistance = 180f
                },
                new AmbientWorldAudio.OneShotSlot
                {
                    label = "DistantTruck_DockA",
                    clip = LoadClip("SFX_DistantTruck.wav"),
                    worldPosition = new Vector3(0f, 3f, 246f),
                    minIntervalSeconds = 16f,
                    maxIntervalSeconds = 30f,
                    volume = 0.15f,
                    minDistance = 20f,
                    maxDistance = 210f
                }
            };
            amb.ConfigureOneShots(oneShots);
        }

        private static AudioSource CreateAmbientLoopChild(Transform parent, string name, Vector3 pos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos;
            AudioSource src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0.3f;
            return src;
        }

        private static GameObject CreatePrimitivePart(
            string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static void MarkStaticBatchingRecursive(GameObject root)
        {
            if (root == null) return;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                GameObjectUtility.SetStaticEditorFlags(all[i].gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        /// <summary>Instantiates one SM_Env_* Blender prop, scaled to a target height and grounded at y = 0.</summary>
        private static GameObject CreateEnvFbxProp(
            string name,
            Transform parent,
            string fbxFileName,
            Vector3 basePos,
            float yawDegrees,
            float targetHeight,
            Dictionary<string, Material> materials,
            Material fallbackMat,
            bool addSolidCollider,
            float extraScaleXZ = 1f)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yawDegrees, 0f));

            // Env and density props live in Art/Models/Env, so resolve their sub-folder path automatically.
            string fbxRelativePath = (fbxFileName.StartsWith("SM_Env_") || fbxFileName.StartsWith("SM_Prop_"))
                ? $"Env/{fbxFileName}"
                : fbxFileName;

            GameObject model = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                fbxRelativePath, root.transform, materials, fallbackMat, stripColliders: true);

            if (model == null)
            {
                return root;
            }

            Bounds bounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(model.transform);
            float uniform = targetHeight / Mathf.Max(0.1f, bounds.size.y);
            model.transform.localScale = new Vector3(uniform * extraScaleXZ, uniform, uniform * extraScaleXZ);
            model.transform.localPosition = new Vector3(-bounds.center.x * uniform * extraScaleXZ, -bounds.min.y * uniform, -bounds.center.z * uniform * extraScaleXZ);

            GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);

            if (addSolidCollider)
            {
                GameObject colObj = new GameObject("Env_SolidCollider");
                colObj.transform.SetParent(root.transform, false);
                colObj.layer = GameLayers.WorkshopFloor;
                BoxCollider col = colObj.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, bounds.size.y * uniform * 0.5f, 0f);
                col.size = new Vector3(
                    Mathf.Max(0.5f, bounds.size.x * uniform * extraScaleXZ * 0.9f),
                    Mathf.Max(0.5f, bounds.size.y * uniform),
                    Mathf.Max(0.5f, bounds.size.z * uniform * extraScaleXZ * 0.9f));
            }

            return root;
        }

        /// <summary>Barn + windmill with a spinning brass/timber rotor hub aligned to the upright FBX sail hub.</summary>
        private static GameObject CreateWindmillProp(
            string name,
            Transform parent,
            Vector3 basePos,
            float yawDegrees,
            float targetHeight,
            float spinSpeed,
            Dictionary<string, Material> materials)
        {
            GameObject root = CreateEnvFbxProp(
                name, parent, "SM_Env_BarnWindmill.fbx", basePos, yawDegrees, targetHeight,
                materials, materials["MeshRoofTile"], addSolidCollider: true);

            Transform model = root.transform.childCount > 0 ? root.transform.GetChild(0) : null;
            float height = targetHeight;
            Bounds rootBounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(root.transform);

            // Upright SM_Env_BarnWindmill already carries its timber cross-sails on the +Z gable peak;
            // attach a matching spinning brass hub + slim timber wind vanes at the exact sail hub so it
            // animates cleanly without clashing with the barn wall.
            GameObject rotor = new GameObject("WindmillSails");
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = new Vector3(0f, height * 0.725f, rootBounds.max.z + 0.06f);
            rotor.transform.localRotation = Quaternion.identity;

            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "RotorHub";
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            hub.transform.SetParent(rotor.transform, false);
            hub.transform.localPosition = Vector3.zero;
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(height * 0.06f, height * 0.025f, height * 0.06f);
            MeshRenderer hubRenderer = hub.GetComponent<MeshRenderer>();
            if (hubRenderer != null) hubRenderer.sharedMaterial = materials["MeshBrass"];

            float vaneLen = height * 0.24f;
            for (int i = 0; i < 4; i++)
            {
                GameObject sail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sail.name = $"Sail_{i}";
                Object.DestroyImmediate(sail.GetComponent<Collider>());
                sail.transform.SetParent(rotor.transform, false);
                sail.transform.localPosition = Quaternion.Euler(0f, 0f, i * 90f + 45f) * new Vector3(vaneLen * 0.5f, 0f, 0f);
                sail.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f + 45f);
                sail.transform.localScale = new Vector3(vaneLen, height * 0.032f, height * 0.012f);
                MeshRenderer sailRenderer = sail.GetComponent<MeshRenderer>();
                if (sailRenderer != null) sailRenderer.sharedMaterial = materials["MeshWoodPlank"];
            }

            WindmillSpinner spinner = root.AddComponent<WindmillSpinner>();
            spinner.Configure(rotor.transform, spinSpeed);

            if (model != null)
            {
                GameLayers.SetLayerRecursively(root, GameLayers.WorkshopFloor);
            }

            return root;
        }

        private static void BuildWorkshopPartShelves(
            Transform workshopParent,
            PartCatalogSO catalog,
            Dictionary<string, Material> materials,
            AudioClip pickupSfx)
        {
            if (catalog == null) return;

            GameObject shelvesRoot = new GameObject("PartShelfRacks");
            shelvesRoot.transform.SetParent(workshopParent, false);

            // Rack 1 (West Wall, facing East +X): 6 Structural & Compact Wheel Parts (2 per tier x 3 tiers)
            string[] westParts =
            {
                "steel_beam", "wood_plank", "metal_plate",
                "weight_block", "rubber_bumper", "small_wheel"
            };
            BuildSinglePartShelfRack(
                "PartShelfRack_West_FrameAndWheels",
                shelvesRoot.transform,
                new Vector3(-9.75f, 0f, 0.5f),
                Quaternion.Euler(0f, 90f, 0f),
                westParts,
                catalog,
                materials,
                pickupSfx);

            // Rack 2 (East Wall, facing West -X): 6 Off-Road Wheel, Power & Control Parts
            string[] eastParts =
            {
                "large_wheel", "driver_seat", "electric_motor",
                "gas_engine", "control_switch", "headlight_horn"
            };
            BuildSinglePartShelfRack(
                "PartShelfRack_East_PowerAndControls",
                shelvesRoot.transform,
                new Vector3(9.75f, 0f, 0.5f),
                Quaternion.Euler(0f, -90f, 0f),
                eastParts,
                catalog,
                materials,
                pickupSfx);

            // Rack 3 (Back-East Wall, facing North +Z): 6 Mechanical Joints & Utility Parts
            string[] backParts =
            {
                "hinge", "bearing", "spring",
                "piston", "rope_cable", "winch_hook"
            };
            BuildSinglePartShelfRack(
                "PartShelfRack_BackEast_JointsAndUtility",
                shelvesRoot.transform,
                new Vector3(5.0f, 0f, -10.8f),
                Quaternion.identity,
                backParts,
                catalog,
                materials,
                pickupSfx);

            // Rack 4 (West Wall, facing East +X): 6 non-vehicle contraption & furniture parts (24 parts total)
            string[] contraptionParts =
            {
                "fan_blade", "saw_blade", "rocket_thruster",
                "cargo_crate", "table_frame", "lamp_bulb"
            };
            // Rack 5 (Back-West Wall): the 9 Stage Density v3 non-vehicle parts (33 shelf slots total)
            string[] stageV3Parts =
            {
                "fan_stand", "rice_cooker", "washing_machine",
                "lawn_mower", "water_pump", "rice_cart",
                "mini_ferris_wheel", "carousel", "sugarcane_press"
            };
            BuildSinglePartShelfRack(
                "PartShelfRack_BackWest_StageV3Parts",
                shelvesRoot.transform,
                new Vector3(-3.5f, 0f, -10.8f),
                Quaternion.identity,
                stageV3Parts,
                catalog,
                materials,
                pickupSfx);

            BuildSinglePartShelfRack(
                "PartShelfRack_West_ContraptionsAndFurniture",
                shelvesRoot.transform,
                new Vector3(-9.75f, 0f, -5.5f),
                Quaternion.Euler(0f, 90f, 0f),
                contraptionParts,
                catalog,
                materials,
                pickupSfx);
        }

        private static void BuildSinglePartShelfRack(
            string rackName,
            Transform parent,
            Vector3 worldPos,
            Quaternion worldRot,
            string[] partIds,
            PartCatalogSO catalog,
            Dictionary<string, Material> materials,
            AudioClip pickupSfx)
        {
            GameObject rack = new GameObject(rackName);
            rack.transform.SetParent(parent, false);
            rack.transform.SetPositionAndRotation(worldPos, worldRot);

            Material shelfFallback = materials.ContainsKey("MeshShelfRack") ? materials["MeshShelfRack"] : materials["TownTimber"];
            GameObject rackMesh = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                "SM_ShelfRack.fbx", rack.transform, materials, shelfFallback, stripColliders: true);

            Bounds rackBounds = new Bounds(new Vector3(0f, 1.30f, 0f), new Vector3(3.28f, 2.60f, 1.06f));
            if (rackMesh != null)
            {
                rackBounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(rackMesh.transform);
                // Ensure long dimension of rack is along local X
                if (rackBounds.size.z > rackBounds.size.x * 1.15f)
                {
                    rackMesh.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    rackBounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(rackMesh.transform);
                }
                GameLayers.SetLayerRecursively(rackMesh, GameLayers.WorkshopFloor);
                Debug.Log($"[ITGI Models] Wired {rackName} <- SM_ShelfRack.fbx | BoundsSize=({rackBounds.size.x:F2}, {rackBounds.size.y:F2}, {rackBounds.size.z:F2}) MinY={rackBounds.min.y:F2}");
            }

            // Solid rack back/frame collider on WorkshopFloor layer (keeps front shelf slots open for easy raycast)
            GameObject rackColliderObj = new GameObject("Rack_SolidCollider");
            rackColliderObj.transform.SetParent(rack.transform, false);
            rackColliderObj.layer = GameLayers.WorkshopFloor;
            BoxCollider rackCol = rackColliderObj.AddComponent<BoxCollider>();
            rackCol.center = new Vector3(rackBounds.center.x, rackBounds.center.y, rackBounds.min.z + rackBounds.size.z * 0.25f);
            rackCol.size = new Vector3(rackBounds.size.x, rackBounds.size.y, Mathf.Max(0.24f, rackBounds.size.z * 0.38f));

            // 3 Shelf Tiers x 2 Columns = 6 spacious Blender part display bays per SM_ShelfRack
            int tierCount = 3;
            int colsPerTier = Mathf.Max(1, Mathf.CeilToInt(partIds.Length / (float)tierCount));
            float usableWidth = Mathf.Max(2.2f, rackBounds.size.x - 0.56f);
            float colSpacing = colsPerTier > 1 ? usableWidth / colsPerTier : 0f;
            float baseMinY = Mathf.Max(0f, rackBounds.min.y);
            float rackH = Mathf.Max(2.0f, rackBounds.size.y);
            float[] tierSurfaceY =
            {
                baseMinY + rackH * 0.105f,
                baseMinY + rackH * 0.425f,
                baseMinY + rackH * 0.74f
            };

            for (int i = 0; i < partIds.Length; i++)
            {
                PartDataSO partData = catalog.GetById(partIds[i]);
                if (partData == null) continue;

                int tier = Mathf.Min(tierCount - 1, i / colsPerTier);
                int col = i % colsPerTier;
                float startX = -((colsPerTier - 1) * colSpacing) * 0.5f;
                float localX = startX + col * colSpacing;
                float shelfTopY = tierSurfaceY[tier];

                GameObject slotObj = new GameObject($"ShelfPickup_{partData.PartId}");
                slotObj.transform.SetParent(rack.transform, false);
                slotObj.transform.localPosition = new Vector3(localX, shelfTopY + 0.30f, rackBounds.center.z + 0.08f);
                slotObj.layer = 0; // Default interactable layer

                BoxCollider emptyBayCol = slotObj.AddComponent<BoxCollider>();
                emptyBayCol.size = new Vector3(Mathf.Min(1.25f, colSpacing * 0.88f), 0.62f, Mathf.Max(0.86f, rackBounds.size.z * 0.86f));

                GameObject restAnchor = new GameObject("RestAnchor");
                restAnchor.transform.SetParent(slotObj.transform, false);
                restAnchor.transform.localPosition = Vector3.zero;
                restAnchor.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);

                ShelfPartPickup pickup = slotObj.AddComponent<ShelfPartPickup>();
                Vector3 fitScaleVec = Vector3.one;
                LoosePhysicsPart shelfPart = null;

                if (partData.Prefab != null)
                {
                    shelfPart = LoosePhysicsPart.CreateOnShelf(
                        partData,
                        pickup,
                        restAnchor.transform.position,
                        restAnchor.transform.rotation,
                        Vector3.one,
                        slotObj.transform,
                        playPopIn: false);

                    if (shelfPart != null)
                    {
                        Bounds vb = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(shelfPart.transform);
                        float maxDim = Mathf.Max(0.25f, Mathf.Max(vb.size.x, Mathf.Max(vb.size.y, vb.size.z)));
                        float fitScale = Mathf.Min(0.84f, 0.66f / maxDim);
                        fitScaleVec = Vector3.one * fitScale;
                        float bottomOffset = -vb.min.y * fitScale;
                        restAnchor.transform.localPosition = new Vector3(
                            -vb.center.x * fitScale,
                            -0.28f + bottomOffset,
                            -vb.center.z * fitScale);

                        shelfPart.transform.SetPositionAndRotation(restAnchor.transform.position, restAnchor.transform.rotation);
                        shelfPart.transform.localScale = fitScaleVec;
                        shelfPart.BindHomeShelfSlot(pickup, fitScaleVec);
                    }
                }

                pickup.Configure(partData, pickupSfx, restAnchor.transform, fitScaleVec, shelfPart, emptyBayCol);
            }
        }

        private static void BuildWorkshopComputerDesk(
            Transform workshopParent,
            Dictionary<string, Material> materials,
            AudioClip computerOpenSfx,
            AudioClip printerPrintSfx,
            AudioClip rattleLooseSfx,
            AudioClip stickerPeelSfx,
            out StickerPrinter stickerPrinter)
        {
            stickerPrinter = null;
            GameObject deskRoot = new GameObject("WorkshopComputerDesk");
            deskRoot.transform.SetParent(workshopParent, false);
            deskRoot.transform.position = new Vector3(-5.8f, 0f, -9.8f);
            deskRoot.transform.rotation = Quaternion.Euler(0f, 24f, 0f);

            Material deskFallback = materials.ContainsKey("MeshTownTimber") ? materials["MeshTownTimber"] : materials["TownTimber"];
            GameObject pcModel = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                "SM_WorkshopComputer.fbx", deskRoot.transform, materials, deskFallback, stripColliders: true);

            Bounds pcBounds = new Bounds(new Vector3(0f, 0.81f, 0f), new Vector3(2.20f, 1.62f, 1.15f));
            if (pcModel != null)
            {
                pcBounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(pcModel.transform);
                GameLayers.SetLayerRecursively(pcModel, GameLayers.WorkshopFloor);
                Debug.Log($"[ITGI Models] Wired WorkshopComputerDesk <- SM_WorkshopComputer.fbx | BoundsSize=({pcBounds.size.x:F2}, {pcBounds.size.y:F2}, {pcBounds.size.z:F2})");
            }

            // Solid desk physics collider on WorkshopFloor layer
            GameObject deskColObj = new GameObject("Desk_SolidCollider");
            deskColObj.transform.SetParent(deskRoot.transform, false);
            deskColObj.layer = GameLayers.WorkshopFloor;
            BoxCollider deskCol = deskColObj.AddComponent<BoxCollider>();
            deskCol.center = new Vector3(pcBounds.center.x, pcBounds.min.y + pcBounds.size.y * 0.28f, pcBounds.center.z);
            deskCol.size = new Vector3(pcBounds.size.x, pcBounds.size.y * 0.54f, pcBounds.size.z);

            // Interactive WorkshopComputer collider covering the CRT/desktop
            GameObject pcInteractive = new GameObject("WorkshopComputer");
            pcInteractive.transform.SetParent(deskRoot.transform, false);
            pcInteractive.transform.localPosition = new Vector3(pcBounds.center.x, pcBounds.center.y + pcBounds.size.y * 0.14f, pcBounds.center.z);
            pcInteractive.layer = 0;

            BoxCollider pcCol = pcInteractive.AddComponent<BoxCollider>();
            pcCol.size = new Vector3(Mathf.Max(1.6f, pcBounds.size.x * 0.92f), Mathf.Max(1.05f, pcBounds.size.y * 0.65f), Mathf.Max(1.05f, pcBounds.size.z * 0.95f));

            WorkshopComputer computer = pcInteractive.AddComponent<WorkshopComputer>();
            computer.Configure(computerOpenSfx, "shop");

            // 3D Counterfeit Sticker Printer on the desk, next to the workshop PC (front-right side)
            PartDataSO stickerPartData = EnsureFakeSpecStickerPartData(materials);
            stickerPrinter = BuildStickerPrinter(deskRoot.transform, pcBounds, materials, stickerPartData, printerPrintSfx, rattleLooseSfx, stickerPeelSfx);
        }

        private static StickerPrinter BuildStickerPrinter(
            Transform deskRoot,
            Bounds pcBounds,
            Dictionary<string, Material> materials,
            PartDataSO stickerPartData,
            AudioClip printerPrintSfx,
            AudioClip rattleLooseSfx,
            AudioClip stickerPeelSfx)
        {
            Material fallback = materials.ContainsKey("MeshRetroBeige") ? materials["MeshRetroBeige"] : materials["SteelGray"];

            GameObject printerRoot = new GameObject("StickerPrinter3D");
            printerRoot.transform.SetParent(deskRoot, false);

            GameObject model = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                "SM_StickerPrinter.fbx", printerRoot.transform, materials, fallback, stripColliders: true);

            Bounds modelBounds = new Bounds(Vector3.zero, new Vector3(0.46f, 0.34f, 0.38f));
            float uniformScale = 1f;
            if (model != null)
            {
                modelBounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(model.transform);
                uniformScale = Mathf.Clamp(0.46f / Mathf.Max(0.05f, modelBounds.size.x), 0.05f, 6f);
                model.transform.localScale = Vector3.one * uniformScale;

                MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    GameLayers.SetLayerRecursively(renderers[i].gameObject, GameLayers.WorkshopFloor);
                }

                Debug.Log($"[ITGI Models] Wired StickerPrinter3D <- SM_StickerPrinter.fbx | Scale={uniformScale:F3} | BoundsSize=({modelBounds.size.x:F2}, {modelBounds.size.y:F2}, {modelBounds.size.z:F2})");
            }

            float deskTopY = pcBounds.min.y + pcBounds.size.y * 0.56f;
            float scaledMinY = modelBounds.min.y * uniformScale;
            float scaledMinX = modelBounds.min.x * uniformScale;
            float scaledMaxX = modelBounds.max.x * uniformScale;
            float scaledMinZ = modelBounds.min.z * uniformScale;
            float scaledMaxZ = modelBounds.max.z * uniformScale;

            // Verified with in-game renders from the player's viewpoint (yaw 0/90/180/270): SM_StickerPrinter
            // puts its paper roll + 3-button panel on its local +Z face, which is exactly the desk-local +Z
            // side where the player stands -> no extra yaw is needed.
            const float PrinterYaw = 0f;
            printerRoot.transform.localRotation = Quaternion.Euler(0f, PrinterYaw, 0f);

            // A 180 deg yaw keeps the desk-space footprint aligned with the model extents.
            float footprintHalfX = modelBounds.size.x * uniformScale * 0.5f;
            float footprintHalfZ = modelBounds.size.z * uniformScale * 0.5f;
            float deskHalfX = pcBounds.size.x * 0.5f;
            float deskHalfZ = pcBounds.size.z * 0.5f;

            float deskLocalX = Mathf.Clamp(pcBounds.max.x - footprintHalfX - 0.10f, pcBounds.min.x + footprintHalfX, pcBounds.max.x - footprintHalfX);
            float deskLocalZ = Mathf.Clamp(pcBounds.min.z + 0.20f + footprintHalfZ, pcBounds.min.z + footprintHalfZ, pcBounds.max.z - footprintHalfZ);

            printerRoot.transform.localPosition = new Vector3(
                deskLocalX,
                deskTopY - scaledMinY,
                deskLocalZ);
            Debug.Log($"[ITGI Models] StickerPrinter placed on desk at local=({deskLocalX:F2}, {deskLocalZ:F2}) yaw={PrinterYaw} deskHalf=({deskHalfX:F2}, {deskHalfZ:F2}) footprint=({footprintHalfX:F2}, {footprintHalfZ:F2})");

            // Solid desk-mounted physics collider (WorkshopFloor layer)
            GameObject printerColObj = new GameObject("Printer_SolidCollider");
            printerColObj.transform.SetParent(printerRoot.transform, false);
            printerColObj.layer = GameLayers.WorkshopFloor;
            BoxCollider printerCol = printerColObj.AddComponent<BoxCollider>();
            printerCol.center = new Vector3(modelBounds.center.x * uniformScale, modelBounds.center.y * uniformScale, modelBounds.center.z * uniformScale);
            printerCol.size = new Vector3(
                Mathf.Max(0.12f, modelBounds.size.x * uniformScale),
                Mathf.Max(0.10f, modelBounds.size.y * uniformScale),
                Mathf.Max(0.12f, modelBounds.size.z * uniformScale));

            // Paper output tray sits on the SAME +Z face as the paper slot / buttons, pushed 4.5 cm clear of
            // the solid collider, so printed sheets slide out toward the player instead of inside the printer.
            GameObject trayObj = new GameObject("StickerTraySpawn");
            trayObj.transform.SetParent(printerRoot.transform, false);
            // Sits just above the desk surface (so the sheet never drops off the desk) and 16 cm in
            // front of the printer body, which is clear of the solid collider for the whole sheet.
            trayObj.transform.localPosition = new Vector3(
                modelBounds.center.x * uniformScale,
                scaledMinY + 0.02f,
                scaledMaxZ + 0.16f);
            trayObj.transform.localRotation = Quaternion.identity;

            AudioSource printerAudio = printerRoot.AddComponent<AudioSource>();
            printerAudio.playOnAwake = false;
            printerAudio.spatialBlend = 0.85f;
            printerAudio.minDistance = 1.2f;
            printerAudio.maxDistance = 16f;
            printerAudio.rolloffMode = AudioRolloffMode.Linear;

            StickerPrinter printer = printerRoot.AddComponent<StickerPrinter>();
            printer.ConfigureRuntime(stickerPartData, trayObj.transform);
            printer.ConfigureReferences(null, stickerPartData, trayObj.transform, printerAudio, printerPrintSfx);
            printer.ConfigureImpactAudio(rattleLooseSfx, stickerPeelSfx);
            return printer;
        }

        private const string StickerPrefabPath = "Assets/_Project/Prefabs/Props/PF_FakeSpecSticker.prefab";
        private const string StickerPartDataPath = "Assets/_Project/Data/PartData_FakeSpecSticker.asset";
        private const string StickerTexturePath = "Assets/_Project/Art/Textures/Painterly/Tex_FakeSpecSticker.png";

        /// <summary>
        /// Builds the PF_FakeSpecSticker prefab (mesh + Rigidbody + BoxCollider + FakeSpecSticker) and its
        /// non-catalog PartDataSO so the sheet can be spawned, dragged and welded-pasted like a real part.
        /// </summary>
        private static PartDataSO EnsureFakeSpecStickerPartData(Dictionary<string, Material> materials)
        {
            EnsureFolderPath("Assets/_Project/Prefabs");
            EnsureFolderPath("Assets/_Project/Prefabs/Props");

            TextureImporter importer = AssetImporter.GetAtPath(StickerTexturePath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    changed = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }
                if (!importer.sRGBTexture)
                {
                    importer.sRGBTexture = true;
                    changed = true;
                }
                if (importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            PartDataSO data = AssetDatabase.LoadAssetAtPath<PartDataSO>(StickerPartDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PartDataSO>();
                AssetDatabase.CreateAsset(data, StickerPartDataPath);
            }

            // Always rebuild PF_FakeSpecSticker.prefab so FBX transform/material updates propagate cleanly.
            Material faceFallback = materials.ContainsKey("MeshFakeStickerFace") ? materials["MeshFakeStickerFace"] : materials["OffWhite"];

            GameObject root = new GameObject("PF_FakeSpecSticker");
            GameObject model = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                "SM_FakeSticker.fbx", root.transform, materials, faceFallback, stripColliders: true);

            Bounds bounds = new Bounds(Vector3.zero, new Vector3(0.26f, 0.16f, 0.01f));
            if (model != null)
            {
                bounds = Milestone1ProjectSetup.ComputeLocalHierarchyBounds(model.transform);
                Debug.Log($"[ITGI Models] Wired PF_FakeSpecSticker <- SM_FakeSticker.fbx | BoundsSize=({bounds.size.x:F2}, {bounds.size.y:F2}, {bounds.size.z:F2})");
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = bounds.center;
            col.size = new Vector3(
                Mathf.Max(0.02f, bounds.size.x),
                Mathf.Max(0.02f, bounds.size.y),
                Mathf.Max(0.008f, bounds.size.z));

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.linearDamping = 0.45f;
            rb.angularDamping = 1.1f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            FakeSpecSticker sticker = root.AddComponent<FakeSpecSticker>();
            sticker.Configure(FakeStickerGrade.AuthenticClaim100);

            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, StickerPrefabPath);
            Object.DestroyImmediate(root);

            data.ConfigureRuntime(
                "fake_spec_sticker",
                "สติ๊กเกอร์สเปกปลอม",
                PartCategory.Structural,
                prefabAsset,
                null,
                new Vector3(0.14f, 0.006f, 0.09f),
                0.4f,
                Mathf.RoundToInt(FakeSpecSticker.PremiumForgedMotPrice),
                800f,
                600f,
                weldable: false,
                desc: "แผ่นสติ๊กเกอร์ปลอมที่ปริ้นจากเครื่องในโรงรถ เอาไว้แปะทับสเปกชิ้นส่วนตลาดมืด");
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void EnsureFolderPath(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolderPath(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void SpawnShowcaseBuggy(Transform parent, PartCatalogSO catalog, Vector3 worldPos, Quaternion worldRot)
        {
            if (catalog == null) return;

            GameObject root = new GameObject("ShowcaseStarterBuggy");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(worldPos, worldRot);

            BlueprintData bp = VehiclePresetFactory.CreateStarterCarBlueprint();
            for (int i = 0; i < bp.parts.Count; i++)
            {
                BlueprintPartData p = bp.parts[i];
                PartDataSO data = catalog.GetById(p.partDataId);
                if (data == null || data.Prefab == null) continue;

                GameObject copy = Object.Instantiate(data.Prefab, root.transform);
                copy.name = $"Showcase_{p.instanceId}";
                copy.transform.localPosition = p.GetPosition();
                copy.transform.localRotation = p.GetRotation();
                StripRuntimeComponentsForDisplay(copy);
                GameLayers.SetLayerRecursively(copy, 0);
            }
        }

        private static void StripRuntimeComponentsForDisplay(GameObject target)
        {
            foreach (ActuatorBase act in target.GetComponentsInChildren<ActuatorBase>(true)) Object.DestroyImmediate(act);
            foreach (SeatController seat in target.GetComponentsInChildren<SeatController>(true)) Object.DestroyImmediate(seat);
            foreach (ControlSwitchController sw in target.GetComponentsInChildren<ControlSwitchController>(true)) Object.DestroyImmediate(sw);
            foreach (ContraptionPart cp in target.GetComponentsInChildren<ContraptionPart>(true)) Object.DestroyImmediate(cp);
            foreach (WheelCollider wc in target.GetComponentsInChildren<WheelCollider>(true)) Object.DestroyImmediate(wc);
            foreach (Collider col in target.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (Rigidbody rb in target.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            foreach (AudioSource src in target.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(src);
            foreach (Light light in target.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light);
        }

        private static void CreateDiegeticWorkshopCanvas(WorkshopController controller, PartCatalogSO catalog, SimulationManager simulation, CatCareManager catCare, RouteEventDirector routeEvents, CareerProgressManager career, StickerPrinter stickerPrinter = null)
        {
            LoadPromptFonts(out Font fontRegular, out Font fontMedium, out Font fontSemiBold, out Font fontBold);
            Sprite passSprite = LoadSprite("Icon_ContractPass.png");
            Sprite failSprite = LoadSprite("Icon_ContractFail.png");
            Sprite heatSprite = LoadSprite("Icon_Heat.png");
            Sprite phoneSprite = LoadSprite("Icon_Phone.png");
            Sprite phoneMissedSprite = LoadSprite("Icon_PhoneMissed.png");

            GameObject canvasObj = new GameObject("WorkshopHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            DiegeticWorkshopHUD diegeticHud = canvasObj.AddComponent<DiegeticWorkshopHUD>();
            WiringHUD wiringHud = canvasObj.AddComponent<WiringHUD>();
            WorkshopComputerTerminalUI computerTerminal = canvasObj.AddComponent<WorkshopComputerTerminalUI>();
            PauseMenuUI pauseMenu = canvasObj.AddComponent<PauseMenuUI>();
            ContractResultUI contractResultUi = canvasObj.AddComponent<ContractResultUI>();
            DisputeModalUI disputeModalUi = canvasObj.AddComponent<DisputeModalUI>();
            CallbackPhoneUI callbackPhoneUi = canvasObj.AddComponent<CallbackPhoneUI>();
            CallbackComplaintManager callbackManager = canvasObj.AddComponent<CallbackComplaintManager>();
            CatPanelUI catPanelUi = canvasObj.AddComponent<CatPanelUI>();
            RouteEventBannerUI routeEventBannerUi = canvasObj.AddComponent<RouteEventBannerUI>();
            CareerLedgerUI careerLedgerUi = canvasObj.AddComponent<CareerLedgerUI>();
            CareerEndingUI careerEndingUi = canvasObj.AddComponent<CareerEndingUI>();

            // === 1. ULTRA-MINIMAL TOP-LEFT MODE & HOLDING PILLS (Dark Frosted Glass + Amber Dot) ===
            GameObject modeBadge = CreateCleanSurface(
                "ModeStatusBadge", canvasObj.transform, CleanSurfaceKind.GlassPill,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -64f), new Vector2(196f, -24f));
            CleanRoundedSurface modeSurface = modeBadge.GetComponent<CleanRoundedSurface>();

            GameObject modeDotObj = CreateCleanSurface(
                "ModeStatusDot", modeBadge.transform, CleanSurfaceKind.StatusDot,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16f, -4.5f), new Vector2(25f, 4.5f));
            Image modeDotImg = modeDotObj.GetComponent<Image>();
            modeDotImg.color = CleanUITheme.AmberPrimary;

            Text modeBadgeTxt = CreateText(
                "ModeStatusText", modeBadge.transform,
                new Vector2(34f, 0f), new Vector2(-14f, 0f),
                "โหมดประกอบรถ", fontSemiBold, 15, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            GameObject holdingBadge = CreateCleanSurface(
                "HoldingPartBadge", canvasObj.transform, CleanSurfaceKind.GlassPill,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(206f, -64f), new Vector2(494f, -24f));
            Text holdingTxt = CreateText(
                "HoldingPartText", holdingBadge.transform,
                new Vector2(18f, 0f), new Vector2(-18f, 0f),
                string.Empty, fontMedium, 15, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
            holdingBadge.SetActive(false);

            // === 2. CRISP CENTER CROSSHAIR DOT + 1-LINE FROSTED INTERACT PROMPT + TOP TOAST ===
            GameObject crosshairObj = CreateCleanSurface(
                "Crosshair", canvasObj.transform, CleanSurfaceKind.CrosshairDot,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-4.5f, -4.5f), new Vector2(4.5f, 4.5f));
            Image crosshairImg = crosshairObj.GetComponent<Image>();

            // Bottom-edge auto-sizing Interact Prompt pill (never covers the car or the crosshair).
            // Anchor/pivot at the very bottom of the screen, ContentSizeFitter (PreferredSize) + HorizontalLayoutGroup
            // shrink-wrap the pill around the real Thai text with 18px / 7px padding, and the glass fill is lighter (alpha ~0.72).
            GameObject promptPill = new GameObject("InteractPromptPill");
            promptPill.transform.SetParent(canvasObj.transform, false);
            RectTransform promptRt = promptPill.AddComponent<RectTransform>();
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(0.5f, 0f);
            promptRt.pivot = new Vector2(0.5f, 0f);
            promptRt.anchoredPosition = new Vector2(0f, 26f);
            promptRt.sizeDelta = new Vector2(420f, 34f);

            Image promptBg = promptPill.AddComponent<Image>();
            CleanRoundedSurface promptSurface = promptPill.AddComponent<CleanRoundedSurface>();
            promptSurface.SetStyleWithColor(CleanSurfaceKind.GlassPill, new Color(1f, 1f, 1f, 0.80f));
            promptBg.raycastTarget = false;

            HorizontalLayoutGroup promptLayout = promptPill.AddComponent<HorizontalLayoutGroup>();
            promptLayout.padding = new RectOffset(18, 18, 7, 7);
            promptLayout.childAlignment = TextAnchor.MiddleCenter;
            promptLayout.childControlWidth = true;
            promptLayout.childControlHeight = true;
            promptLayout.childForceExpandWidth = false;
            promptLayout.childForceExpandHeight = false;

            ContentSizeFitter promptFitter = promptPill.AddComponent<ContentSizeFitter>();
            promptFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            promptFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject promptTextObj = new GameObject("InteractPromptText");
            promptTextObj.transform.SetParent(promptPill.transform, false);
            Text promptTxt = promptTextObj.AddComponent<Text>();
            promptTxt.font = fontMedium;
            promptTxt.fontSize = 14;
            promptTxt.alignment = TextAnchor.MiddleCenter;
            promptTxt.color = CleanUITheme.TextPrimary;
            promptTxt.text = string.Empty;
            promptTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            promptTxt.verticalOverflow = VerticalWrapMode.Overflow;
            promptTxt.raycastTarget = false;

            LayoutElement promptTextLayout = promptTextObj.AddComponent<LayoutElement>();
            promptTextLayout.preferredHeight = 20f;
            promptTextLayout.flexibleWidth = 0f;

            promptPill.SetActive(false);

            GameObject toastPill = CreateCleanSurface(
                "ToastPill", canvasObj.transform, CleanSurfaceKind.GlassPill,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-280f, -62f), new Vector2(280f, -24f));
            Text toastTxt = CreateText(
                "ToastText", toastPill.transform,
                new Vector2(20f, 0f), new Vector2(-20f, 0f),
                string.Empty, fontMedium, 15, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            toastPill.SetActive(false);

            diegeticHud.ConfigureReferences(
                controller, modeSurface, modeDotImg, modeBadgeTxt,
                holdingBadge, holdingTxt,
                crosshairImg, promptPill, promptTxt,
                toastPill, toastTxt);

            // === 3. WIRING OVERLAY (Hidden until [T] pressed) ===
            BuildCleanWiringPanel(canvasObj.transform, wiringHud, controller, fontRegular, fontSemiBold);

            // === 4. MODERN CLEAN WORKSHOP COMPUTER APP (Hidden until [E] at 3D PC Desk) ===
            BuildWorkshopComputerTerminalModal(canvasObj.transform, computerTerminal, controller, catalog, fontRegular, fontMedium, fontSemiBold, fontBold, career, careerLedgerUi, stickerPrinter);

            // === 5. CLEAN PAUSE MENU WITH DIM BACKDROP (Hidden until [Esc] pressed) ===
            BuildPauseMenuModal(canvasObj.transform, pauseMenu, controller, computerTerminal, fontSemiBold, fontBold);

            // === 6. CONTRACT RESULT & DISPUTE MODALS (Hidden until a PC Client Job finishes) ===
            BuildContractResultModal(canvasObj.transform, contractResultUi, controller, fontRegular, fontSemiBold, fontBold, passSprite, failSprite);
            BuildDisputeModal(canvasObj.transform, disputeModalUi, controller, fontRegular, fontSemiBold, fontBold, failSprite, heatSprite);
            BuildCallbackPhoneModal(canvasObj.transform, callbackPhoneUi, callbackManager, controller, simulation, fontRegular, fontSemiBold, fontBold, phoneSprite, phoneMissedSprite);
            BuildCatPanelModal(canvasObj.transform, catPanelUi, catCare, controller, fontRegular, fontSemiBold, fontBold);
            BuildRouteEventBanner(canvasObj.transform, routeEventBannerUi, routeEvents, fontRegular, fontSemiBold, fontBold);
            BuildCareerEndingModal(canvasObj.transform, careerEndingUi, career, controller, fontRegular, fontSemiBold, fontBold);
        }

        private static void BuildWorkshopComputerTerminalModal(
            Transform root,
            WorkshopComputerTerminalUI terminalUi,
            WorkshopController controller,
            PartCatalogSO catalog,
            Font fontRegular,
            Font fontMedium,
            Font fontSemiBold,
            Font fontBold,
            CareerProgressManager career,
            CareerLedgerUI ledgerUi,
            StickerPrinter stickerPrinter = null)
        {
            // Full-screen dim backdrop container
            GameObject modalBackdrop = CreateBackdropDim("WorkshopPC_TerminalModal", root);

            // Modern Dark Frosted Desktop App Window (1080 x 720)
            GameObject window = CreateCleanSurface(
                "PC_Window", modalBackdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-540f, -360f), new Vector2(540f, 360f));

            // Header Bar (height 68px, clean spacing + hairline divider)
            GameObject dotObj = CreateCleanSurface(
                "PC_HeaderDot", window.transform, CleanSurfaceKind.StatusDot,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -40f), new Vector2(38f, -30f));
            dotObj.GetComponent<Image>().color = CleanUITheme.AmberPrimary;

            CreateAnchoredText(
                "PC_Title", window.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(158f, -35f), new Vector2(220f, 36f),
                "คอมพิวเตอร์โรงรถ", fontBold, 21, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            // Balance & Reputation Clean Pills in Header
            GameObject moneyPill = CreateCleanSurface(
                "PC_MoneyPill", window.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-468f, -53f), new Vector2(-282f, -17f));
            Text moneyTxt = CreateText("PC_MoneyText", moneyPill.transform, new Vector2(14f, 0f), new Vector2(-14f, 0f), "เงินคงเหลือ ฿500", fontSemiBold, 15, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);

            GameObject repPill = CreateCleanSurface(
                "PC_RepPill", window.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-272f, -53f), new Vector2(-150f, -17f));
            Text repTxt = CreateText("PC_RepText", repPill.transform, new Vector2(10f, 0f), new Vector2(-10f, 0f), "ชื่อเสียง 50", fontMedium, 14, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);

            Button closeBtn = CreateCleanButton(
                "PC_CloseBtn", window.transform, CleanSurfaceKind.ButtonDanger,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-82f, -35f), new Vector2(114f, 38f),
                "ปิด [Esc]", fontSemiBold, 14, CleanUITheme.TextPrimary, out _);

            CreateHairlineDivider("PC_HeaderDivider", window.transform, new Vector2(24f, -70f), new Vector2(-24f, -69f));

            // 2 Clear Primary Navigation Tabs (สั่งซื้ออะไหล่ | รับงานลูกค้า) + Active Job status
            Button orderMainTab = CreateCleanButton(
                "Tab_OrderParts", window.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(124f, -104f), new Vector2(196f, 40f),
                "สั่งซื้ออะไหล่", fontSemiBold, 15, CleanUITheme.TextOnAmber, out Text orderMainLbl);

            Button jobsMainTab = CreateCleanButton(
                "Tab_ClientJobs", window.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(332f, -104f), new Vector2(196f, 40f),
                "รับงานลูกค้า (9)", fontSemiBold, 15, CleanUITheme.TextPrimary, out Text jobsMainLbl);

            Text activeJobBar = CreateAnchoredText(
                "PC_ActiveJobBar", window.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-318f, -104f), new Vector2(580f, 32f),
                "งานปัจจุบัน: ยังไม่ได้รับงาน", fontRegular, 13, TextAnchor.MiddleRight, CleanUITheme.TextSecondary);

            // 3rd Primary Navigation Tab: ปริ้นสติ๊กเกอร์ปลอม (counterfeit spec stickers)
            Button stickerMainTab = CreateCleanButton(
                "Tab_FakeStickers", window.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(540f, -104f), new Vector2(196f, 40f),
                "ปริ้นสติ๊กเกอร์ปลอม", fontSemiBold, 15, CleanUITheme.TextPrimary, out Text stickerMainLbl);

            // 5th Primary Navigation Tab: สมุดบัญชีอู่ (career ledger, read-only status page)
            Button ledgerMainTab = CreateCleanButton(
                "Tab_CareerLedger", window.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(748f, -104f), new Vector2(170f, 40f),
                "สมุดบัญชีอู่", fontSemiBold, 15, CleanUITheme.TextPrimary, out Text ledgerMainLbl);

            // Shop Sub-Filter Bar (visible under สั่งซื้ออะไหล่)
            GameObject subBar = new GameObject("ShopSubBar");
            subBar.transform.SetParent(window.transform, false);
            RectTransform sbRt = subBar.AddComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 1f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.offsetMin = new Vector2(26f, -166f);
            sbRt.offsetMax = new Vector2(-26f, -132f);

            Button hwSubBtn = CreateCleanButton(
                "SubTab_Hardware", subBar.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(96f, 0f), new Vector2(192f, 32f),
                "ร้านมาตรฐาน (ของแท้)", fontSemiBold, 13, CleanUITheme.TextOnAmber, out Text hwSubLbl);

            Button bmSubBtn = CreateCleanButton(
                "SubTab_BlackMarket", subBar.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(302f, 0f), new Vector2(204f, 32f),
                "ตลาดมืด (ลด 40–60%)", fontSemiBold, 13, CleanUITheme.TextPrimary, out Text bmSubLbl);

            Button refreshBtn = CreateCleanButton(
                "Btn_RefreshDeals", subBar.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-74f, 0f), new Vector2(148f, 32f),
                "สุ่มสินค้าใหม่", fontSemiBold, 13, CleanUITheme.TextPrimary, out _);
            refreshBtn.gameObject.SetActive(false);

            // === TAB VIEW 1: 2-Column x 9-Row Spacious Parts Order Grid ===
            GameObject partsGrid = new GameObject("PartsOrderGrid");
            partsGrid.transform.SetParent(window.transform, false);
            RectTransform pgRt = partsGrid.AddComponent<RectTransform>();
            pgRt.anchorMin = Vector2.zero;
            pgRt.anchorMax = Vector2.one;
            pgRt.offsetMin = new Vector2(26f, 22f);
            pgRt.offsetMax = new Vector2(-26f, -178f);

            List<GameObject> pRows = new List<GameObject>();
            List<Image> pIcons = new List<Image>();
            List<Text> pNames = new List<Text>();
            List<Text> pMetas = new List<Text>();
            List<Button> pBtns = new List<Button>();
            List<Text> pBtnLabels = new List<Text>();

            int totalSlots = Mathf.Max(24, catalog != null ? catalog.Count : 24);
            int rowsPerColumn = 8;
            int columnCount = Mathf.Max(1, Mathf.CeilToInt(totalSlots / (float)rowsPerColumn));
            float colWidth = columnCount <= 2 ? 504f : 330f;
            float rowHeight = 48f;
            float rowGap = 6f;
            float columnGap = 14f;

            for (int i = 0; i < totalSlots; i++)
            {
                int col = i / rowsPerColumn;
                int row = i % rowsPerColumn;
                float xMin = col * (colWidth + columnGap);
                float yTop = -row * (rowHeight + rowGap);

                GameObject card = CreateCleanSurface(
                    $"PartOrderRow_{i}", partsGrid.transform, CleanSurfaceKind.GlassCard,
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(xMin, yTop - rowHeight), new Vector2(xMin + colWidth, yTop));

                float nameCenterX = columnCount <= 2 ? 182f : 136f;
                float nameWidth = columnCount <= 2 ? 256f : 132f;
                float btnCenterOffset = columnCount <= 2 ? -72f : -60f;
                float btnWidth = columnCount <= 2 ? 120f : 100f;

                Image icon = CreateIcon("Icon", card.transform, new Vector2(24f, 0f), new Vector2(28f, 28f), null);
                Text nameTxt = CreateAnchoredText("Name", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(nameCenterX, -15f), new Vector2(nameWidth, 22f), "อะไหล่", fontSemiBold, 13, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
                Text metaTxt = CreateAnchoredText("Meta", card.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(nameCenterX, 13f), new Vector2(nameWidth, 18f), "บนชั้นวาง: 0 ชิ้น", fontRegular, 11, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

                Button orderBtn = CreateCleanButton(
                    "OrderBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(btnCenterOffset, 0f), new Vector2(btnWidth, 32f),
                    "สั่งซื้อ", fontBold, 12, CleanUITheme.TextOnAmber, out Text btnLbl);

                pRows.Add(card);
                pIcons.Add(icon);
                pNames.Add(nameTxt);
                pMetas.Add(metaTxt);
                pBtns.Add(orderBtn);
                pBtnLabels.Add(btnLbl);
            }

            // === TAB VIEW 2: 6 SPACIOUS CLIENT JOB CARDS ===
            GameObject jobsList = new GameObject("ClientJobsList");
            jobsList.transform.SetParent(window.transform, false);
            RectTransform jlRt = jobsList.AddComponent<RectTransform>();
            jlRt.anchorMin = Vector2.zero;
            jlRt.anchorMax = Vector2.one;
            jlRt.offsetMin = new Vector2(26f, 24f);
            jlRt.offsetMax = new Vector2(-26f, -144f);

            List<GameObject> jRows = new List<GameObject>();
            List<Text> jTitles = new List<Text>();
            List<Text> jDetails = new List<Text>();
            List<Button> jBtns = new List<Button>();
            List<Text> jBtnLabels = new List<Text>();

            for (int i = 0; i < 9; i++)
            {
                float yTop = -i * 60f;
                GameObject card = CreateCleanSurface(
                    $"ClientJobRow_{i}", jobsList.transform, CleanSurfaceKind.GlassCard,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, yTop - 54f), new Vector2(0f, yTop));

                Text title = CreateAnchoredText("Title", card.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-78f, -17f), new Vector2(-204f, 22f), "งานลูกค้า", fontSemiBold, 14, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
                Text detail = CreateAnchoredText("Detail", card.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-78f, 16f), new Vector2(-204f, 20f), "รายละเอียดงาน", fontRegular, 12, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

                Button actBtn = CreateCleanButton(
                    "JobActionBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-84f, 0f), new Vector2(128f, 32f),
                    "รับงาน", fontBold, 13, CleanUITheme.TextOnAmber, out Text actLbl);

                jRows.Add(card);
                jTitles.Add(title);
                jDetails.Add(detail);
                jBtns.Add(actBtn);
                jBtnLabels.Add(actLbl);
            }

            jobsList.SetActive(false);

            // === TAB VIEW 3: FAKE SPEC STICKER PRINTING (2 GRADES) ===
            GameObject stickerPanel = new GameObject("FakeStickerPanel");
            stickerPanel.transform.SetParent(window.transform, false);
            RectTransform spRt = stickerPanel.AddComponent<RectTransform>();
            spRt.anchorMin = Vector2.zero;
            spRt.anchorMax = Vector2.one;
            spRt.offsetMin = new Vector2(26f, 24f);
            spRt.offsetMax = new Vector2(-26f, -150f);

            CreateAnchoredText(
                "StickerHint", stickerPanel.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(470f, -14f), new Vector2(940f, 26f),
                "เลือกเกรดสติ๊กเกอร์ → สั่งปริ้น → เดินไปหยิบที่ถาดหน้าเครื่องปริ้น แล้วลากไปกด [Z] แปะทับชิ้นส่วน",
                fontRegular, 13, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            List<GameObject> sRows = new List<GameObject>();
            List<Text> sNames = new List<Text>();
            List<Text> sMetas = new List<Text>();
            List<Button> sBtns = new List<Button>();
            List<Text> sBtnLabels = new List<Text>();

            for (int i = 0; i < 2; i++)
            {
                float yTop = -40f - i * 178f;
                GameObject card = CreateCleanSurface(
                    $"FakeStickerRow_{i}", stickerPanel.transform, CleanSurfaceKind.GlassCard,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, yTop - 160f), new Vector2(0f, yTop));

                Text sName = CreateAnchoredText(
                    "StickerName", card.transform,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(470f, -34f), new Vector2(-260f, 30f),
                    "สติ๊กเกอร์ปลอม", fontSemiBold, 19, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

                Text sMeta = CreateAnchoredText(
                    "StickerMeta", card.transform,
                    new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(470f, 44f), new Vector2(-260f, 62f),
                    "รายละเอียดเกรดสติ๊กเกอร์", fontRegular, 14, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

                Button sBtn = CreateCleanButton(
                    "StickerPrintBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-118f, 0f), new Vector2(200f, 48f),
                    "สั่งปริ้นสติ๊กเกอร์", fontBold, 15, CleanUITheme.TextOnAmber, out Text sBtnLbl);

                sRows.Add(card);
                sNames.Add(sName);
                sMetas.Add(sMeta);
                sBtns.Add(sBtn);
                sBtnLabels.Add(sBtnLbl);
            }

            stickerPanel.SetActive(false);

            // === TAB VIEW 5: สมุดบัญชีอู่ (career ledger) ===
            GameObject ledgerPanel = new GameObject("CareerLedgerPanel");
            ledgerPanel.transform.SetParent(window.transform, false);
            RectTransform lpRt = ledgerPanel.AddComponent<RectTransform>();
            lpRt.anchorMin = Vector2.zero;
            lpRt.anchorMax = Vector2.one;
            lpRt.offsetMin = new Vector2(26f, 24f);
            lpRt.offsetMax = new Vector2(-26f, -150f);

            Text ledgerDay = CreateAnchoredText("LedgerDay", ledgerPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(470f, -16f), new Vector2(940f, 28f), "วันที่ 1/30 ของรอบอาชีพ", fontBold, 18, TextAnchor.MiddleLeft, CleanUITheme.TextAmber);
            Text ledgerScore = CreateAnchoredText("LedgerScore", ledgerPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(470f, -48f), new Vector2(940f, 24f), string.Empty, fontSemiBold, 15, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
            Text ledgerGrade = CreateAnchoredText("LedgerGrade", ledgerPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(470f, -76f), new Vector2(940f, 22f), string.Empty, fontRegular, 13, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);
            Text ledgerGoals = CreateAnchoredText("LedgerGoals", ledgerPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(470f, -104f), new Vector2(940f, 150f), string.Empty, fontRegular, 14, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);
            Text ledgerCounters = CreateAnchoredText("LedgerCounters", ledgerPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(470f, -270f), new Vector2(940f, 110f), string.Empty, fontRegular, 13, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
            ledgerPanel.SetActive(false);

            modalBackdrop.SetActive(false);

            terminalUi.ConfigureReferences(
                controller, modalBackdrop, moneyTxt, repTxt, activeJobBar,
                orderMainTab, orderMainLbl, jobsMainTab, jobsMainLbl,
                subBar, hwSubBtn, hwSubLbl, bmSubBtn, bmSubLbl, refreshBtn, closeBtn,
                partsGrid, jobsList,
                pRows, pIcons, pNames, pMetas, pBtns, pBtnLabels,
                jRows, jTitles, jDetails, jBtns, jBtnLabels,
                stickerPrinter, stickerMainTab, stickerMainLbl, stickerPanel,
                sRows, sNames, sMetas, sBtns, sBtnLabels);

            terminalUi.RegisterLedgerTab(ledgerMainTab, ledgerMainLbl, ledgerPanel, ledgerUi);
            if (ledgerUi != null)
            {
                ledgerUi.ConfigureReferences(career, ledgerPanel, ledgerDay, ledgerScore, ledgerGrade, ledgerGoals, ledgerCounters);
            }
        }

        /// <summary>Day-30 ending card (§5): 720x520 with the two closing buttons.</summary>
        private static void BuildCareerEndingModal(
            Transform root,
            CareerEndingUI endingUi,
            CareerProgressManager career,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            GameObject backdrop = CreateBackdropDim("CareerEnding_Panel", root);
            GameObject card = CreateCleanSurface("CareerEnding_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -260f), new Vector2(360f, 260f));

            Text grade = CreateAnchoredText("EndingGrade", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(640f, 54f), "อันดับ S", fontBold, 40, TextAnchor.MiddleCenter, CleanUITheme.SuccessEmerald);
            Text endingLine = CreateAnchoredText("EndingLine", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(640f, 46f), string.Empty, fontRegular, 15, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);
            Text rows = CreateAnchoredText("EndingRows", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(360f, -150f), new Vector2(320f, 170f), string.Empty, fontRegular, 14, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
            Text score = CreateAnchoredText("EndingScore", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(380f, -150f), new Vector2(300f, 60f), string.Empty, fontSemiBold, 15, TextAnchor.UpperLeft, CleanUITheme.TextAmber);
            Text lies = CreateAnchoredText("EndingLies", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(380f, -214f), new Vector2(320f, 40f), string.Empty, fontRegular, 13, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
            Text reward = CreateAnchoredText("EndingReward", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(380f, -260f), new Vector2(320f, 26f), string.Empty, fontSemiBold, 14, TextAnchor.UpperLeft, CleanUITheme.TextAmber);

            Button restart = CreateCleanButton("EndingRestartBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 34f), new Vector2(270f, 48f),
                "เริ่มรอบใหม่", fontBold, 16, CleanUITheme.TextOnAmber, out _);
            Button endless = CreateCleanButton("EndingEndlessBtn", card.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(160f, 34f), new Vector2(280f, 48f),
                "เล่นต่อไม่มีวันจบ", fontSemiBold, 15, CleanUITheme.TextPrimary, out _);

            backdrop.SetActive(false);

            endingUi.ConfigureReferences(career, controller, backdrop, grade, endingLine, rows, score, lies, reward, restart, endless);
        }

        private static void BuildPauseMenuModal(
            Transform root,
            PauseMenuUI pauseMenu,
            WorkshopController controller,
            WorkshopComputerTerminalUI computerTerminal,
            Font fontSemiBold,
            Font fontBold)
        {
            GameObject modalBackdrop = CreateBackdropDim("PauseMenu_Modal", root);

            GameObject card = CreateCleanSurface(
                "Pause_Card", modalBackdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-194f, -272f), new Vector2(194f, 272f));

            CreateAnchoredText(
                "PauseTitle", card.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -38f), new Vector2(320f, 36f),
                "หยุดชั่วคราว", fontBold, 24, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);

            CreateHairlineDivider("PauseDivider", card.transform, new Vector2(32f, -68f), new Vector2(-32f, -67f));

            Button resumeBtn = CreateCleanButton("Pause_ResumeBtn", card.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(316f, 46f), "เล่นต่อ", fontBold, 17, CleanUITheme.TextOnAmber, out _);
            Button starterBtn = CreateCleanButton("Pause_StarterCarBtn", card.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(316f, 42f), "เสกรถเริ่มต้น", fontSemiBold, 15, CleanUITheme.TextPrimary, out _);
            Button clearBtn = CreateCleanButton("Pause_ClearBtn", card.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(316f, 42f), "ล้างลานประกอบ", fontSemiBold, 15, CleanUITheme.TextPrimary, out _);
            Button menuBtn = CreateCleanButton("Pause_MainMenuBtn", card.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -258f), new Vector2(316f, 42f), "กลับหน้าหลัก", fontSemiBold, 15, CleanUITheme.TextPrimary, out _);

            CreateHairlineDivider("PauseAudioDivider", card.transform, new Vector2(32f, -294f), new Vector2(-32f, -293f));

            // Clean Minimal Thai Music Volume & Mute Controls (Prompt Font)
            GameObject musicCard = CreateCleanSurface(
                "Pause_MusicControlCard", card.transform, CleanSurfaceKind.GlassCard,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -444f), new Vector2(-36f, -308f));

            Text volumeLabel = CreateAnchoredText(
                "MusicVolumeLabel", musicCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -24f), new Vector2(-32f, 24f),
                "ระดับเสียงเพลง  40%", fontSemiBold, 14, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            Slider volumeSlider = CreateCleanSlider(
                "MusicVolumeSlider", musicCard.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(18f, -72f), new Vector2(-18f, -48f),
                MusicManager.DefaultVolume);

            Button musicMuteBtn = CreateCleanButton(
                "Pause_MusicMuteBtn", musicCard.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 32f), new Vector2(280f, 36f),
                "ปิดเสียงเพลง", fontSemiBold, 14, CleanUITheme.TextPrimary, out Text musicMuteLbl);

            Button quitBtn = CreateCleanButton("Pause_QuitBtn", card.transform, CleanSurfaceKind.ButtonDanger, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -492f), new Vector2(316f, 44f), "ออกจากเกม", fontSemiBold, 16, CleanUITheme.TextPrimary, out _);

            modalBackdrop.SetActive(false);
            pauseMenu.ConfigureReferences(controller, computerTerminal, modalBackdrop, resumeBtn, starterBtn, clearBtn, menuBtn, quitBtn, "MainMenu");
            pauseMenu.ConfigureMusicControls(volumeSlider, volumeLabel, musicMuteBtn, musicMuteLbl);
        }

        private static void BuildCleanWiringPanel(Transform root, WiringHUD wiringHud, WorkshopController controller, Font fontRegular, Font fontSemiBold)
        {
            GameObject panel = CreateCleanSurface(
                "WiringHUD_Panel", root, CleanSurfaceKind.GlassPanel,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-426f, -520f), new Vector2(-24f, -24f));

            Text header = CreateAnchoredText("Header", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(356f, 34f), "ขั้นที่ 1: คลิกเบาะคนขับ หรือ สวิตช์ควบคุม", fontSemiBold, 14, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);
            Text bindTxt = CreateAnchoredText("Binding", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(356f, 24f), "สัญญาณ [Q/E/ลูกกลิ้ง]: คันเร่ง", fontRegular, 13, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            List<Button> bindBtns = new List<Button>();
            List<Image> bindBgs = new List<Image>();
            for (int i = 0; i < InputBindings.All.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float bx = -116f + col * 116f;
                float by = -102f - row * 36f;
                bool isFirst = i == 0;
                Button b = CreateCleanButton(
                    $"Bind_{InputBindings.All[i]}", panel.transform,
                    isFirst ? CleanSurfaceKind.ButtonPrimary : CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(bx, by), new Vector2(108f, 30f),
                    CleanUITheme.LocalizeBindingName(InputBindings.All[i]),
                    fontSemiBold, 12, isFirst ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary, out _);
                bindBtns.Add(b);
                bindBgs.Add(b.GetComponent<Image>());
            }

            Button clearSrcBtn = CreateCleanButton("ClearSource", panel.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-88f, -228f), new Vector2(166f, 36f), "ล้างจุดต้นทาง", fontSemiBold, 13, CleanUITheme.TextPrimary, out _);
            Button exitBtn = CreateCleanButton("ExitWire", panel.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(88f, -228f), new Vector2(166f, 36f), "เสร็จสิ้น [C]", fontSemiBold, 13, CleanUITheme.TextOnAmber, out _);

            CreateHairlineDivider("WireDivider", panel.transform, new Vector2(20f, -258f), new Vector2(-20f, -257f));
            Text wireList = CreateText("WireList", panel.transform, new Vector2(22f, 18f), new Vector2(-22f, -268f), "ยังไม่มีสายควบคุมที่เชื่อมต่อ", fontRegular, 13, TextAnchor.UpperLeft, CleanUITheme.TextSecondary);
            panel.SetActive(false);

            wiringHud.ConfigureReferences(controller, panel, header, bindTxt, wireList, clearSrcBtn, exitBtn, bindBtns, bindBgs);
        }

        /// <summary>Cat + cushion next to the computer desk, interactable with [E] (§A5).</summary>
        private static void BuildWorkshopCatCompanion(Transform parent, Dictionary<string, Material> materials, out CatCompanion companion)
        {
            GameObject root = new GameObject("WorkshopCat_Cushion");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-3.1f, 0f, -9.0f);
            root.transform.rotation = Quaternion.Euler(0f, 38f, 0f);

            CreateEnvFbxProp("CatCushion", root.transform, "SM_CatCushion.fbx",
                new Vector3(-3.1f, 0.005f, -9.0f), 38f, 0.105f, materials,
                materials.ContainsKey("MeshRetroBeige") ? materials["MeshRetroBeige"] : materials["MeshWoodPlank"],
                addSolidCollider: false);

            CreateEnvFbxProp("CatModel", root.transform, "SM_Cat.fbx",
                new Vector3(-3.1f, 0.105f, -9.0f), -142f, 0.30f, materials,
                materials.ContainsKey("MeshIndustrialYellow") ? materials["MeshIndustrialYellow"] : materials["MeshSteelGray"],
                addSolidCollider: false);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.18f, 0f);
            col.size = new Vector3(0.75f, 0.36f, 0.75f);

            companion = root.AddComponent<CatCompanion>();
        }

        private static void WireWorkshopCat(CatCompanion companion, CatCareManager catCare, WorkshopController controller)
        {
            if (companion == null || catCare == null)
            {
                return;
            }

            Transform cushion = companion.transform.Find("CatCushion");
            Transform visual = companion.transform.Find("CatModel");
            companion.ConfigureReferences(catCare, controller, visual, cushion, null);
        }

        /// <summary>Cat panel card (§A7): three stat bars, four shop rows, play/ride/close buttons.</summary>
        private static void BuildCatPanelModal(
            Transform root,
            CatPanelUI catPanelUi,
            CatCareManager catCare,
            WorkshopController controller,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            GameObject backdrop = CreateBackdropDim("CatPanel_Panel", root);
            GameObject card = CreateCleanSurface("Cat_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-320f, -240f), new Vector2(320f, 240f));

            Text title = CreateAnchoredText("CatTitle", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(560f, 32f), "แมวอู่: ส้ม", fontBold, 22, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text sickBadge = CreateAnchoredText("CatSickBadge", card.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-70f, -30f), new Vector2(120f, 24f), "ป่วย", fontSemiBold, 14, TextAnchor.MiddleCenter, CleanUITheme.TextDanger);
            Text money = CreateAnchoredText("CatMoney", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(180f, -30f), new Vector2(200f, 24f), string.Empty, fontRegular, 13, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);

            // three stat bars
            Image healthFill = CreateTimerBar(card.transform, "CatHealthFill", new Vector2(0f, 0f), new Vector2(0f, 0f));
            Image fatnessFill = CreateTimerBar(card.transform, "CatFatnessFill", new Vector2(0f, 0f), new Vector2(0f, 0f));
            Image moodFill = CreateTimerBar(card.transform, "CatMoodFill", new Vector2(0f, 0f), new Vector2(0f, 0f));

            Text healthLabel = CreateBarRow(card.transform, "CatHealthRow", "สุขภาพ", 108f, fontRegular, healthFill, CleanUITheme.SuccessEmerald, out Text healthValue);
            Text fatnessLabel = CreateBarRow(card.transform, "CatFatnessRow", "ความอ้วน", 146f, fontRegular, fatnessFill, CleanUITheme.AmberPrimary, out Text fatnessValue);
            Text moodLabel = CreateBarRow(card.transform, "CatMoodRow", "อารมณ์", 184f, fontRegular, moodFill, new Color(0.45f, 0.72f, 0.95f), out Text moodValue);
            healthLabel.text = "สุขภาพ";
            fatnessLabel.text = "ความอ้วน";
            moodLabel.text = "อารมณ์";

            Text fatnessLevel = CreateAnchoredText("CatFatnessLevel", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -210f), new Vector2(560f, 22f), string.Empty, fontSemiBold, 14, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);
            Text hint = CreateAnchoredText("CatHint", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -234f), new Vector2(560f, 20f), string.Empty, fontRegular, 12, TextAnchor.MiddleCenter, CleanUITheme.TextMuted);

            // shop rows
            Button[] buyButtons = new Button[4];
            Text[] buyLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = -262f - i * 40f;
                buyButtons[i] = CreateCleanButton($"CatBuyBtn_{i}", card.transform, CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(560f, 36f),
                    string.Empty, fontRegular, 13, CleanUITheme.TextPrimary, out Text label);
                label.alignment = TextAnchor.MiddleLeft;
                buyLabels[i] = label;
            }

            Button playBtn = CreateCleanButton("CatPlayBtn", card.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 62f), new Vector2(170f, 40f),
                "เล่นกับแมว", fontBold, 14, CleanUITheme.TextOnAmber, out _);
            Button ridesBtn = CreateCleanButton("CatRidesBtn", card.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(40f, 62f), new Vector2(220f, 40f),
                string.Empty, fontRegular, 13, CleanUITheme.TextPrimary, out Text ridesLabel);

            Text rank = CreateAnchoredText("CatRank", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(560f, 22f), string.Empty, fontRegular, 12, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);

            Button closeBtn = CreateCleanButton("CatCloseBtn", card.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, 62f), new Vector2(90f, 40f),
                "ปิด", fontSemiBold, 14, CleanUITheme.TextPrimary, out _);

            backdrop.SetActive(false);

            catPanelUi.ConfigureReferences(
                catCare, controller, backdrop, title, sickBadge, fatnessLevel, hint, rank, money,
                healthFill, fatnessFill, moodFill, healthValue, fatnessValue, moodValue,
                buyButtons, buyLabels, playBtn, ridesBtn, ridesLabel, closeBtn);
        }

        private static Text CreateBarRow(
            Transform parent, string name, string label, float yFromTop, Font font,
            Image fill, Color fillColor, out Text valueText)
        {
            Text labelText = CreateAnchoredText($"{name}_Label", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-200f, -yFromTop), new Vector2(120f, 22f), label, font, 13, TextAnchor.MiddleLeft, CleanUITheme.TextPrimary);

            RectTransform rect = fill.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(10f, -yFromTop);
            rect.sizeDelta = new Vector2(300f, 10f);
            fill.color = fillColor;
            fill.fillAmount = 1f;

            valueText = CreateAnchoredText($"{name}_Value", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(170f, -yFromTop), new Vector2(60f, 22f), "0", font, 13, TextAnchor.MiddleRight, CleanUITheme.TextPrimary);

            return labelText;
        }

        /// <summary>3 s event banner + the 5 s choice card (§B3). Never opens a modal.</summary>
        private static void BuildRouteEventBanner(
            Transform root,
            RouteEventBannerUI bannerUi,
            RouteEventDirector director,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold)
        {
            GameObject banner = CreateCleanSurface("RouteEventBanner", root, CleanSurfaceKind.GlassPill,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-320f, -84f), new Vector2(320f, -24f));
            Text bannerTitle = CreateAnchoredText("BannerTitle", banner.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(600f, 28f), string.Empty, fontBold, 19, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text bannerSub = CreateAnchoredText("BannerSub", banner.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(600f, 20f), string.Empty, fontRegular, 12, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            banner.SetActive(false);

            GameObject choice = CreateCleanSurface("RouteEventChoiceCard", root, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -170f), new Vector2(300f, 170f));
            Text choiceTitle = CreateAnchoredText("ChoiceTitle", choice.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -28f), new Vector2(560f, 30f), string.Empty, fontBold, 20, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text choicePrompt = CreateAnchoredText("ChoicePrompt", choice.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(560f, 22f), string.Empty, fontRegular, 13, TextAnchor.MiddleCenter, CleanUITheme.TextPrimary);

            Button[] buttons = new Button[3];
            Text[] labels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y = -100f - i * 54f;
                buttons[i] = CreateCleanButton($"RouteChoiceBtn_{i}", choice.transform, CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(540f, 46f),
                    string.Empty, fontSemiBold, 14, CleanUITheme.TextPrimary, out Text label);
                labels[i] = label;
            }

            Image timerFill = CreateTimerBar(choice.transform, "RouteChoiceTimer", new Vector2(0f, 14f), new Vector2(520f, 6f));
            choice.SetActive(false);

            bannerUi.ConfigureReferences(director, banner, bannerTitle, bannerSub, choice, choiceTitle, choicePrompt, buttons, labels, timerFill);
        }

        private static void BuildCallbackPhoneModal(
            Transform root,
            CallbackPhoneUI phoneUi,
            CallbackComplaintManager manager,
            WorkshopController controller,
            SimulationManager simulation,
            Font fontRegular,
            Font fontSemiBold,
            Font fontBold,
            Sprite phoneSprite,
            Sprite phoneMissedSprite)
        {
            GameObject backdrop = CreateBackdropDim("CallbackPhone_Panel", root);
            GameObject card = CreateCleanSurface("Callback_Card", backdrop.transform, CleanSurfaceKind.GlassPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-320f, -210f), new Vector2(320f, 210f));

            // ---------- RING PHASE ----------
            GameObject ringPhase = CreatePhaseRoot("RingPhase", card.transform);
            Text ringHeader = CreateAnchoredText("RingHeader", ringPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(580f, 34f), "สายเข้าจาก ลูกค้า", fontBold, 22, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text ringSub = CreateAnchoredText("RingSub", ringPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(580f, 24f), "ลูกค้าโทรกลับมาหลังส่งงาน", fontRegular, 14, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            Image phoneIcon = CreateAnchoredIcon("PhoneIcon", ringPhase.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 74f), new Vector2(96f, 96f), phoneSprite).GetComponent<Image>();
            Image ringFill = CreateTimerBar(ringPhase.transform, "RingTimerFill", new Vector2(0f, 64f), new Vector2(520f, 8f));
            Text ringTimer = CreateAnchoredText("RingTimerText", ringPhase.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 88f), new Vector2(160f, 24f), "12 วิ", fontSemiBold, 14, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            Button acceptBtn = CreateCleanButton("AcceptCallBtn", ringPhase.transform, CleanSurfaceKind.ButtonPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-112f, 22f), new Vector2(200f, 50f),
                "รับสาย", fontBold, 17, CleanUITheme.TextOnAmber, out _);
            Button declineBtn = CreateCleanButton("DeclineCallBtn", ringPhase.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(112f, 22f), new Vector2(200f, 50f),
                "ไม่รับ", fontSemiBold, 16, CleanUITheme.TextPrimary, out _);

            // ---------- ANSWER PHASE ----------
            GameObject answerPhase = CreatePhaseRoot("AnswerPhase", card.transform);
            CreateAnchoredText("AnswerHeader", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -28f), new Vector2(580f, 26f), "เรื่องที่ลูกค้าฟ้อง", fontBold, 18, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text complaint = CreateAnchoredText("ComplaintText", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(580f, 92f), string.Empty, fontRegular, 15, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);
            complaint.horizontalOverflow = HorizontalWrapMode.Wrap;
            complaint.verticalOverflow = VerticalWrapMode.Truncate;
            Text contractLabel = CreateAnchoredText("ContractLabel", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(580f, 22f), string.Empty, fontRegular, 13, TextAnchor.MiddleLeft, CleanUITheme.TextSecondary);
            Text answerHint = CreateAnchoredText("AnswerHint", answerPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -176f), new Vector2(580f, 20f), "เลือกข้อที่ลูกค้าจะเชื่อที่สุด (ความเนียนถูกซ่อนไว้จนวางสาย)", fontRegular, 12, TextAnchor.MiddleLeft, CleanUITheme.TextMuted);

            Button[] answerButtons = new Button[CallbackComplaints.AnswerCount];
            Text[] answerLabels = new Text[CallbackComplaints.AnswerCount];
            for (int i = 0; i < CallbackComplaints.AnswerCount; i++)
            {
                float y = -202f - i * 60f;
                answerButtons[i] = CreateCleanButton($"AnswerBtn_{i}", answerPhase.transform, CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(580f, 54f),
                    string.Empty, fontRegular, 14, CleanUITheme.TextPrimary, out Text label);
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.rectTransform.offsetMin = new Vector2(16f, 0f);
                answerLabels[i] = label;
            }

            Image answerFill = CreateTimerBar(answerPhase.transform, "AnswerTimerFill", new Vector2(0f, 40f), new Vector2(560f, 8f));
            Text answerTimer = CreateAnchoredText("AnswerTimerText", answerPhase.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(160f, 22f), "20 วิ", fontSemiBold, 13, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);

            // ---------- RESULT PHASE ----------
            GameObject resultPhase = CreatePhaseRoot("ResultPhase", card.transform);
            Text resultTitle = CreateAnchoredText("ResultTitle", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(580f, 40f), "ลูกค้าเชื่อ", fontBold, 26, TextAnchor.MiddleCenter, CleanUITheme.SuccessEmerald);
            Text resultSmoothness = CreateAnchoredText("ResultSmoothness", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -92f), new Vector2(580f, 60f), string.Empty, fontRegular, 15, TextAnchor.MiddleCenter, CleanUITheme.TextSecondary);
            Text resultStats = CreateAnchoredText("ResultStats", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -166f), new Vector2(580f, 30f), string.Empty, fontSemiBold, 17, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Text resultSummary = CreateAnchoredText("ResultSummary", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -204f), new Vector2(560f, 56f), string.Empty, fontRegular, 15, TextAnchor.UpperCenter, CleanUITheme.TextPrimary);
            Image resultIcon = CreateAnchoredIcon("ResultStatusIcon", resultPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-306f, -40f), new Vector2(40f, 40f), phoneSprite).GetComponent<Image>();
            Button hangupBtn = CreateCleanButton("HangupBtn", resultPhase.transform, CleanSurfaceKind.ButtonSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(200f, 50f),
                "วางสาย", fontBold, 16, CleanUITheme.TextPrimary, out _);

            // ---------- COVER-UP PHASE (lie caught: pay / send the gang / stay silent) ----------
            GameObject coverUpPhase = CreatePhaseRoot("CoverUpPhase", card.transform);
            Text coverUpHeader = CreateAnchoredText("CoverUpHeader", coverUpPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(580f, 30f), "ลูกค้าจับได้! จะปิดเรื่องยังไง?", fontBold, 19, TextAnchor.MiddleCenter, CleanUITheme.TextDanger);
            Text coverUpHint = CreateAnchoredText("CoverUpHint", coverUpPhase.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -58f), new Vector2(580f, 22f), string.Empty, fontRegular, 12, TextAnchor.MiddleCenter, CleanUITheme.TextMuted);

            Button[] coverUpButtons = new Button[3];
            Text[] coverUpLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y = -96f - i * 92f;
                coverUpButtons[i] = CreateCleanButton($"CoverUpBtn_{i}", coverUpPhase.transform, CleanSurfaceKind.ButtonSecondary,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(580f, 80f),
                    string.Empty, fontRegular, 14, CleanUITheme.TextPrimary, out Text coverLabel);
                coverLabel.alignment = TextAnchor.MiddleLeft;
                coverLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                coverLabel.verticalOverflow = VerticalWrapMode.Truncate;
                coverUpLabels[i] = coverLabel;
            }
            coverUpPhase.SetActive(false);

            ringPhase.SetActive(false);
            answerPhase.SetActive(false);
            resultPhase.SetActive(false);
            backdrop.SetActive(false);

            GameObject audioObj = new GameObject("CallbackPhoneAudio");
            audioObj.transform.SetParent(card.transform, false);
            AudioSource phoneAudio = audioObj.AddComponent<AudioSource>();
            phoneAudio.playOnAwake = false;
            phoneAudio.spatialBlend = 0f;
            phoneAudio.loop = false;

            manager.ConfigureReferences(
                controller, simulation, controller.Contracts, controller.Economy, controller.Heat,
                phoneAudio,
                LoadClip("SFX_PhoneRing.wav"),
                LoadClip("SFX_PhoneHangup.wav"),
                LoadClip("SFX_CustomerSigh.wav"));

            phoneUi.ConfigureReferences(
                manager, controller, backdrop, ringPhase, answerPhase, resultPhase,
                phoneIcon, ringHeader, ringSub, ringFill, ringTimer, acceptBtn, declineBtn,
                complaint, contractLabel, answerHint, answerFill, answerTimer,
                answerButtons, answerLabels,
                resultTitle, resultSmoothness, resultStats, resultSummary, hangupBtn,
                coverUpPhase, coverUpHeader, coverUpHint, coverUpButtons, coverUpLabels,
                resultIcon, phoneSprite, phoneMissedSprite);
        }

        /// <summary>
        /// Clones a known transparent material and fades it to the requested alpha (Stage v3 P0 beam).
        /// No new shader assumptions: it reuses whatever the source material already uses.
        /// </summary>
        private static Material CreateTranslucentBeaconMaterial(Material source, float alpha)
        {
            if (source == null)
            {
                return null;
            }

            Material clone = new Material(source);
            clone.name = "Mat_BeaconBeam_Transparent";

            Color color = clone.HasProperty("_BaseColor") ? clone.GetColor("_BaseColor")
                : (clone.HasProperty("_Color") ? clone.GetColor("_Color") : Color.white);
            color.a = Mathf.Clamp01(alpha);

            if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", color);
            if (clone.HasProperty("_Color")) clone.SetColor("_Color", color);

            clone.renderQueue = 3000; // Transparent queue, drawn after opaque geometry.
            return clone;
        }

        private static GameObject CreatePhaseRoot(string name, Transform parent)
        {
            GameObject phase = new GameObject(name, typeof(RectTransform));
            phase.transform.SetParent(parent, false);
            RectTransform rect = phase.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return phase;
        }

        private static Image CreateTimerBar(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            GameObject barObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            barObj.transform.SetParent(parent, false);
            RectTransform rect = barObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image image = barObj.GetComponent<Image>();
            image.color = CleanUITheme.AmberPrimary;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
            image.raycastTarget = false;
            return image;
        }

        private static void BuildContractResultModal(Transform root, ContractResultUI resultUi, WorkshopController controller, Font fontRegular, Font fontSemiBold, Font fontBold, Sprite passSprite, Sprite failSprite)
        {
            GameObject backdrop = CreateBackdropDim("ContractResultModal_Panel", root);
            GameObject modal = CreateCleanSurface("Result_Card", backdrop.transform, CleanSurfaceKind.GlassPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-310f, -220f), new Vector2(310f, 220f));
            Image badge = CreateAnchoredIcon("Badge", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -46f), new Vector2(52f, 52f), passSprite);
            Text header = CreateAnchoredText("Header", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(26f, -46f), new Vector2(460f, 40f), "ส่งงานสำเร็จ!", fontBold, 24, TextAnchor.MiddleLeft, CleanUITheme.SuccessEmerald);
            Text summary = CreateText("Summary", modal.transform, new Vector2(28f, 122f), new Vector2(-28f, -92f), string.Empty, fontRegular, 15, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);
            Text payout = CreateAnchoredText("Payout", modal.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(520f, 28f), string.Empty, fontSemiBold, 17, TextAnchor.MiddleCenter, CleanUITheme.TextAmber);
            Button closeBtn = CreateCleanButton("CloseResultBtn", modal.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(180f, 44f), "ดำเนินการต่อ", fontBold, 16, CleanUITheme.TextOnAmber, out _);
            backdrop.SetActive(false);

            resultUi.ConfigureReferences(controller, backdrop, badge, passSprite, failSprite, header, summary, payout, closeBtn);
        }

        private static void BuildDisputeModal(Transform root, DisputeModalUI disputeUi, WorkshopController controller, Font fontRegular, Font fontSemiBold, Font fontBold, Sprite failSprite, Sprite heatSprite)
        {
            GameObject backdrop = CreateBackdropDim("DisputeModal_Panel", root);
            GameObject modal = CreateCleanSurface("Dispute_Card", backdrop.transform, CleanSurfaceKind.GlassPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-380f, -250f), new Vector2(380f, 250f));
            CreateAnchoredIcon("FailIcon", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -42f), new Vector2(44f, 44f), failSprite);
            CreateAnchoredIcon("HeatIcon", modal.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -42f), new Vector2(40f, 40f), heatSprite);
            Text header = CreateAnchoredText("Header", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(580f, 38f), "ข้อพิพาทกับลูกค้า", fontBold, 22, TextAnchor.MiddleCenter, CleanUITheme.TextDanger);
            Text summary = CreateText("Summary", modal.transform, new Vector2(30f, 236f), new Vector2(-30f, -80f), string.Empty, fontRegular, 14, TextAnchor.UpperLeft, CleanUITheme.TextPrimary);

            Button payBtn = CreateCleanButton("Choice_PayFine", modal.transform, CleanSurfaceKind.ButtonSecondary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(680f, 54f), "จ่ายค่าปรับ", fontSemiBold, 14, CleanUITheme.TextPrimary, out Text payTxt);
            Button fleeBtn = CreateCleanButton("Choice_RefuseFlee", modal.transform, CleanSurfaceKind.ButtonPrimary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 116f), new Vector2(680f, 54f), "ปฏิเสธแล้วหนี", fontBold, 14, CleanUITheme.TextOnAmber, out Text fleeTxt);
            Button gangBtn = CreateCleanButton("Choice_HireGang", modal.transform, CleanSurfaceKind.ButtonDanger, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(680f, 54f), "จ้างแก๊งทวงเงิน", fontSemiBold, 14, CleanUITheme.TextPrimary, out Text gangTxt);

            backdrop.SetActive(false);
            disputeUi.ConfigureReferences(controller, backdrop, header, summary, payBtn, payTxt, fleeBtn, fleeTxt, gangBtn, gangTxt);
        }

        private static GameObject CreateRouteSection(string name, Transform parent, int index, float zStart, float zEnd)
        {
            GameObject section = new GameObject(name);
            section.transform.SetParent(parent, false);
            section.transform.localPosition = Vector3.zero;

            SingleRouteSection marker = section.AddComponent<SingleRouteSection>();
            marker.Configure(index, zStart, zEnd, name);
            return section;
        }

        /// <summary>
        /// Timber guard rail run: a low earth berm plus posts and a top rail along one side of the single
        /// route so the player cannot cut across the meadow and skip an obstacle section.
        /// </summary>
        private static void CreateGuardRailRun(
            string name, Transform parent, float x, float zStart, float zEnd, Dictionary<string, Material> materials)
        {
            if (zEnd - zStart < 3f)
            {
                return;
            }

            float len = zEnd - zStart;
            float zMid = (zStart + zEnd) * 0.5f;

            GameObject run = new GameObject(name);
            run.transform.SetParent(parent, false);
            run.transform.position = new Vector3(x, 0f, zMid);

            CreateLocalBox($"{name}_Berm", run.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.85f, 0.64f, len), materials["TownGrass"], GameLayers.WorkshopFloor);
            CreateLocalBox($"{name}_Rail", run.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.14f, 0.14f, len), materials["TownTimber"], GameLayers.WorkshopFloor);

            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 6f));
            for (int i = 0; i <= posts; i++)
            {
                float t = i / (float)posts;
                CreateLocalBox($"{name}_Post_{i}", run.transform,
                    new Vector3(0f, 0.58f, Mathf.Lerp(-len * 0.5f + 0.3f, len * 0.5f - 0.3f, t)),
                    new Vector3(0.18f, 1.16f, 0.18f), materials["TownTimber"], GameLayers.WorkshopFloor);
            }
        }

        private static void CreateDeliveryZone(
            string zoneId, string displayName, Vector3 worldPos, Vector3 triggerSize,
            Transform parent, Dictionary<string, Material> materials, ContractManager contractManager)
        {
            GameObject zoneObj = new GameObject($"DeliveryZone_{zoneId}");
            zoneObj.transform.SetParent(parent, false);
            zoneObj.transform.position = worldPos;

            BoxCollider col = zoneObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, triggerSize.y * 0.5f, 0f);
            col.size = triggerSize;

            CreateVisualDecal("PadBorder", zoneObj.transform, new Vector3(0f, 0.015f, 0f), new Vector3(triggerSize.x, 0.02f, triggerSize.z), materials["IndustrialYellow"]);
            CreateVisualDecal("PadCenter", zoneObj.transform, new Vector3(0f, 0.022f, 0f), new Vector3(triggerSize.x - 1.2f, 0.02f, triggerSize.z - 1.2f), materials["WarningOrange"]);
            // === Stage Density v3 P0: no more giant opaque slab. A 4 m tripod lamp marks the active pad,
            // a 6 m see-through beam (alpha 0.18, no shadows) shows the way, and a glowing ground ring
            // (r = 4 m, 0.25 m thick) lights the landing spot.
            Material beaconMat = materials.ContainsKey("WeldIndicator") ? materials["WeldIndicator"] : materials["IndustrialYellow"];
            Material beamSource = materials.ContainsKey("SmokePuff") ? materials["SmokePuff"]
                : (materials.ContainsKey("WeldIndicator") ? materials["WeldIndicator"] : materials["IndustrialYellow"]);
            Material beamMat = CreateTranslucentBeaconMaterial(beamSource, 0.18f);

            GameObject beaconRoot = new GameObject("ActiveBeaconLamp");
            beaconRoot.transform.SetParent(zoneObj.transform, false);
            beaconRoot.transform.localPosition = new Vector3(0f, 0f, 0f);

            GameObject beam = CreateVisualDecal("ActiveBeaconBeam", beaconRoot.transform, new Vector3(0f, 3f, 0f), new Vector3(1.2f, 6f, 1.2f), beamMat);
            MeshRenderer beamRenderer = beam.GetComponent<MeshRenderer>();
            if (beamRenderer != null)
            {
                beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                beamRenderer.receiveShadows = false;
            }

            for (int leg = 0; leg < 3; leg++)
            {
                float angle = leg * 120f * Mathf.Deg2Rad;
                float lx = Mathf.Cos(angle) * 0.55f;
                float lz = Mathf.Sin(angle) * 0.55f;
                CreateBox($"ActiveBeaconLeg_{leg + 1}", beaconRoot.transform, new Vector3(lx, 2f, lz),
                    new Vector3(0.12f, 4f, 0.12f), materials["MeshSteelDark"], GameLayers.WorkshopFloor);
            }
            CreateBox("ActiveBeaconLampHead", beaconRoot.transform, new Vector3(0f, 4.1f, 0f),
                new Vector3(0.55f, 0.28f, 0.55f), beaconMat, GameLayers.WorkshopFloor);
            CreateVisualDecal("ActiveBeaconGroundRing", beaconRoot.transform, new Vector3(0f, 0.02f, 0f),
                new Vector3(8f, 0.02f, 8f), beaconMat);
            CreateVisualDecal("ActiveBeaconGroundRingInner", beaconRoot.transform, new Vector3(0f, 0.024f, 0f),
                new Vector3(7.5f, 0.02f, 7.5f), materials["TownRoad"]);

            GameObject beacon = beaconRoot;

            zoneObj.AddComponent<ZoneTrigger>();
            DeliveryZone dz = zoneObj.AddComponent<DeliveryZone>();
            dz.Configure(zoneId, displayName, contractManager, worldPos.y, beacon);
        }

        private static GameObject PlaceSeamlessRampZ(
            string name, Transform parent, float x, float zStart, float yStart,
            float length, float width, float thickness, float angleDeg, Material mat)
        {
            // Sink every ramp edge 1.5 cm under the flat ground/plateau so the two coplanar collider
            // faces never create a lip that snags a wheel and kicks the car into the air.
            const float SeamSink = 0.015f;

            float rad = angleDeg * Mathf.Deg2Rad;
            float sinA = Mathf.Sin(rad);
            float cosA = Mathf.Cos(rad);
            float yTopMid = yStart - SeamSink + (length * 0.5f) * sinA;
            float zTopMid = zStart + (length * 0.5f) * cosA;
            float halfT = thickness * 0.5f;
            Vector3 center = new Vector3(x, yTopMid - cosA * halfT, zTopMid + sinA * halfT);

            GameObject ramp = CreateBox(name, parent, center, new Vector3(width, thickness, length), mat, GameLayers.WorkshopFloor);
            ramp.transform.rotation = Quaternion.Euler(-angleDeg, 0f, 0f);
            return ramp;
        }

        private static void CreateStorybookBarn(string name, Transform parent, Vector3 basePos, Vector3 size, Material wallMat, Material roofMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            CreateBox($"{name}_Walls", root.transform, basePos + new Vector3(0f, size.y * 0.5f, 0f), size, wallMat, GameLayers.WorkshopFloor);
            CreateBox($"{name}_Roof", root.transform, basePos + new Vector3(0f, size.y + 1.0f, 0f), new Vector3(size.x + 1.8f, 2.0f, size.z + 1.8f), roofMat, GameLayers.WorkshopFloor);
        }

        private static void CreateStorybookTree(string name, Transform parent, Vector3 basePos, float scale, Dictionary<string, Material> materials)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = basePos;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2.2f * scale, 0f);
            trunk.transform.localScale = new Vector3(0.65f * scale, 2.2f * scale, 0.65f * scale);
            trunk.layer = GameLayers.WorkshopFloor;
            trunk.GetComponent<MeshRenderer>().sharedMaterial = materials["TownTimber"];

            Vector3[] crownOffsets = { new Vector3(0f, 4.9f, 0f), new Vector3(1.1f, 4.3f, 0.5f), new Vector3(-1.0f, 4.2f, -0.4f) };
            float[] crownSizes = { 3.2f, 2.4f, 2.3f };
            for (int i = 0; i < crownOffsets.Length; i++)
            {
                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = $"Crown_{i}";
                Object.DestroyImmediate(crown.GetComponent<Collider>());
                crown.transform.SetParent(tree.transform, false);
                crown.transform.localPosition = crownOffsets[i] * scale;
                crown.transform.localScale = Vector3.one * (crownSizes[i] * scale);
                crown.GetComponent<MeshRenderer>().sharedMaterial = materials["TownFoliage"];
            }
        }

        // --- Primitive & UI Helpers ---
        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = pos;
            box.transform.localScale = scale;
            box.layer = layer;
            MeshRenderer mr = box.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return box;
        }

        private static GameObject CreateLocalBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, int layer)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = localScale;
            box.layer = layer;
            MeshRenderer mr = box.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return box;
        }

        private static GameObject CreateVisualDecal(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateBackdropDim(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = CleanUITheme.BackdropDim;
            return go;
        }

        private static GameObject CreateHairlineDivider(string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.AddComponent<Image>();
            img.color = CleanUITheme.HairlineDivider;
            return go;
        }

        private static GameObject CreateCleanSurface(string name, Transform parent, CleanSurfaceKind surfaceKind, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.AddComponent<Image>();
            CleanRoundedSurface surface = go.AddComponent<CleanRoundedSurface>();
            surface.SetStyle(surfaceKind);
            return go;
        }

        private static Button CreateCleanButton(
            string name,
            Transform parent,
            CleanSurfaceKind surfaceKind,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 size,
            string label,
            Font font,
            int fontSize,
            Color textColor,
            out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            CleanRoundedSurface surface = go.AddComponent<CleanRoundedSurface>();
            surface.SetStyle(surfaceKind);
            labelText = CreateText("Label", go.transform, new Vector2(10f, 0f), new Vector2(-10f, 0f), label, font, fontSize, TextAnchor.MiddleCenter, textColor);
            return btn;
        }

        private static void LoadPromptFonts(out Font regular, out Font medium, out Font semiBold, out Font bold)
        {
            regular = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptRegularPath);
            medium = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptMediumPath) ?? regular;
            semiBold = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptSemiBoldPath) ?? medium;
            bold = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptBoldPath) ?? semiBold;

            if (regular == null)
            {
                Debug.LogError($"[ITGI Clean UI] Prompt font not found at {CleanUITheme.PromptRegularPath}");
            }
        }

        private static Image CreateIcon(string name, Transform parent, Vector2 leftCenterOffset, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.anchoredPosition = leftCenterOffset;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.enabled = sprite != null;
            return img;
        }

        private static Image CreateAnchoredIcon(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.enabled = sprite != null;
            return img;
        }

        private static Text CreateText(string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax, string content, Font font, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Text CreateAnchoredText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, string content, Font font, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static PartCatalogSO EnsurePartCatalogLoaded(PartCatalogSO current)
        {
            PartCatalogSO catalog = current != null ? current : AssetDatabase.LoadAssetAtPath<PartCatalogSO>(PartCatalogPath);
            return EnsureStageV3Parts(catalog);
        }

        /// <summary>
        /// Stage Density Pass v3 — P3: adds the 9 non-vehicle buildable parts (HomeAppliance /
        /// GardenFarm / Carnival) built from Art's SM_Part_*.fbx, with a spinning rotor on each toy.
        /// Idempotent: existing PartDataSO assets are reused, missing ones are created once.
        /// </summary>
        private static PartCatalogSO EnsureStageV3Parts(PartCatalogSO catalog)
        {
            if (catalog == null)
            {
                return null;
            }

            Dictionary<string, Material> materials = LoadAllProjectMaterials();

            Material fallback = materials.ContainsKey("MeshSteelGray") ? materials["MeshSteelGray"] : null;
            Material rotorMaterial = materials.ContainsKey("MeshSteelDark") ? materials["MeshSteelDark"] : fallback;

            (string id, string label, PartCategory cat, string fbx, Vector3 size, float mass, int price,
             string rotorName, Vector3 spinAxis, float spinSpeed, string desc)[] specs =
            {
                ("fan_stand", "พัดลมตั้งพื้น DIY", PartCategory.HomeAppliance, "SM_Part_FanStand.fbx",
                    new Vector3(0.63f, 1.39f, 0.48f), 9f, 70, "Rotor_Fan", Vector3.forward, 420f,
                    "พัดลมตั้งพื้นบ้าน ๆ ที่เอามาต่อเป็นรถได้ ใบพัดหมุนตอนขับ"),
                ("rice_cooker", "หม้อหุงข้าววิ่งได้", PartCategory.HomeAppliance, "SM_Part_RiceCooker.fbx",
                    new Vector3(0.48f, 0.50f, 0.43f), 6f, 55, "Rotor_Wheel_L", Vector3.right, 320f,
                    "หม้อหุงข้าวมีล้อสองข้าง ฝาเปิดได้ เอาไว้ขนข้าวไปส่ง"),
                ("washing_machine", "เครื่องซักผ้าผี", PartCategory.HomeAppliance, "SM_Part_WashingMachine.fbx",
                    new Vector3(0.62f, 0.90f, 0.59f), 14f, 95, "Rotor_Drum", Vector3.forward, 240f,
                    "ถังซักหมุนสั่นสะเทือนตลอดเวลาที่ขับ เครื่องซักผ้าที่เหมือนมีผีอยู่ข้างใน"),
                ("lawn_mower", "เครื่องตัดหญ้าพ่วง", PartCategory.GardenFarm, "SM_Part_LawnMower.fbx",
                    new Vector3(0.70f, 0.70f, 1.15f), 11f, 85, "Rotor_Blade", Vector3.up, 540f,
                    "เครื่องตัดหญ้าที่มีที่นั่งคนขับ ใบมีดหมุนใต้ตัวเครื่อง"),
                ("water_pump", "เครื่องสูบน้ำฟาร์ม", PartCategory.GardenFarm, "SM_Part_WaterPump.fbx",
                    new Vector3(0.66f, 1.01f, 0.80f), 13f, 90, "Rotor_Impeller", Vector3.forward, 480f,
                    "ปั๊มน้ำมอเตอร์เกษตร ใช้ดูดน้ำเข้านาได้ด้วย"),
                ("rice_cart", "รถเข็นข้าว", PartCategory.GardenFarm, "SM_Part_RiceCart.fbx",
                    new Vector3(0.90f, 0.76f, 1.57f), 8f, 60, null, Vector3.right, 0f,
                    "รถเข็นสองล้อ กระบะเทข้าวได้ เหมาะกับงานขนของขึ้นเขา"),
                ("mini_ferris_wheel", "ชิงช้าสวรรค์จิ๋ว", PartCategory.Carnival, "SM_Part_MiniFerrisWheel.fbx",
                    new Vector3(1.10f, 2.41f, 2.24f), 22f, 140, "Rotor_Wheel", Vector3.right, 90f,
                    "ชิงช้าสวรรค์จิ๋วกลับด้าน 8 เก้าอี้ หมุนช้า ๆ ตอนขับ"),
                ("carousel", "ม้าหมุนเด็ก", PartCategory.Carnival, "SM_Part_Carousel.fbx",
                    new Vector3(1.38f, 1.77f, 1.38f), 18f, 120, "Rotor_Turntable", Vector3.up, 150f,
                    "ม้าหมุนงานวัดที่เอามาติดรถ หมุนตามแรงคันเร่ง"),
                ("sugarcane_press", "เครื่องคั้นน้ำอ้อย", PartCategory.Carnival, "SM_Part_SugarcanePress.fbx",
                    new Vector3(0.63f, 0.95f, 1.07f), 16f, 110, "Rotor_Roller_L", Vector3.right, 260f,
                    "ลูกกลิ้งคู่หมุนสวนทางกัน คั้นน้ำอ้อยได้ระหว่างทาง")
            };

            List<PartDataSO> parts = new List<PartDataSO>(catalog.Parts);
            bool changed = false;

            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                if (catalog.GetById(spec.id) != null)
                {
                    continue;
                }

                PartDataSO data = ScriptableObject.CreateInstance<PartDataSO>();
                data.name = $"PartData_{spec.id}";
                AssetDatabase.CreateAsset(data, $"{StageV3PartDataPath}/PartData_{spec.id}.asset");

                GameObject prefab = BuildStageV3PartPrefab(spec.id, spec.fbx, spec.size, spec.mass, spec.rotorName, spec.spinAxis, spec.spinSpeed, materials, fallback);
                data.ConfigureRuntime(
                    spec.id,
                    spec.label,
                    spec.cat,
                    prefab,
                    null,
                    spec.size,
                    spec.mass,
                    spec.price,
                    900f,
                    700f,
                    weldable: true,
                    desc: spec.desc);

                EditorUtility.SetDirty(data);
                parts.Add(data);
                changed = true;
            }

            if (changed)
            {
                catalog.SetParts(parts);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                Debug.Log($"[ITGI StageV3] Part catalog now holds {catalog.Count} parts (9 new non-vehicle parts).");
            }

            return catalog;
        }

        private const string StageV3PartDataPath = "Assets/_Project/Data/Parts";
        private const string StageV3PartPrefabPath = "Assets/_Project/Prefabs/Parts";

        private static GameObject BuildStageV3PartPrefab(
            string partId,
            string fbxFileName,
            Vector3 size,
            float mass,
            string rotorName,
            Vector3 spinAxis,
            float spinSpeed,
            Dictionary<string, Material> materials,
            Material fallback)
        {
            GameObject root = new GameObject(partId);

            GameObject model = Milestone1ProjectSetup.InstantiateFbxWithPainterlyMaterials(
                fbxFileName, root.transform, materials, fallback, stripColliders: true);

            Bounds bounds = model != null
                ? Milestone1ProjectSetup.ComputeLocalHierarchyBounds(model.transform)
                : new Bounds(Vector3.zero, size);

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = new Vector3(
                Mathf.Max(0.14f, bounds.size.x),
                Mathf.Max(0.14f, bounds.size.y),
                Mathf.Max(0.14f, bounds.size.z));

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(0.5f, mass);
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            root.AddComponent<ContraptionPart>();

            if (model != null && !string.IsNullOrEmpty(rotorName) && spinSpeed > 0f)
            {
                Transform rotor = FindDescendantByName(model.transform, rotorName);
                if (rotor != null)
                {
                    PartSpinner spinner = root.AddComponent<PartSpinner>();
                    spinner.Configure(rotor, spinAxis, spinSpeed);
                }
            }

            string prefabPath = $"{StageV3PartPrefabPath}/PF_{partId}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform FindDescendantByName(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendantByName(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Loads every Mat_*.mat under Art/Materials into a name->material dictionary keyed WITHOUT the
        /// "Mat_" prefix, which is what ResolveBlenderSlotMaterial expects.
        /// </summary>
        private static Dictionary<string, Material> LoadAllProjectMaterials()
        {
            Dictionary<string, Material> result = new Dictionary<string, Material>();
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsPath });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) continue;

                string key = material.name.StartsWith("Mat_") ? material.name.Substring(4) : material.name;
                result[key] = material;
            }
            return result;
        }

        private static void EnsureMaterialsLoaded(Dictionary<string, Material> materials)
        {
            if (materials == null) return;
            List<string> keys = new List<string>(materials.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                if (materials[key] == null)
                {
                    materials[key] = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsPath}/Mat_{key}.mat");
                }
            }
        }

        private static MusicManager CreateSceneMusicManager()
        {
            GameObject musicObj = new GameObject("MusicManager");
            MusicManager manager = musicObj.AddComponent<MusicManager>();
            AudioClip menuClip = LoadBgmClip("BGM_MainMenu.wav");
            AudioClip buildClip = LoadBgmClip("BGM_WorkshopBuild.wav");
            AudioClip driveClip = LoadBgmClip("BGM_DriveTest.wav");
            manager.ConfigureClips(menuClip, buildClip, driveClip, MusicManager.DefaultVolume, MusicManager.DefaultCrossfadeDuration);
            return manager;
        }

        private static Slider CreateCleanSlider(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float initialValue)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);
            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            // Track background
            CreateCleanSurface(
                "Background", sliderObj.transform, CleanSurfaceKind.GlassElevated,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0f, -4f), new Vector2(0f, 4f));

            // Fill area + Warm Amber fill bar
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.offsetMin = new Vector2(2f, -4f);
            faRt.offsetMax = new Vector2(-2f, 4f);

            GameObject fillObj = CreateCleanSurface(
                "Fill", fillArea.transform, CleanSurfaceKind.AmberPill,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();

            // Handle slide area + crisp circular white handle
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(9f, 0f);
            haRt.offsetMax = new Vector2(-9f, 0f);

            GameObject handleObj = CreateCleanSurface(
                "Handle", handleArea.transform, CleanSurfaceKind.StatusDot,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-9f, -9f), new Vector2(9f, 9f));
            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.color = CleanUITheme.TextPrimary;
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;

            ColorBlock cb = slider.colors;
            cb.normalColor = CleanUITheme.TextPrimary;
            cb.highlightedColor = CleanUITheme.AmberHover;
            cb.pressedColor = CleanUITheme.AmberPrimary;
            cb.selectedColor = CleanUITheme.TextPrimary;
            slider.colors = cb;

            slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue));
            return slider;
        }

        private static Sprite LoadSprite(string fileName) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtUiPath}/{fileName}");
        private static AudioClip LoadClip(string fileName) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/{fileName}");
        private static AudioClip LoadBgmClip(string fileName) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioBgmPath}/{fileName}");
    }
}
