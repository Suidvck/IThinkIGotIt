using System;
using System.IO;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Editor
{
    /// <summary>
    /// Strictly ADDITIVE editor setup for Mobile Playability & Touch Controls (Mobile_Touch_Controls_v1).
    /// Configures the 14 mobile icon sprites, locks Mobile orientation to Landscape + Android Package ID,
    /// and injects MobileControlsUI + PauseMenu mobile toggle into existing HUD canvases without
    /// touching or regenerating any 3D scene geometry (preserving StageV3_CityRoof_2 deletion).
    /// </summary>
    public static class MobileControlsSetup
    {
        public const string AndroidPackageId = "com.ITGIStudio.IThinkIGotIt";
        public const string MobileIconsFolder = "Assets/_Project/Art/UI/Mobile";

        private static readonly string[] TargetScenePaths =
        {
            "Assets/_Project/Scenes/Vehicle_Sandbox.unity",
            "Assets/_Project/Scenes/Town_Greybox_MVP.unity",
            "Assets/_Project/Scenes/Workshop_Test.unity"
        };

        public static readonly string[] ExpectedMobileIconFiles =
        {
            "Icon_Mobile_JoystickBase.png",
            "Icon_Mobile_JoystickKnob.png",
            "Icon_Mobile_SteerLeft.png",
            "Icon_Mobile_SteerRight.png",
            "Icon_Mobile_Gas.png",
            "Icon_Mobile_Reverse.png",
            "Icon_Mobile_Brake.png",
            "Icon_Mobile_Jump.png",
            "Icon_Mobile_Grab.png",
            "Icon_Mobile_Weld.png",
            "Icon_Mobile_Rotate.png",
            "Icon_Mobile_Camera.png",
            "Icon_Mobile_Pause.png",
            "Icon_Mobile_Wire.png"
        };

        [MenuItem("ITGI/Mobile/Apply Mobile Controls (Additive to Scenes + Android Settings)")]
        public static void ApplyAllAdditive()
        {
            ImportMobileIconsAsSprites();
            ConfigureMobileProjectSettings();
            EnableGpuInstancingOnProjectMaterials();
            ApplyMobileControlsAdditiveToAllScenes();
            OptimizeScenesAdditiveForMobile();
            AssetDatabase.SaveAssets();
            Debug.Log("[ITGI Mobile] Completed additive mobile controls v2 & mobile optimization across all HUD scenes.");
        }

        [MenuItem("ITGI/Mobile/Import 14 Mobile Icons as Sprite (2D and UI)")]
        public static void ImportMobileIconsAsSprites()
        {
            int configured = 0;
            for (int i = 0; i < ExpectedMobileIconFiles.Length; i++)
            {
                string assetPath = $"{MobileIconsFolder}/{ExpectedMobileIconFiles[i]}";
                if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", assetPath)))
                {
                    Debug.LogWarning($"[ITGI Mobile] Missing icon file: {assetPath} (UI will fallback to Thai text)");
                    continue;
                }

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }

                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    dirty = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }

                configured++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[ITGI Mobile] Configured {configured}/{ExpectedMobileIconFiles.Length} mobile icons as Sprite (2D and UI).");
        }

        [MenuItem("ITGI/Mobile/Configure Mobile ProjectSettings (Landscape + Android Package ID)")]
        public static void ConfigureMobileProjectSettings()
        {
            PlayerSettings.companyName = "ITGI Studio";
            PlayerSettings.productName = "I THINK I GOT IT.";
            PlayerSettings.bundleVersion = "0.2.3";

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AndroidPackageId);

            // Android APK v0.2.3 release-ready & optimized settings: IL2CPP + ARM64 & ARMv7 + ASTC + stripEngineCode
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.bundleVersionCode = 5;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);

            AssetDatabase.SaveAssets();
            Debug.Log($"[ITGI Mobile] Configured Landscape-only orientation, IL2CPP (ARM64|ARMv7), ASTC, stripEngineCode=true, v0.2.3 (code 5), & Android Package ID: {AndroidPackageId}");
        }

        [MenuItem("ITGI/Mobile/Optimize Project Materials (Enable GPU Instancing)")]
        public static void EnableGpuInstancingOnProjectMaterials()
        {
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" });
            int total = 0;
            int enabledBefore = 0;
            int enabledAfter = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)) continue;
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                total++;
                if (mat.enableInstancing)
                {
                    enabledBefore++;
                }
                else
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }

                if (mat.enableInstancing)
                {
                    enabledAfter++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ITGI Mobile Opt] Materials GPU Instancing: {enabledBefore}/{total} -> {enabledAfter}/{total}");
        }

        [MenuItem("ITGI/Mobile/Optimize Scenes Additive (Static Batching + Shadow Casters)")]
        public static void OptimizeScenesAdditiveForMobile()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;

            for (int i = 0; i < TargetScenePaths.Length; i++)
            {
                string scenePath = TargetScenePaths[i];
                if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", scenePath)))
                {
                    Debug.LogWarning($"[ITGI Mobile Opt] Scene not found, skipping: {scenePath}");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid()) continue;

                if (scenePath.EndsWith("Vehicle_Sandbox.unity", StringComparison.OrdinalIgnoreCase))
                {
                    AssertNoCityRoof2InActiveScene();
                }

                // 1. Audit Cameras in scene
                Camera[] cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int activeCamsBefore = 0;
                int activeCamsAfter = 0;
                for (int c = 0; c < cams.Length; c++)
                {
                    Camera cam = cams[c];
                    if (cam == null) continue;
                    bool isActive = cam.gameObject.activeInHierarchy && cam.enabled;
                    if (isActive) activeCamsBefore++;
                    // Keep only MainCamera (or camera on Player) active; disable stray non-main cameras without RenderTexture target
                    if (isActive && !cam.CompareTag("MainCamera") && cam.targetTexture == null &&
                        cam.GetComponentInParent<PlayerFPSController>() == null)
                    {
                        cam.enabled = false;
                    }
                    if (cam.gameObject.activeInHierarchy && cam.enabled) activeCamsAfter++;
                }

                // 2. Optimize MeshRenderers (BatchingStatic + ShadowCastingMode)
                MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int totalRenderers = renderers.Length;
                int shadowsBefore = 0;
                int shadowsAfter = 0;
                int staticBatchedBefore = 0;
                int staticBatchedAfter = 0;

                for (int r = 0; r < renderers.Length; r++)
                {
                    MeshRenderer mr = renderers[r];
                    if (mr == null) continue;

                    if (mr.shadowCastingMode != ShadowCastingMode.Off) shadowsBefore++;
                    StaticEditorFlags curFlags = GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                    if ((curFlags & StaticEditorFlags.BatchingStatic) != 0) staticBatchedBefore++;

                    bool isDynamic = IsDynamicOrInteractiveObject(mr.gameObject);
                    if (!isDynamic)
                    {
                        if ((curFlags & StaticEditorFlags.BatchingStatic) == 0)
                        {
                            GameObjectUtility.SetStaticEditorFlags(mr.gameObject, curFlags | StaticEditorFlags.BatchingStatic);
                        }

                        if (ShouldDisableShadowCasting(mr))
                        {
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                        }
                    }

                    if (mr.shadowCastingMode != ShadowCastingMode.Off) shadowsAfter++;
                    if ((GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.BatchingStatic) != 0) staticBatchedAfter++;
                }

                if (scenePath.EndsWith("Vehicle_Sandbox.unity", StringComparison.OrdinalIgnoreCase))
                {
                    AssertNoCityRoof2InActiveScene();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                Debug.Log(
                    $"[ITGI Mobile Opt] {Path.GetFileName(scenePath)} (saved={saved}) | " +
                    $"MeshRenderers={totalRenderers} | ShadowCasters: {shadowsBefore} -> {shadowsAfter} | " +
                    $"StaticBatched: {staticBatchedBefore} -> {staticBatchedAfter} | ActiveCameras: {activeCamsBefore} -> {activeCamsAfter}");
            }

            if (!string.IsNullOrEmpty(previousScenePath) &&
                File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", previousScenePath)))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
        }

        private static bool IsDynamicOrInteractiveObject(GameObject go)
        {
            if (go == null) return true;

            // Check self, ancestors, and children for physics/gameplay/animated components
            if (go.GetComponentInParent<Rigidbody>(true) != null || go.GetComponentInChildren<Rigidbody>(true) != null) return true;
            if (go.GetComponentInParent<Animator>(true) != null || go.GetComponentInChildren<Animator>(true) != null) return true;
            if (go.GetComponentInParent<WheelCollider>(true) != null || go.GetComponentInChildren<WheelCollider>(true) != null) return true;
            if (go.GetComponentInParent<Joint>(true) != null || go.GetComponentInChildren<Joint>(true) != null) return true;
            if (go.GetComponentInParent<CharacterController>(true) != null) return true;
            if (go.GetComponentInParent<PlayerFPSController>(true) != null) return true;
            if (go.GetComponentInParent<ShelfPartPickup>(true) != null || go.GetComponentInChildren<ShelfPartPickup>(true) != null) return true;

            // Inspect MonoBehaviour type names along parent chain for dynamic/interactive scripts
            MonoBehaviour[] parentBehaviors = go.GetComponentsInParent<MonoBehaviour>(true);
            for (int i = 0; i < parentBehaviors.Length; i++)
            {
                if (parentBehaviors[i] == null) continue;
                string typeName = parentBehaviors[i].GetType().Name;
                if (IsDynamicScriptTypeName(typeName))
                {
                    return true;
                }
            }

            // Also protect named runtime roots (build pad vehicles, shelves, player, cat, printer, computer)
            Transform cur = go.transform;
            while (cur != null)
            {
                string n = cur.name;
                if (n.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Contraption", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("StarterCar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ShelfPart", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("LoosePart", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Cat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Printer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Computer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Windmill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Cloud", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Bird", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Beacon", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
                cur = cur.parent;
            }

            return false;
        }

        private static bool IsDynamicScriptTypeName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return false;
            return typeName.IndexOf("Contraption", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("LoosePhysics", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("ShelfPart", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Spinner", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Bird", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Cloud", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Drifter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Cat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Printer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Computer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Sticker", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Vehicle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Traffic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Door", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Gate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Interact", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Pickup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("WorkshopController", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("BuildManager", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("Wiring", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool ShouldDisableShadowCasting(MeshRenderer mr)
        {
            if (mr == null || mr.shadowCastingMode == ShadowCastingMode.Off) return false;

            string n = mr.gameObject.name;
            string parentName = mr.transform.parent != null ? mr.transform.parent.name : string.Empty;

            // Ground / road / markings / decals / sky / horizon / water / fences / small props never need shadow casting
            if (MatchesShadowOffKeyword(n) || MatchesShadowOffKeyword(parentName))
            {
                return true;
            }

            Bounds b = mr.bounds;
            Vector3 size = b.size;
            float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float horizDist = new Vector2(b.center.x, b.center.z).magnitude;

            // Far from workshop pad (> 45m, outside mobile shadowDistance=28m + driving buffer)
            if (horizDist > 45f)
            {
                return true;
            }

            // Very flat ground/floor/pad/slab surfaces (height < 0.28m)
            if (size.y < 0.28f)
            {
                return true;
            }

            // Small props (< 1.6m max dimension)
            if (maxDim < 1.6f)
            {
                return true;
            }

            return false;
        }

        private static bool MatchesShadowOffKeyword(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Ground", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Road", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Lane", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Stripe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Marking", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Decal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Flower", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Pebble", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Curb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Sidewalk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Terrain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Fence", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Post", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Pole", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Wire", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Cable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Sky", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Cloud", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Mountain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Hill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("River", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Distant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Patch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Trim", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Lamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Pad", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static void ApplyMobileControlsAdditiveToAllScenes()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;

            for (int i = 0; i < TargetScenePaths.Length; i++)
            {
                string scenePath = TargetScenePaths[i];
                if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", scenePath)))
                {
                    Debug.LogWarning($"[ITGI Mobile] Scene not found, skipping: {scenePath}");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid())
                {
                    Debug.LogWarning($"[ITGI Mobile] Failed to open scene: {scenePath}");
                    continue;
                }

                // Safety regression guard: never allow StageV3_CityRoof_2 in Vehicle_Sandbox.unity
                if (scenePath.EndsWith("Vehicle_Sandbox.unity", StringComparison.OrdinalIgnoreCase))
                {
                    AssertNoCityRoof2InActiveScene();
                }

                EnsureEventSystemHasInputSystemModule();
                EnsureMobileControlsInActiveScene();
                EnsurePauseMenuMobileToggleInActiveScene();

                if (scenePath.EndsWith("Vehicle_Sandbox.unity", StringComparison.OrdinalIgnoreCase))
                {
                    AssertNoCityRoof2InActiveScene();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                Debug.Log($"[ITGI Mobile] Additive update for {scenePath} -> saved={saved}");
            }

            if (!string.IsNullOrEmpty(previousScenePath) &&
                File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", previousScenePath)))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
        }

        private static void AssertNoCityRoof2InActiveScene()
        {
            Transform[] allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name == "StageV3_CityRoof_2")
                {
                    throw new InvalidOperationException("[ITGI Mobile] Regression guard triggered: StageV3_CityRoof_2 found in Vehicle_Sandbox!");
                }
            }
        }

        private static void EnsureEventSystemHasInputSystemModule()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
                return;
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void EnsureMobileControlsInActiveScene()
        {
            Canvas hudCanvas = FindTargetHudCanvas();
            if (hudCanvas == null)
            {
                Debug.LogWarning($"[ITGI Mobile] No HUD Canvas found in {SceneManager.GetActiveScene().name}.");
                return;
            }

            WorkshopController controller = UnityEngine.Object.FindFirstObjectByType<WorkshopController>();
            PauseMenuUI pauseMenu = UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>();
            WorkshopComputerTerminalUI computerTerminal = UnityEngine.Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();

            // Remove existing MobileControlsRoot for clean idempotent re-runs
            Transform existingRoot = hudCanvas.transform.Find("MobileControlsRoot");
            if (existingRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRoot.gameObject);
            }

            MobileControlsUI mobileUi = hudCanvas.GetComponent<MobileControlsUI>();
            if (mobileUi == null)
            {
                mobileUi = hudCanvas.gameObject.AddComponent<MobileControlsUI>();
            }

            Font fontMedium = LoadPromptFont(CleanUITheme.PromptMediumPath);
            Font fontSemiBold = LoadPromptFont(CleanUITheme.PromptSemiBoldPath);
            Font fontBold = LoadPromptFont(CleanUITheme.PromptBoldPath);

            // Load 14 minimal white Sprite icons (null-safe fallback to Thai text)
            Sprite sprJoyBase = LoadMobileIcon("Icon_Mobile_JoystickBase.png");
            Sprite sprJoyKnob = LoadMobileIcon("Icon_Mobile_JoystickKnob.png");
            Sprite sprSteerLeft = LoadMobileIcon("Icon_Mobile_SteerLeft.png");
            Sprite sprSteerRight = LoadMobileIcon("Icon_Mobile_SteerRight.png");
            Sprite sprGas = LoadMobileIcon("Icon_Mobile_Gas.png");
            Sprite sprReverse = LoadMobileIcon("Icon_Mobile_Reverse.png");
            Sprite sprBrake = LoadMobileIcon("Icon_Mobile_Brake.png");
            Sprite sprJump = LoadMobileIcon("Icon_Mobile_Jump.png");
            Sprite sprGrab = LoadMobileIcon("Icon_Mobile_Grab.png");
            Sprite sprWeld = LoadMobileIcon("Icon_Mobile_Weld.png");
            Sprite sprRotate = LoadMobileIcon("Icon_Mobile_Rotate.png");
            Sprite sprCamera = LoadMobileIcon("Icon_Mobile_Camera.png");
            Sprite sprPause = LoadMobileIcon("Icon_Mobile_Pause.png");
            Sprite sprWire = LoadMobileIcon("Icon_Mobile_Wire.png");

            // Root container fitted to Safe Area with isolated nested Canvas + GraphicRaycaster
            // so touch UI rebuilds never dirty the main WorkshopHUD_Canvas.
            GameObject root = new GameObject("MobileControlsRoot");
            root.transform.SetParent(hudCanvas.transform, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            Canvas mobileNestedCanvas = root.AddComponent<Canvas>();
            mobileNestedCanvas.overrideSorting = false;
            mobileNestedCanvas.pixelPerfect = false;
            root.AddComponent<GraphicRaycaster>();
            MobileSafeAreaFitter safeArea = root.AddComponent<MobileSafeAreaFitter>();

            // Place right before WiringHUD_Panel / PauseMenu_Modal so modals and wiring panel remain above touch pad
            int insertIndex = FindInsertSiblingIndexBeforeModals(hudCanvas.transform);
            root.transform.SetSiblingIndex(insertIndex);

            // 1. TouchLookPad (bottom-most inside MobileControlsRoot, captures drag on open area)
            //    Disable cullTransparentMesh + tiny non-zero alpha so GraphicRaycaster never skips it.
            GameObject lookPadObj = new GameObject("TouchLookPad");
            lookPadObj.transform.SetParent(root.transform, false);
            RectTransform lookRt = lookPadObj.AddComponent<RectTransform>();
            lookRt.anchorMin = Vector2.zero;
            lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = Vector2.zero;
            lookRt.offsetMax = Vector2.zero;
            Image lookImg = lookPadObj.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.004f);
            lookImg.raycastTarget = true;
            lookImg.canvasRenderer.cullTransparentMesh = false;
            MobileTouchLookPad touchLookPad = lookPadObj.AddComponent<MobileTouchLookPad>();
            touchLookPad.EnsureRaycastableSurface();

            // 2. Shared Virtual Joystick (v2 Ergonomic sizing: 290x290 base, 118x118 knob, radius 105)
            GameObject joyRoot = new GameObject("Mobile_VirtualJoystick");
            joyRoot.transform.SetParent(root.transform, false);
            RectTransform joyRt = joyRoot.AddComponent<RectTransform>();
            joyRt.anchorMin = new Vector2(0f, 0f);
            joyRt.anchorMax = new Vector2(0f, 0f);
            joyRt.pivot = new Vector2(0.5f, 0.5f);
            joyRt.sizeDelta = new Vector2(290f, 290f);
            joyRt.anchoredPosition = new Vector2(195f, 185f);

            Image joyBaseImg = joyRoot.AddComponent<Image>();
            if (sprJoyBase != null)
            {
                joyBaseImg.sprite = sprJoyBase;
                joyBaseImg.color = new Color(0.95f, 0.97f, 1f, 0.45f);
                joyBaseImg.preserveAspect = true;
            }
            else
            {
                CleanUITheme.ApplyToImage(joyBaseImg, CleanSurfaceKind.StatusDot);
                joyBaseImg.color = new Color(0.12f, 0.16f, 0.22f, 0.62f);
            }

            GameObject joyKnobObj = new GameObject("JoystickKnob");
            joyKnobObj.transform.SetParent(joyRoot.transform, false);
            RectTransform knobRt = joyKnobObj.AddComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.anchoredPosition = Vector2.zero;
            knobRt.sizeDelta = new Vector2(118f, 118f);

            Image knobImg = joyKnobObj.AddComponent<Image>();
            if (sprJoyKnob != null)
            {
                knobImg.sprite = sprJoyKnob;
                knobImg.color = new Color(0.98f, 0.99f, 1f, 0.90f);
                knobImg.preserveAspect = true;
            }
            else
            {
                CleanUITheme.ApplyToImage(knobImg, CleanSurfaceKind.StatusDot);
                knobImg.color = CleanUITheme.AmberPrimary;
            }
            knobImg.raycastTarget = false;

            MobileVirtualJoystick virtualJoystick = joyRoot.AddComponent<MobileVirtualJoystick>();
            virtualJoystick.Configure(joyRt, knobRt, 105f, 0.08f);

            // 3. Top-Right Utility Bar (v2 Ergonomic height 84px)
            GameObject topBar = new GameObject("Mobile_TopUtilityBar");
            topBar.transform.SetParent(root.transform, false);
            RectTransform topBarRt = topBar.AddComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(1f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(1f, 1f);
            topBarRt.anchoredPosition = new Vector2(-24f, -20f);
            topBarRt.sizeDelta = new Vector2(780f, 84f);

            HorizontalLayoutGroup topLayout = topBar.AddComponent<HorizontalLayoutGroup>();
            topLayout.spacing = 12f;
            topLayout.childAlignment = TextAnchor.MiddleRight;
            topLayout.childControlWidth = false;
            topLayout.childControlHeight = false;
            topLayout.childForceExpandWidth = false;
            topLayout.childForceExpandHeight = false;

            Button undoBtn = CreateCompactButton("Mobile_UndoBtn", topBar.transform, new Vector2(94f, 76f), CleanSurfaceKind.ButtonSecondary, null, "↩", fontBold, 24, out _, out _, out _);
            Button redoBtn = CreateCompactButton("Mobile_RedoBtn", topBar.transform, new Vector2(94f, 76f), CleanSurfaceKind.ButtonSecondary, null, "↪", fontBold, 24, out _, out _, out _);
            Button wireBtn = CreateCompactButton("Mobile_WiringBtn", topBar.transform, new Vector2(156f, 76f), CleanSurfaceKind.ButtonSecondary, sprWire, "เดินสาย", fontSemiBold, 21, out CleanRoundedSurface wireSurface, out Text wireLbl, out Image wireIcon);
            Button modeBtn = CreateCompactButton("Mobile_ModeToggleBtn", topBar.transform, new Vector2(196f, 76f), CleanSurfaceKind.ButtonPrimary, null, "ขับทดสอบ", fontBold, 22, out CleanRoundedSurface modeSurface, out Text modeLbl, out _);
            Button pauseBtn = CreateCompactButton("Mobile_PauseBtn", topBar.transform, new Vector2(88f, 76f), CleanSurfaceKind.ButtonSecondary, sprPause, sprPause != null ? string.Empty : "☰", fontBold, 24, out _, out _, out _);

            // 4. Group 1: Build Empty (Bottom-Right, v2 Ergonomic sizing)
            GameObject buildEmptyGroup = CreateFullAnchorGroup("Mobile_Group_BuildEmpty", root.transform);
            Button buildPrimaryBtn = CreateActionButton(
                "Mobile_PrimaryActionBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-138f, 138f), new Vector2(196f, 196f),
                CleanSurfaceKind.ButtonPrimary, sprGrab, "หยิบ", fontBold, 24,
                out Text buildPrimaryLbl, out Image buildPrimaryIcon);

            Button buildJumpBtn = CreateActionButton(
                "Mobile_BuildJumpBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-338f, 118f), new Vector2(156f, 156f),
                CleanSurfaceKind.ButtonSecondary, sprJump, "กระโดด", fontSemiBold, 22,
                out _, out _);

            Button buildSecondaryBtn = CreateActionButton(
                "Mobile_SecondaryUnweldBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-138f, 304f), new Vector2(164f, 96f),
                CleanSurfaceKind.ButtonDanger, null, "ถอดเชื่อม", fontSemiBold, 20,
                out Text buildSecondaryLbl, out _);

            Button classicRotateBtn = CreateActionButton(
                "Mobile_ClassicRotateBtn", buildEmptyGroup.transform,
                new Vector2(1f, 0f), new Vector2(-338f, 268f), new Vector2(164f, 96f),
                CleanSurfaceKind.ButtonSecondary, sprRotate, "หมุน", fontSemiBold, 20,
                out _, out _);
            classicRotateBtn.gameObject.SetActive(false);

            // 5. Group 2: Build Carrying (Bottom-Right, v2 Ergonomic sizing)
            GameObject buildCarryGroup = CreateFullAnchorGroup("Mobile_Group_BuildCarrying", root.transform);
            Button weldBtn = CreateActionButton(
                "Mobile_WeldBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-138f, 138f), new Vector2(196f, 196f),
                CleanSurfaceKind.ButtonPrimary, sprWeld, "เชื่อมติด", fontBold, 23,
                out Text weldLbl, out _);
            CanvasGroup weldCg = weldBtn.gameObject.AddComponent<CanvasGroup>();

            Button dropBtn = CreateActionButton(
                "Mobile_DropBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-335f, 196f), new Vector2(158f, 96f),
                CleanSurfaceKind.ButtonSecondary, null, "วางลง", fontSemiBold, 20,
                out _, out _);

            Button returnBtn = CreateActionButton(
                "Mobile_ReturnBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-335f, 82f), new Vector2(158f, 96f),
                CleanSurfaceKind.ButtonDanger, null, "เก็บคืน", fontSemiBold, 20,
                out _, out _);

            MobileHoldButton rotateYawHold = CreateHoldActionButton(
                "Mobile_RotateYawBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 310f), new Vector2(144f, 88f),
                CleanSurfaceKind.ButtonSecondary, sprRotate, "หมุน ↻", fontMedium, 19);

            MobileHoldButton rotatePitchHold = CreateHoldActionButton(
                "Mobile_RotatePitchBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-272f, 310f), new Vector2(144f, 88f),
                CleanSurfaceKind.ButtonSecondary, sprRotate, "เอียง ⟳", fontMedium, 19);

            MobileHoldButton freeRotateHold = CreateHoldActionButton(
                "Mobile_FreeRotateBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-434f, 310f), new Vector2(148f, 88f),
                CleanSurfaceKind.ButtonSubtle, sprRotate, "หมุนอิสระ", fontMedium, 18);

            Button distCloserBtn = CreateActionButton(
                "Mobile_DistCloserBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-272f, 410f), new Vector2(144f, 76f),
                CleanSurfaceKind.ButtonSubtle, null, "ใกล้ -", fontSemiBold, 20,
                out _, out _);

            Button distFartherBtn = CreateActionButton(
                "Mobile_DistFartherBtn", buildCarryGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 410f), new Vector2(144f, 76f),
                CleanSurfaceKind.ButtonSubtle, null, "ไกล +", fontSemiBold, 20,
                out _, out _);

            // 6. Group 3: Build Wiring (Bottom-Right, safely below WiringHUD_Panel)
            GameObject buildWireGroup = CreateFullAnchorGroup("Mobile_Group_BuildWiring", root.transform);
            Button wireConnectBtn = CreateActionButton(
                "Mobile_WireConnectBtn", buildWireGroup.transform,
                new Vector2(1f, 0f), new Vector2(-138f, 138f), new Vector2(196f, 196f),
                CleanSurfaceKind.ButtonPrimary, sprWire, "เลือกต้นทาง", fontBold, 22,
                out Text wireConnectLbl, out _);

            Button wireCancelBtn = CreateActionButton(
                "Mobile_WireCancelBtn", buildWireGroup.transform,
                new Vector2(1f, 0f), new Vector2(-344f, 104f), new Vector2(168f, 104f),
                CleanSurfaceKind.ButtonDanger, null, "ถอดสาย", fontSemiBold, 20,
                out Text wireCancelLbl, out _);

            // Signal switcher pill (< | Signal Name | >)
            GameObject signalBar = CreateSurfaceBox(
                "Mobile_WireSignalBar", buildWireGroup.transform, CleanSurfaceKind.GlassCard,
                new Vector2(1f, 0f), new Vector2(-235f, 300f), new Vector2(390f, 84f));

            Button wirePrevBtn = CreateActionButton(
                "Mobile_WirePrevBtn", signalBar.transform,
                new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(82f, 72f),
                CleanSurfaceKind.ButtonSecondary, null, "<", fontBold, 26,
                out _, out _);

            Button wireNextBtn = CreateActionButton(
                "Mobile_WireNextBtn", signalBar.transform,
                new Vector2(1f, 0.5f), new Vector2(-48f, 0f), new Vector2(82f, 72f),
                CleanSurfaceKind.ButtonSecondary, null, ">", fontBold, 26,
                out _, out _);

            Text wireActiveLbl = CreateCenteredLabel("Mobile_WireBindingLabel", signalBar.transform, "คันเร่ง", fontSemiBold, 22, CleanUITheme.TextAmber);
            RectTransform wireLblRt = wireActiveLbl.rectTransform;
            wireLblRt.anchorMin = new Vector2(0f, 0f);
            wireLblRt.anchorMax = new Vector2(1f, 1f);
            wireLblRt.offsetMin = new Vector2(96f, 4f);
            wireLblRt.offsetMax = new Vector2(-96f, -4f);

            // 7. Group 4: Simulate Seated (Driving Controls, v2 Ergonomic sizing)
            GameObject simSeatedGroup = CreateFullAnchorGroup("Mobile_Group_SimulateSeated", root.transform);

            MobileHoldButton steerLeftHold = CreateHoldActionButton(
                "Mobile_SteerLeftBtn", simSeatedGroup.transform,
                new Vector2(0f, 0f), new Vector2(144f, 130f), new Vector2(200f, 172f),
                CleanSurfaceKind.ButtonSecondary, sprSteerLeft, "ซ้าย", fontBold, 23);

            MobileHoldButton steerRightHold = CreateHoldActionButton(
                "Mobile_SteerRightBtn", simSeatedGroup.transform,
                new Vector2(0f, 0f), new Vector2(368f, 130f), new Vector2(200f, 172f),
                CleanSurfaceKind.ButtonSecondary, sprSteerRight, "ขวา", fontBold, 23);

            MobileHoldButton gasHold = CreateHoldActionButton(
                "Mobile_GasBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-132f, 151f), new Vector2(184f, 214f),
                CleanSurfaceKind.ButtonPrimary, sprGas, "คันเร่ง", fontBold, 24);

            MobileHoldButton reverseHold = CreateHoldActionButton(
                "Mobile_ReverseBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-322f, 122f), new Vector2(156f, 156f),
                CleanSurfaceKind.ButtonSecondary, sprReverse, "ถอย", fontSemiBold, 22);

            MobileHoldButton brakeHold = CreateHoldActionButton(
                "Mobile_BrakeBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-498f, 122f), new Vector2(156f, 156f),
                CleanSurfaceKind.ButtonDanger, sprBrake, "เบรก", fontBold, 22);

            // Right utility row above pedals (144x84)
            Button cameraBtn = CreateActionButton(
                "Mobile_CameraBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-112f, 322f), new Vector2(144f, 84f),
                CleanSurfaceKind.ButtonSubtle, sprCamera, "มุมกล้อง", fontMedium, 19,
                out _, out _);

            Button exitSeatBtn = CreateActionButton(
                "Mobile_ExitSeatBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-272f, 322f), new Vector2(144f, 84f),
                CleanSurfaceKind.ButtonSubtle, null, "ลงรถ", fontSemiBold, 20,
                out _, out _);

            Button towSeatedBtn = CreateActionButton(
                "Mobile_TowSeatedBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-432f, 322f), new Vector2(144f, 84f),
                CleanSurfaceKind.ButtonSubtle, null, "ลากกลับ", fontSemiBold, 20,
                out _, out _);

            // Horn / lights / conditional gadgets rows (136x74)
            MobileHoldButton hornHold = CreateHoldActionButton(
                "Mobile_HornBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-108f, 418f), new Vector2(136f, 74f),
                CleanSurfaceKind.ButtonSubtle, null, "แตร", fontMedium, 20);

            MobileHoldButton lightsHold = CreateHoldActionButton(
                "Mobile_LightsBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-260f, 418f), new Vector2(136f, 74f),
                CleanSurfaceKind.ButtonSubtle, null, "ไฟหน้า", fontMedium, 19);

            MobileHoldButton action1Hold = CreateHoldActionButton(
                "Mobile_Action1Btn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-412f, 418f), new Vector2(136f, 74f),
                CleanSurfaceKind.ButtonSecondary, null, "แอคชัน 1", fontMedium, 19);

            MobileHoldButton action2Hold = CreateHoldActionButton(
                "Mobile_Action2Btn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-108f, 508f), new Vector2(136f, 74f),
                CleanSurfaceKind.ButtonSecondary, null, "แอคชัน 2", fontMedium, 19);

            MobileHoldButton winchInHold = CreateHoldActionButton(
                "Mobile_WinchInBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-260f, 508f), new Vector2(136f, 74f),
                CleanSurfaceKind.ButtonSecondary, null, "ดึงรอก", fontMedium, 19);

            MobileHoldButton winchOutHold = CreateHoldActionButton(
                "Mobile_WinchOutBtn", simSeatedGroup.transform,
                new Vector2(1f, 0f), new Vector2(-412f, 508f), new Vector2(136f, 74f),
                CleanSurfaceKind.ButtonSecondary, null, "ปล่อยรอก", fontMedium, 19);

            // 8. Group 5: Simulate On Foot (Bottom-Right, v2 Ergonomic sizing)
            GameObject simFootGroup = CreateFullAnchorGroup("Mobile_Group_SimulateOnFoot", root.transform);
            Button footBoardBtn = CreateActionButton(
                "Mobile_FootBoardBtn", simFootGroup.transform,
                new Vector2(1f, 0f), new Vector2(-138f, 138f), new Vector2(196f, 196f),
                CleanSurfaceKind.ButtonPrimary, sprGrab, "ขึ้นรถ/สวิตช์", fontBold, 21,
                out _, out _);

            Button footJumpBtn = CreateActionButton(
                "Mobile_FootJumpBtn", simFootGroup.transform,
                new Vector2(1f, 0f), new Vector2(-338f, 118f), new Vector2(156f, 156f),
                CleanSurfaceKind.ButtonSecondary, sprJump, "กระโดด", fontSemiBold, 22,
                out _, out _);

            Button footTowBtn = CreateActionButton(
                "Mobile_FootTowBtn", simFootGroup.transform,
                new Vector2(1f, 0f), new Vector2(-138f, 304f), new Vector2(164f, 96f),
                CleanSurfaceKind.ButtonSecondary, null, "ลากกลับ", fontSemiBold, 20,
                out _, out _);

            // Wire references onto MobileControlsUI
            mobileUi.ConfigureCoreReferences(controller, pauseMenu, computerTerminal, root, safeArea, touchLookPad, joyRoot, virtualJoystick);
            mobileUi.ConfigureTopBar(topBar, pauseBtn, modeBtn, modeSurface, modeLbl, wireBtn, wireSurface, wireLbl, wireIcon, undoBtn, redoBtn);
            mobileUi.ConfigureBuildEmptyGroup(buildEmptyGroup, buildJumpBtn, buildPrimaryBtn, buildPrimaryLbl, buildPrimaryIcon, buildSecondaryBtn, buildSecondaryLbl, classicRotateBtn);
            mobileUi.ConfigureBuildCarryingGroup(buildCarryGroup, weldBtn, weldLbl, weldCg, dropBtn, returnBtn, rotateYawHold, rotatePitchHold, freeRotateHold, distCloserBtn, distFartherBtn);
            mobileUi.ConfigureBuildWiringGroup(buildWireGroup, wireConnectBtn, wireConnectLbl, wireCancelBtn, wireCancelLbl, wirePrevBtn, wireNextBtn, wireActiveLbl);
            mobileUi.ConfigureSimulateSeatedGroup(simSeatedGroup, steerLeftHold, steerRightHold, gasHold, reverseHold, brakeHold, cameraBtn, exitSeatBtn, towSeatedBtn, hornHold, lightsHold, action1Hold, action2Hold, winchInHold, winchOutHold);
            mobileUi.ConfigureSimulateOnFootGroup(simFootGroup, footJumpBtn, footBoardBtn, footTowBtn);

            // Default hidden in edit mode (activated automatically at runtime when MobileInputBridge.IsMobileControlsActive)
            root.SetActive(false);
            EditorUtility.SetDirty(mobileUi);

            // Sync v2 mobile HUD offsets onto already-serialized scene components
            WiringHUD wiringHud = UnityEngine.Object.FindFirstObjectByType<WiringHUD>(FindObjectsInactive.Include);
            if (wiringHud != null)
            {
                SerializedObject soWiring = new SerializedObject(wiringHud);
                SerializedProperty offsetProp = soWiring.FindProperty("mobileTopOffsetY");
                if (offsetProp != null)
                {
                    offsetProp.floatValue = 116f;
                    soWiring.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(wiringHud);
                }
            }

            DiegeticWorkshopHUD diegeticHud = UnityEngine.Object.FindFirstObjectByType<DiegeticWorkshopHUD>(FindObjectsInactive.Include);
            if (diegeticHud != null)
            {
                SerializedObject soDiegetic = new SerializedObject(diegeticHud);
                SerializedProperty promptOffsetProp = soDiegetic.FindProperty("mobileInteractPromptOffsetY");
                if (promptOffsetProp != null)
                {
                    promptOffsetProp.floatValue = 136f;
                    soDiegetic.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(diegeticHud);
                }
            }

            PlayerFPSController fpsPlayer = UnityEngine.Object.FindFirstObjectByType<PlayerFPSController>(FindObjectsInactive.Include);
            if (fpsPlayer != null)
            {
                SerializedObject soPlayer = new SerializedObject(fpsPlayer);
                SerializedProperty mobileSpeedProp = soPlayer.FindProperty("mobileWalkSpeed");
                if (mobileSpeedProp != null)
                {
                    mobileSpeedProp.floatValue = 3.6f;
                    soPlayer.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(fpsPlayer);
                }
            }
        }

        private static void EnsurePauseMenuMobileToggleInActiveScene()
        {
            PauseMenuUI pauseMenu = UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>();
            if (pauseMenu == null)
            {
                return;
            }

            Transform pauseModal = pauseMenu.transform.Find("PauseMenu_Modal");
            if (pauseModal == null)
            {
                Canvas hudCanvas = FindTargetHudCanvas();
                if (hudCanvas != null)
                {
                    pauseModal = hudCanvas.transform.Find("PauseMenu_Modal");
                }
            }

            if (pauseModal == null)
            {
                return;
            }

            Transform card = pauseModal.Find("Pause_Card");
            if (card == null)
            {
                return;
            }

            // Preserve the v0.2.2 large scrollable PauseMenu layout when already applied
            Transform scrollView = card.Find("Pause_ScrollView");
            if (scrollView != null)
            {
                Transform existingMobileBtn = FindDescendantRecursive(scrollView, "Pause_MobileControlsBtn");
                if (existingMobileBtn != null)
                {
                    Button existingToggleBtn = existingMobileBtn.GetComponent<Button>();
                    Text existingToggleLbl = existingMobileBtn.GetComponentInChildren<Text>(true);
                    pauseMenu.ConfigureMobileControlsToggle(existingToggleBtn, existingToggleLbl);
                    EditorUtility.SetDirty(pauseMenu);
                    return;
                }
            }

            // Expand Pause_Card slightly to cleanly fit the Mobile Controls toggle below Music Controls (legacy fallback)
            RectTransform cardRt = card as RectTransform;
            if (cardRt != null)
            {
                cardRt.offsetMin = new Vector2(-194f, -298f);
                cardRt.offsetMax = new Vector2(194f, 298f);
            }

            // Remove previous button if re-running setup
            Transform existingBtn = card.Find("Pause_MobileControlsBtn");
            if (existingBtn != null)
            {
                UnityEngine.Object.DestroyImmediate(existingBtn.gameObject);
            }

            Font fontSemiBold = LoadPromptFont(CleanUITheme.PromptSemiBoldPath);

            Button mobileToggleBtn = CreateActionButton(
                "Pause_MobileControlsBtn",
                card,
                new Vector2(0.5f, 1f),
                new Vector2(0f, -476f),
                new Vector2(316f, 42f),
                CleanSurfaceKind.ButtonSecondary,
                null,
                "ปุ่มมือถือ: อัตโนมัติ",
                fontSemiBold,
                15,
                out Text mobileToggleLbl,
                out _);

            // Move Quit button down slightly below the new mobile toggle button
            Transform quitTr = card.Find("Pause_QuitBtn");
            if (quitTr is RectTransform quitRt)
            {
                quitRt.anchoredPosition = new Vector2(0f, -536f);
            }

            pauseMenu.ConfigureMobileControlsToggle(mobileToggleBtn, mobileToggleLbl);
            EditorUtility.SetDirty(pauseMenu);
        }

        private static Canvas FindTargetHudCanvas()
        {
            DiegeticWorkshopHUD diegetic = UnityEngine.Object.FindFirstObjectByType<DiegeticWorkshopHUD>();
            if (diegetic != null)
            {
                Canvas c = diegetic.GetComponentInParent<Canvas>();
                if (c != null) return c;
            }

            WorkshopHUD workshopHud = UnityEngine.Object.FindFirstObjectByType<WorkshopHUD>();
            if (workshopHud != null)
            {
                Canvas c = workshopHud.GetComponentInParent<Canvas>();
                if (c != null) return c;
            }

            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].name == "WorkshopHUD_Canvas")
                {
                    return canvases[i];
                }
            }

            return canvases.Length > 0 ? canvases[0] : null;
        }

        private static int FindInsertSiblingIndexBeforeModals(Transform canvasRoot)
        {
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                string n = canvasRoot.GetChild(i).name;
                if (n == "WiringHUD_Panel" ||
                    n.StartsWith("CustomerJobCall_", StringComparison.Ordinal) ||
                    n == "RouteEventChoiceCard" ||
                    n.EndsWith("_Modal", StringComparison.Ordinal) ||
                    n.EndsWith("_Panel", StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return canvasRoot.childCount;
        }

        private static Transform FindDescendantRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendantRecursive(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static Font LoadPromptFont(string path)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptRegularPath);
            }
            return font;
        }

        private static Sprite LoadMobileIcon(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{MobileIconsFolder}/{fileName}");
        }

        private static GameObject CreateFullAnchorGroup(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateSurfaceBox(
            string name,
            Transform parent,
            CleanSurfaceKind kind,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.AddComponent<Image>();
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);
            return go;
        }

        private static Button CreateCompactButton(
            string name,
            Transform parent,
            Vector2 size,
            CleanSurfaceKind kind,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize,
            out CleanRoundedSurface surface,
            out Text label,
            out Image iconImg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            surface = go.AddComponent<CleanRoundedSurface>();
            surface.SetStyle(kind);

            Color fg = kind == CleanSurfaceKind.ButtonPrimary ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
            iconImg = null;
            label = null;

            bool hasIcon = iconSprite != null;
            bool hasText = !string.IsNullOrEmpty(labelText);

            if (hasIcon && hasText)
            {
                iconImg = CreateIconImage("Icon", go.transform, iconSprite, fg, new Vector2(32f, 32f), new Vector2(-46f, 0f));
                label = CreateCenteredLabel("Label", go.transform, labelText, font, fontSize, fg);
                label.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            }
            else if (hasIcon)
            {
                iconImg = CreateIconImage("Icon", go.transform, iconSprite, fg, new Vector2(38f, 38f), Vector2.zero);
            }
            else
            {
                label = CreateCenteredLabel("Label", go.transform, labelText ?? string.Empty, font, fontSize, fg);
            }

            return btn;
        }

        private static Button CreateActionButton(
            string name,
            Transform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            CleanSurfaceKind kind,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize,
            out Text label,
            out Image iconImg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyle(kind);

            Color fg = kind == CleanSurfaceKind.ButtonPrimary ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
            PopulateIconAndLabel(go.transform, size, iconSprite, labelText, font, fontSize, fg, out label, out iconImg);
            return btn;
        }

        private static MobileHoldButton CreateHoldActionButton(
            string name,
            Transform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            CleanSurfaceKind kind,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            GetHoldPalette(kind, out Color normal, out Color pressed, out Color fg);
            CleanRoundedSurface surf = go.AddComponent<CleanRoundedSurface>();
            surf.SetStyleWithColor(kind, normal);

            MobileHoldButton hold = go.AddComponent<MobileHoldButton>();
            hold.ConfigureColors(bg, normal, pressed);

            PopulateIconAndLabel(go.transform, size, iconSprite, labelText, font, fontSize, fg, out _, out _);
            return hold;
        }

        private static void PopulateIconAndLabel(
            Transform parent,
            Vector2 buttonSize,
            Sprite iconSprite,
            string labelText,
            Font font,
            int fontSize,
            Color fg,
            out Text label,
            out Image iconImg)
        {
            iconImg = null;
            bool hasIcon = iconSprite != null;
            bool tallEnoughForStack = buttonSize.y >= 110f;

            if (hasIcon && tallEnoughForStack)
            {
                float iconDim = Mathf.Clamp(buttonSize.y * 0.38f, 44f, 76f);
                iconImg = CreateIconImage("Icon", parent, iconSprite, fg, new Vector2(iconDim, iconDim), new Vector2(0f, buttonSize.y * 0.14f));
                label = CreateCenteredLabel("Label", parent, labelText, font, fontSize, fg);
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.42f);
                label.rectTransform.offsetMin = new Vector2(8f, 6f);
                label.rectTransform.offsetMax = new Vector2(-8f, 0f);
            }
            else if (hasIcon)
            {
                float iconDim = Mathf.Clamp(buttonSize.y * 0.36f, 26f, 34f);
                iconImg = CreateIconImage("Icon", parent, iconSprite, fg, new Vector2(iconDim, iconDim), new Vector2(-buttonSize.x * 0.30f, 0f));
                label = CreateCenteredLabel("Label", parent, labelText, font, fontSize, fg);
                label.rectTransform.anchorMin = new Vector2(0.30f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 1f);
                label.rectTransform.offsetMin = new Vector2(4f, 2f);
                label.rectTransform.offsetMax = new Vector2(-6f, -2f);
            }
            else
            {
                label = CreateCenteredLabel("Label", parent, labelText, font, fontSize, fg);
            }
        }

        private static Image CreateIconImage(string name, Transform parent, Sprite sprite, Color tint, Vector2 size, Vector2 pos)
        {
            GameObject iconObj = new GameObject(name);
            iconObj.transform.SetParent(parent, false);
            RectTransform rt = iconObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = iconObj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateCenteredLabel(string name, Transform parent, string textValue, Font font, int fontSize, Color color)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);
            RectTransform rt = txtObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6f, 4f);
            rt.offsetMax = new Vector2(-6f, -4f);

            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = textValue ?? string.Empty;
            txt.raycastTarget = false;
            return txt;
        }

        private static void GetHoldPalette(CleanSurfaceKind kind, out Color normal, out Color pressed, out Color fg)
        {
            switch (kind)
            {
                case CleanSurfaceKind.ButtonPrimary:
                    normal = CleanUITheme.AmberPrimary;
                    pressed = CleanUITheme.AmberPressed;
                    fg = CleanUITheme.TextOnAmber;
                    break;
                case CleanSurfaceKind.ButtonDanger:
                    normal = CleanUITheme.DangerRed;
                    pressed = CleanUITheme.DangerRedPressed;
                    fg = CleanUITheme.TextPrimary;
                    break;
                case CleanSurfaceKind.ButtonSubtle:
                    normal = CleanUITheme.ButtonSubtle;
                    pressed = CleanUITheme.ButtonSubtlePressed;
                    fg = CleanUITheme.TextPrimary;
                    break;
                default:
                    normal = CleanUITheme.ButtonSecondary;
                    pressed = CleanUITheme.ButtonSecondaryPressed;
                    fg = CleanUITheme.TextPrimary;
                    break;
            }
        }
    }
}
