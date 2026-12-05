using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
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
    /// Generates Milestone 1 & Milestone 2 URP materials, all 18 Part Prefabs (5 Structural + 13 M2 Movement/Control),
    /// PartDataSO assets, PartCatalog_M1, and the playable Workshop_Test.unity scene wired to Art & Audio assets.
    /// </summary>
    public static class Milestone1ProjectSetup
    {
        private const string ArtTexturesPath = "Assets/_Project/Art/Textures";
        private const string PainterlyTexturesPath = "Assets/_Project/Art/Textures/Painterly";
        private const string ArtModelsPath = "Assets/_Project/Art/Models";
        private const string ArtUiPath = "Assets/_Project/Art/UI";
        private const string AudioPath = "Assets/_Project/Audio";
        private const string MaterialsPath = "Assets/_Project/Materials";
        private const string PrefabsPartsPath = "Assets/_Project/Prefabs/Parts";
        private const string DataPartsPath = "Assets/_Project/Data/Parts";
        private const string DataTraitsPath = "Assets/_Project/Data/Traits";
        private const string CatalogAssetPath = "Assets/_Project/Data/PartCatalog_M1.asset";
        private const string TraitCatalogAssetPath = "Assets/_Project/Data/TraitCatalog_M3.asset";

        private struct PartSpec
        {
            public string AssetFileName;
            public string PrefabFileName;
            public string FbxFileName;
            public string PartId;
            public string DisplayName;
            public PartCategory Category;
            public Vector3 Size;
            public float Mass;
            public int Price;
            public float BreakForce;
            public float BreakTorque;
            public string IconFile;
            public string MaterialName;
            public string JointType;
            public bool IsControlSource;
            public bool IsActuator;
            public string DefaultBinding;
            public bool UseBouncyPhysicsMaterial;
            public string Description;
        }

        [MenuItem("ITGI/Setup Milestone 1-3 Assets Only")]
        public static void BuildAllMilestone1AssetsAndScene()
        {
            MVPProjectSetup.BuildCompleteMvpProject();
        }

        public static void BuildCorePartsTraitsAndMaterials(
            out PartCatalogSO catalog,
            out TraitCatalogSO traitCatalog,
            out Dictionary<string, Material> materials)
        {
            EnsureFolders();
            ConfigureUiSprites();

            materials = CreatePaletteMaterials();
            PhysicsMaterial rubberPhysMat = CreateRubberPhysicsMaterial();
            catalog = CreatePartsAndCatalog(materials, rubberPhysMat);
            traitCatalog = CreateTraitsAndCatalog();
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Project", "Materials");
            EnsureFolder("Assets/_Project", "Prefabs");
            EnsureFolder("Assets/_Project/Prefabs", "Parts");
            EnsureFolder("Assets/_Project", "Data");
            EnsureFolder("Assets/_Project/Data", "Parts");
            EnsureFolder("Assets/_Project/Data", "Traits");
            EnsureFolder("Assets/_Project", "Scenes");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void ConfigureUiSprites()
        {
            string[] uiTextures =
            {
                "Btn_BuildMode.png",
                "Btn_SimulateMode.png",
                "Btn_WiringMode.png",
                "Btn_HardwareStore.png",
                "Btn_BlackMarket.png",
                "Btn_Inventory.png",
                "Icon_DefectWarning.png",
                "Icon_SteelBeam.png",
                "Icon_WoodPlank.png",
                "Icon_MetalPlate.png",
                "Icon_WeightBlock.png",
                "Icon_RubberBumper.png",
                "Icon_SmallWheel.png",
                "Icon_LargeWheel.png",
                "Icon_ElectricMotor.png",
                "Icon_GasEngine.png",
                "Icon_Hinge.png",
                "Icon_Bearing.png",
                "Icon_Spring.png",
                "Icon_Piston.png",
                "Icon_RopeCable.png",
                "Icon_WinchHook.png",
                "Icon_DriverSeat.png",
                "Icon_ControlSwitch.png",
                "Icon_HeadlightHorn.png"
            };

            for (int i = 0; i < uiTextures.Length; i++)
            {
                string path = $"{ArtUiPath}/{uiTextures[i]}";
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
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

                    if (changed)
                    {
                        importer.SaveAndReimport();
                    }
                }
            }
        }

        private static Dictionary<string, Material> CreatePaletteMaterials()
        {
            Shader painterlyShader = Shader.Find("Custom/ITGI/PainterlyWatercolor");
            if (painterlyShader == null)
            {
                painterlyShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            }

            Shader ghostShader = Shader.Find("Custom/ITGI/PainterlyGhost");
            if (ghostShader == null)
            {
                ghostShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            }

            Shader skyboxShader = Shader.Find("Custom/ITGI/StorybookSkybox");
            Shader wireShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Texture2D paperGrain = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PainterlyTexturesPath}/Tex_PaperGrain_Overlay.png");

            Dictionary<string, Material> result = new Dictionary<string, Material>
            {
                ["IndustrialYellow"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_IndustrialYellow", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_YellowPaint.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.78f,
                    shadowWash: new Color(0.62f, 0.54f, 0.56f, 1f)),

                ["WoodPlank"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_WoodPlank", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Wood.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.85f,
                    shadowWash: new Color(0.56f, 0.48f, 0.52f, 1f)),

                ["Charcoal"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_Charcoal", painterlyShader, new Color(0.95f, 0.95f, 0.96f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Rubber.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.72f,
                    shadowWash: new Color(0.45f, 0.46f, 0.56f, 1f)),

                ["SteelGray"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_SteelGray", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.80f,
                    shadowWash: new Color(0.50f, 0.54f, 0.66f, 1f)),

                ["OffWhite"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_OffWhite", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_BuildingCream.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.76f,
                    shadowWash: new Color(0.62f, 0.60f, 0.68f, 1f)),

                ["WarningOrange"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_WarningOrange", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_OrangePaint.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.78f,
                    shadowWash: new Color(0.60f, 0.48f, 0.56f, 1f)),

                ["RustRed"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_RustRed", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_RustRed.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.80f,
                    shadowWash: new Color(0.54f, 0.44f, 0.54f, 1f)),

                // World-Space Triplanar Watercolor Surfaces (zero texture stretching!)
                ["WorkshopFloor"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_WorkshopFloor", painterlyShader, new Color(0.98f, 0.96f, 0.92f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_WorkshopFloor.png", paperGrain,
                    useTriplanar: true, worldTiling: 0.32f, outlineEnabled: false, creaseInk: 0.0f,
                    shadowWash: new Color(0.62f, 0.61f, 0.68f, 1f), paperStrength: 0.28f),

                ["WorkshopWall"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_WorkshopWall", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_BuildingCream.png", paperGrain,
                    useTriplanar: true, worldTiling: 0.22f, outlineEnabled: true, creaseInk: 0.72f,
                    shadowWash: new Color(0.64f, 0.62f, 0.72f, 1f), paperStrength: 0.28f),

                ["TownGrass"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_TownGrass", painterlyShader, new Color(0.72f, 0.82f, 0.54f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Grass.png", paperGrain,
                    useTriplanar: true, worldTiling: 0.09f, outlineEnabled: false, creaseInk: 0.0f,
                    shadowWash: new Color(0.54f, 0.62f, 0.60f, 1f), paperStrength: 0.26f),

                ["TownRoad"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_TownRoad", painterlyShader, new Color(0.95f, 0.93f, 0.90f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Road.png", paperGrain,
                    useTriplanar: true, worldTiling: 0.16f, outlineEnabled: false, creaseInk: 0.65f,
                    shadowWash: new Color(0.56f, 0.56f, 0.66f, 1f), paperStrength: 0.26f),

                ["TownTimber"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_TownTimber", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Wood.png", paperGrain,
                    useTriplanar: true, worldTiling: 0.32f, outlineEnabled: true, creaseInk: 0.80f,
                    shadowWash: new Color(0.54f, 0.46f, 0.52f, 1f)),

                ["TownRoof"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_TownRoof", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_RustRed.png", paperGrain,
                    useTriplanar: true, worldTiling: 0.22f, outlineEnabled: true, creaseInk: 0.76f,
                    shadowWash: new Color(0.54f, 0.44f, 0.56f, 1f)),

                ["TownFoliage"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_TownFoliage", painterlyShader, new Color(0.92f, 0.98f, 0.86f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Grass.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.18f,
                    shadowWash: new Color(0.46f, 0.58f, 0.56f, 1f), outlineWidth: 0.018f),

                ["ShelfRack"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_ShelfRack", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_ShelfRack.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.78f,
                    shadowWash: new Color(0.52f, 0.50f, 0.58f, 1f)),

                ["ComputerScreen"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_ComputerScreen", painterlyShader, new Color(1.04f, 1.04f, 1.02f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_ComputerScreen.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: false, creaseInk: 0.40f,
                    shadowWash: new Color(0.78f, 0.86f, 0.84f, 1f), paperStrength: 0.14f),

                ["GhostValid"] = CreateOrUpdatePainterlyGhostMaterial(
                    "Mat_GhostValid", ghostShader, new Color(0.96f, 0.82f, 0.32f, 0.44f), new Color(0.12f, 0.11f, 0.09f, 0.92f)),

                ["GhostInvalid"] = CreateOrUpdatePainterlyGhostMaterial(
                    "Mat_GhostInvalid", ghostShader, new Color(0.86f, 0.34f, 0.28f, 0.54f), new Color(0.45f, 0.08f, 0.08f, 0.95f)),

                ["WeldHighlight"] = CreateOrUpdatePainterlyGhostMaterial(
                    "Mat_WeldHighlight", ghostShader, new Color(0.98f, 0.74f, 0.22f, 0.45f), new Color(1.00f, 0.88f, 0.42f, 0.95f)),

                // --- Dedicated Blender FBX Painterly Materials (smooth vertex-normal outlines, zero UV-seam creases) ---
                ["MeshSteelGray"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshSteelGray", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.50f, 0.54f, 0.66f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshSteelDark"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshSteelDark", painterlyShader, new Color(0.48f, 0.52f, 0.60f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.36f, 0.40f, 0.52f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshIndustrialYellow"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshIndustrialYellow", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_YellowPaint.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.62f, 0.54f, 0.56f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshChrome"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshChrome", painterlyShader, new Color(1.12f, 1.14f, 1.18f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.60f, 0.65f, 0.78f, 1f), paperStrength: 0.16f,
                    outlineWidth: 0.009f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.003f, outlineMaxWidth: 0.022f),

                ["MeshBrass"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshBrass", painterlyShader, new Color(0.95f, 0.78f, 0.44f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_YellowPaint.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.56f, 0.46f, 0.42f, 1f), paperStrength: 0.20f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.024f),

                ["MeshPaintRed"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshPaintRed", painterlyShader, new Color(1.06f, 0.94f, 0.90f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_RustRed.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.54f, 0.44f, 0.54f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshPaintTeal"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshPaintTeal", painterlyShader, new Color(0.36f, 0.78f, 0.76f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.36f, 0.52f, 0.62f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshRubberDark"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshRubberDark", painterlyShader, new Color(0.92f, 0.92f, 0.95f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Rubber.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.42f, 0.44f, 0.54f, 1f), paperStrength: 0.20f,
                    outlineWidth: 0.011f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.028f),

                ["MeshSeatLeather"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshSeatLeather", painterlyShader, new Color(0.76f, 0.52f, 0.36f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Wood.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.46f, 0.34f, 0.38f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshHeadlightGlass"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshHeadlightGlass", painterlyShader, new Color(1.14f, 1.10f, 0.92f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_BuildingCream.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: false, creaseInk: 0.0f,
                    shadowWash: new Color(0.84f, 0.82f, 0.72f, 1f), paperStrength: 0.12f,
                    outlineWidth: 0.0f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.0f, outlineMaxWidth: 0.0f),

                ["MeshRopeHemp"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshRopeHemp", painterlyShader, new Color(1.06f, 0.94f, 0.72f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Wood.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.62f, 0.54f, 0.48f, 1f), paperStrength: 0.24f,
                    outlineWidth: 0.009f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.003f, outlineMaxWidth: 0.022f),

                ["MeshWoodPlank"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshWoodPlank", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Wood.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.56f, 0.48f, 0.52f, 1f), paperStrength: 0.24f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshTownTimber"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshTownTimber", painterlyShader, new Color(0.84f, 0.72f, 0.62f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Wood.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.50f, 0.42f, 0.48f, 1f), paperStrength: 0.24f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshShelfRack"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshShelfRack", painterlyShader, Color.white,
                    $"{PainterlyTexturesPath}/Tex_Watercolor_ShelfRack.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.52f, 0.50f, 0.58f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshRetroBeige"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshRetroBeige", painterlyShader, new Color(0.96f, 0.92f, 0.82f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_BuildingCream.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.64f, 0.60f, 0.66f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.009f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.003f, outlineMaxWidth: 0.024f),

                ["MeshComputerScreen"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshComputerScreen", painterlyShader, new Color(1.05f, 1.05f, 1.02f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_ComputerScreen.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: false, creaseInk: 0.0f,
                    shadowWash: new Color(0.80f, 0.88f, 0.86f, 1f), paperStrength: 0.14f,
                    outlineWidth: 0.0f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.0f, outlineMaxWidth: 0.0f),

                // --- Counterfeit fake spec sticker sheet (printed face uses Tex_FakeSpecSticker.png) ---
                ["MeshFakeStickerFace"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshFakeStickerFace", painterlyShader, Color.white,
                    "Assets/_Project/Art/Textures/Painterly/Tex_FakeSpecSticker.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: false, creaseInk: 0.0f,
                    shadowWash: new Color(0.72f, 0.72f, 0.70f, 1f), paperStrength: 0.10f,
                    outlineWidth: 0.0f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.0f, outlineMaxWidth: 0.0f),

                ["MeshStickerPaper"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshStickerPaper", painterlyShader, new Color(0.99f, 0.95f, 0.84f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_BuildingCream.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: false, creaseInk: 0.0f,
                    shadowWash: new Color(0.76f, 0.72f, 0.64f, 1f), paperStrength: 0.20f,
                    outlineWidth: 0.0f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.0f, outlineMaxWidth: 0.0f),

                // --- Storybook environment / contraption material slots (12 new Blender models) ---
                ["MeshRoofTile"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshRoofTile", painterlyShader, new Color(1.02f, 0.84f, 0.74f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_RustRed.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.52f, 0.38f, 0.44f, 1f), paperStrength: 0.22f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                ["MeshFoliageGreen"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshFoliageGreen", painterlyShader, new Color(0.74f, 0.94f, 0.68f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Grass.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.12f,
                    shadowWash: new Color(0.42f, 0.56f, 0.50f, 1f), paperStrength: 0.20f,
                    outlineWidth: 0.014f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.005f, outlineMaxWidth: 0.030f),

                ["MeshStoneGray"] = CreateOrUpdatePainterlyMaterial(
                    "Mat_MeshStoneGray", painterlyShader, new Color(0.94f, 0.92f, 0.88f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.0f,
                    shadowWash: new Color(0.60f, 0.58f, 0.56f, 1f), paperStrength: 0.24f,
                    outlineWidth: 0.010f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f),

                // --- Level Density Pass v2 materials (Art-authored PainterlyWatercolor slots + shared alpha cards/decals) ---
                ["MeshRustMetal"] = LoadExistingOrCreatePainterlyMaterial(
                    "Mat_MeshRustMetal", painterlyShader, new Color(0.60f, 0.40f, 0.30f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_RustRed.png", paperGrain,
                    new Color(0.38f, 0.34f, 0.40f, 1f)),

                ["MeshConcreteGray"] = LoadExistingOrCreatePainterlyMaterial(
                    "Mat_MeshConcreteGray", painterlyShader, new Color(0.86f, 0.85f, 0.80f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_Steel.png", paperGrain,
                    new Color(0.52f, 0.54f, 0.58f, 1f)),

                ["MeshSignPaint"] = LoadExistingOrCreatePainterlyMaterial(
                    "Mat_MeshSignPaint", painterlyShader, new Color(1.00f, 0.97f, 0.90f, 1f),
                    $"{PainterlyTexturesPath}/Tex_Watercolor_BuildingCream.png", paperGrain,
                    new Color(0.56f, 0.54f, 0.52f, 1f)),

                ["GrassCard"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_GrassCard", wireShader, $"{ArtTexturesPath}/Tex_GroundGrassPatch.png",
                    new Color(0.66f, 0.84f, 0.46f, 1f), alphaClip: true, cutoff: 0.26f, doubleSided: true),

                ["CloudCard"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_CloudCard", wireShader, $"{ArtTexturesPath}/Tex_Cloud.png",
                    new Color(1.00f, 0.98f, 0.94f, 0.90f), alphaClip: false, cutoff: 0.0f, doubleSided: true),

                ["DecalGrassDark"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_DecalGrassDark", wireShader, $"{ArtTexturesPath}/Tex_GroundGrassPatch.png",
                    new Color(0.52f, 0.68f, 0.38f, 0.60f), alphaClip: false, cutoff: 0.0f, doubleSided: false),

                ["DecalGrassLight"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_DecalGrassLight", wireShader, $"{ArtTexturesPath}/Tex_GroundGrassPatch.png",
                    new Color(0.96f, 0.98f, 0.72f, 0.52f), alphaClip: false, cutoff: 0.0f, doubleSided: false),

                ["DecalDirt"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_DecalDirt", wireShader, $"{ArtTexturesPath}/Tex_GroundDirtPatch.png",
                    new Color(0.74f, 0.58f, 0.42f, 0.72f), alphaClip: false, cutoff: 0.0f, doubleSided: false),

                ["DecalOil"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_DecalOil", wireShader, $"{ArtTexturesPath}/Tex_GroundDirtPatch.png",
                    new Color(0.14f, 0.13f, 0.16f, 0.80f), alphaClip: false, cutoff: 0.0f, doubleSided: false),

                ["DecalRoadWear"] = CreateOrUpdateAlphaCardMaterial(
                    "Mat_DecalRoadWear", wireShader, $"{ArtTexturesPath}/Tex_RoadWear.png",
                    new Color(0.22f, 0.20f, 0.19f, 0.55f), alphaClip: false, cutoff: 0.0f, doubleSided: false, repeatWrap: true),

                ["RoadPaintWhite"] = CreateOrUpdateUnlitMaterial(
                    "Mat_RoadPaintWhite", wireShader, new Color(0.95f, 0.94f, 0.88f, 1f)),

                ["StorybookSkybox"] = CreateOrUpdateSkyboxMaterial(
                    "Mat_StorybookSkybox", skyboxShader, paperGrain),

                ["WireLine"] = CreateOrUpdateUnlitMaterial(
                    "Mat_WireLine", wireShader, new Color(0.14f, 0.12f, 0.10f, 1f)),

                ["WeldIndicator"] = CreateOrUpdateUnlitMaterial(
                    "Mat_WeldIndicator", wireShader, new Color(0.98f, 0.72f, 0.16f, 1f)),

                ["SmokePuff"] = CreateOrUpdateParticleMaterial(
                    "Mat_SmokePuff", $"{ArtTexturesPath}/Tex_SmokePuff.png", new Color(0.42f, 0.41f, 0.44f, 0.78f)),

                ["SparkParticle"] = CreateOrUpdateParticleMaterial(
                    "Mat_SparkParticle", $"{ArtTexturesPath}/Tex_SparkParticle.png", new Color(1.0f, 0.80f, 0.26f, 1f))
            };

            return result;
        }

        private static Material CreateOrUpdatePainterlyMaterial(
            string matName,
            Shader shader,
            Color tint,
            string textureAssetPath,
            Texture2D paperGrain,
            bool useTriplanar,
            float worldTiling,
            bool outlineEnabled,
            float creaseInk,
            Color shadowWash,
            float paperStrength = 0.24f,
            float outlineWidth = 0.014f,
            float outlineSmoothNormal = 0.85f,
            float outlineMinWidth = 0.008f,
            float outlineMaxWidth = 0.055f)
        {
            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (paperGrain != null && mat.HasProperty("_PaperGrainMap")) mat.SetTexture("_PaperGrainMap", paperGrain);
            if (mat.HasProperty("_PaperStrength")) mat.SetFloat("_PaperStrength", paperStrength);
            if (mat.HasProperty("_PaperScale")) mat.SetFloat("_PaperScale", 3.0f);
            if (mat.HasProperty("_UseWorldTriplanar")) mat.SetFloat("_UseWorldTriplanar", useTriplanar ? 1f : 0f);
            if (mat.HasProperty("_WorldTiling")) mat.SetFloat("_WorldTiling", worldTiling);
            if (mat.HasProperty("_LightTint")) mat.SetColor("_LightTint", new Color(1.06f, 1.01f, 0.92f, 1f));
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowWash);
            if (mat.HasProperty("_RampThreshold")) mat.SetFloat("_RampThreshold", 0.08f);
            if (mat.HasProperty("_RampSmoothness")) mat.SetFloat("_RampSmoothness", 0.42f);
            if (mat.HasProperty("_PigmentPoolStrength")) mat.SetFloat("_PigmentPoolStrength", 0.28f);
            if (mat.HasProperty("_BrushWarpStrength")) mat.SetFloat("_BrushWarpStrength", 0.14f);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(1.0f, 0.97f, 0.90f, 1f));
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.14f);
            if (mat.HasProperty("_InkColor")) mat.SetColor("_InkColor", new Color(0.118f, 0.106f, 0.094f, 1f));
            if (mat.HasProperty("_OutlineEnabled")) mat.SetFloat("_OutlineEnabled", outlineEnabled ? 1f : 0f);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineMinWidth")) mat.SetFloat("_OutlineMinWidth", outlineMinWidth);
            if (mat.HasProperty("_OutlineMaxWidth")) mat.SetFloat("_OutlineMaxWidth", outlineMaxWidth);
            if (mat.HasProperty("_OutlineSmoothNormal")) mat.SetFloat("_OutlineSmoothNormal", outlineSmoothNormal);
            if (mat.HasProperty("_OutlineJitter")) mat.SetFloat("_OutlineJitter", 0.08f);
            if (mat.HasProperty("_CreaseInkStrength")) mat.SetFloat("_CreaseInkStrength", creaseInk);
            if (mat.HasProperty("_CreaseInkWidth")) mat.SetFloat("_CreaseInkWidth", 1.65f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static GameObject InstantiateFbxWithPainterlyMaterials(
            string fbxFileName,
            Transform parent,
            Dictionary<string, Material> materials,
            Material fallbackMat,
            bool stripColliders = true)
        {
            string fbxPath = $"{ArtModelsPath}/{fbxFileName}";
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[ITGI Models] Missing Blender FBX model at '{fbxPath}'.");
                return null;
            }

            GameObject wrapper = new GameObject(System.IO.Path.GetFileNameWithoutExtension(fbxFileName));
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = Vector3.zero;
            wrapper.transform.localRotation = Quaternion.identity;
            wrapper.transform.localScale = Vector3.one;

            // Preserve the FBX root transform (Blender single-mesh FBX assets carry a -90 deg X
            // Z-up -> Y-up rotation and optional pivot offset on the root node). Wrapping keeps
            // callers in clean Unity Y-up identity space without tipping the mesh 90 degrees.
            GameObject inst = Object.Instantiate(fbxAsset, wrapper.transform, false);
            inst.name = $"{wrapper.name}_Mesh";

            if (stripColliders)
            {
                Collider[] cols = wrapper.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    Object.DestroyImmediate(cols[i]);
                }
            }

            MeshRenderer[] renderers = wrapper.GetComponentsInChildren<MeshRenderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                MeshRenderer mr = renderers[r];
                Material[] origMats = mr.sharedMaterials;
                int slotCount = origMats != null && origMats.Length > 0 ? origMats.Length : 1;
                Material[] mapped = new Material[slotCount];
                for (int s = 0; s < slotCount; s++)
                {
                    string slotName = origMats != null && s < origMats.Length && origMats[s] != null
                        ? origMats[s].name
                        : string.Empty;
                    mapped[s] = ResolveBlenderSlotMaterial(slotName, materials, fallbackMat);
                }
                mr.sharedMaterials = mapped;
            }

            return wrapper;
        }

        private static Material ResolveBlenderSlotMaterial(
            string slotName,
            Dictionary<string, Material> materials,
            Material fallback)
        {
            if (materials == null) return fallback;

            string clean = (slotName ?? string.Empty).Replace(" (Instance)", string.Empty).Trim();
            int dotIdx = clean.IndexOf('.');
            if (dotIdx > 0)
            {
                clean = clean.Substring(0, dotIdx);
            }

            string key;
            switch (clean)
            {
                case "Mat_SteelGray": key = "MeshSteelGray"; break;
                case "Mat_SteelDark": key = "MeshSteelDark"; break;
                case "Mat_IndustrialYellow": key = "MeshIndustrialYellow"; break;
                case "Mat_Chrome": key = "MeshChrome"; break;
                case "Mat_Brass": key = "MeshBrass"; break;
                case "Mat_PaintRed": key = "MeshPaintRed"; break;
                case "Mat_PaintTeal": key = "MeshPaintTeal"; break;
                case "Mat_RubberDark": key = "MeshRubberDark"; break;
                case "Mat_SeatLeather": key = "MeshSeatLeather"; break;
                case "Mat_HeadlightGlass": key = "MeshHeadlightGlass"; break;
                case "Mat_RopeHemp": key = "MeshRopeHemp"; break;
                case "Mat_WoodPlank": key = "MeshWoodPlank"; break;
                case "Mat_TownTimber": key = "MeshTownTimber"; break;
                case "Mat_ShelfRack": key = "MeshShelfRack"; break;
                case "Mat_RetroBeige": key = "MeshRetroBeige"; break;
                case "Mat_ComputerScreen": key = "MeshComputerScreen"; break;
                case "Mat_FakeSticker_Face": key = "MeshFakeStickerFace"; break;
                case "Mat_Sticker_Paper": key = "MeshStickerPaper"; break;
                case "Mat_RoofTile": key = "MeshRoofTile"; break;
                case "Mat_FoliageGreen": key = "MeshFoliageGreen"; break;
                case "Mat_StoneGray": key = "MeshStoneGray"; break;
                case "Mat_RustMetal": key = "MeshRustMetal"; break;
                case "Mat_ConcreteGray": key = "MeshConcreteGray"; break;
                case "Mat_SignPaint": key = "MeshSignPaint"; break;
                case "Mat_AlphaCard":
                    if (fallback != null && (fallback.name.Contains("CloudCard") || fallback.name.Contains("GrassCard")))
                    {
                        return fallback;
                    }
                    key = "GrassCard";
                    break;
                default:
                    if (materials.TryGetValue(clean, out Material direct) && direct != null) return direct;
                    return fallback ?? (materials.TryGetValue("MeshSteelGray", out Material defMat) ? defMat : null);
            }

            if (materials.TryGetValue(key, out Material resolved) && resolved != null)
            {
                return resolved;
            }

            Material loaded = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsPath}/Mat_{key}.mat");
            if (loaded != null)
            {
                materials[key] = loaded;
                return loaded;
            }

            return fallback;
        }

        public static Bounds ComputeLocalHierarchyBounds(Transform root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool hasAny = false;
            Bounds total = default;
            Matrix4x4 rootWorldToLocal = root.worldToLocalMatrix;

            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null) continue;

                Bounds mb = mesh.bounds;
                Matrix4x4 toRoot = rootWorldToLocal * filters[i].transform.localToWorldMatrix;
                Vector3 min = mb.min;
                Vector3 max = mb.max;

                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    Vector3 corner = new Vector3(
                        ix == 0 ? min.x : max.x,
                        iy == 0 ? min.y : max.y,
                        iz == 0 ? min.z : max.z);
                    Vector3 localCorner = toRoot.MultiplyPoint3x4(corner);
                    if (!hasAny)
                    {
                        total = new Bounds(localCorner, Vector3.zero);
                        hasAny = true;
                    }
                    else
                    {
                        total.Encapsulate(localCorner);
                    }
                }
            }

            return hasAny ? total : new Bounds(Vector3.zero, Vector3.one * 0.4f);
        }

        private static Material CreateOrUpdatePainterlyGhostMaterial(string matName, Shader shader, Color washColor, Color inkColor)
        {
            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", washColor);
            if (mat.HasProperty("_InkColor")) mat.SetColor("_InkColor", inkColor);
            if (mat.HasProperty("_EdgeWidth")) mat.SetFloat("_EdgeWidth", 2.0f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSkyboxMaterial(string matName, Shader shader, Texture2D paperGrain)
        {
            if (shader == null) shader = Shader.Find("Skybox/Procedural") ?? Shader.Find("Universal Render Pipeline/Unlit");
            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (paperGrain != null && mat.HasProperty("_PaperGrainMap"))
            {
                mat.SetTexture("_PaperGrainMap", paperGrain);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateParticleMaterial(string matName, string textureAssetPath, Color color)
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
            {
                particleShader = Shader.Find("Particles/Standard Unlit");
            }
            if (particleShader == null)
            {
                particleShader = Shader.Find("Sprites/Default");
            }

            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(particleShader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = particleShader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateUnlitMaterial(string matName, Shader shader, Color color)
        {
            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadExistingOrCreatePainterlyMaterial(
            string matName,
            Shader shader,
            Color tint,
            string textureAssetPath,
            Texture2D paperGrain,
            Color shadowWash)
        {
            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null && existing.shader != null && existing.shader.name == "Custom/ITGI/PainterlyWatercolor")
            {
                return existing;
            }

            return CreateOrUpdatePainterlyMaterial(
                matName, shader, tint, textureAssetPath, paperGrain,
                useTriplanar: false, worldTiling: 0.35f, outlineEnabled: true, creaseInk: 0.10f,
                shadowWash: shadowWash, paperStrength: 0.26f,
                outlineWidth: 0.011f, outlineSmoothNormal: 0.0f, outlineMinWidth: 0.004f, outlineMaxWidth: 0.026f);
        }

        private static Material CreateOrUpdateAlphaCardMaterial(
            string matName,
            Shader shader,
            string textureAssetPath,
            Color color,
            bool alphaClip,
            float cutoff,
            bool doubleSided,
            bool repeatWrap = false)
        {
            TextureImporter importer = AssetImporter.GetAtPath(textureAssetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                TextureWrapMode desiredWrap = repeatWrap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (importer.wrapMode != desiredWrap) { importer.wrapMode = desiredWrap; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            string assetPath = $"{MaterialsPath}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }

            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", doubleSided ? 0f : 2f);

            if (alphaClip)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static PhysicsMaterial CreateRubberPhysicsMaterial()
        {
            string path = $"{MaterialsPath}/PhysMat_RubberBumper.asset";
            PhysicsMaterial physMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (physMat == null)
            {
                physMat = new PhysicsMaterial("PhysMat_RubberBumper");
                AssetDatabase.CreateAsset(physMat, path);
            }

            physMat.bounciness = 0.75f;
            physMat.dynamicFriction = 0.85f;
            physMat.staticFriction = 0.9f;
            physMat.bounceCombine = PhysicsMaterialCombine.Maximum;
            EditorUtility.SetDirty(physMat);
            return physMat;
        }

        private static PartCatalogSO CreatePartsAndCatalog(
            Dictionary<string, Material> materials,
            PhysicsMaterial rubberPhysMat)
        {
            PartSpec[] specs =
            {
                // --- Milestone 1: 5 Structural Parts ---
                new PartSpec
                {
                    AssetFileName = "Part_SteelBeam.asset",
                    PrefabFileName = "PF_SteelBeam.prefab",
                    FbxFileName = "SM_SteelBeam.fbx",
                    PartId = "steel_beam",
                    DisplayName = "คานเหล็ก",
                    Category = PartCategory.Structural,
                    Size = new Vector3(0.25f, 0.25f, 2.0f),
                    Mass = 12f,
                    Price = 25,
                    BreakForce = 18000f,
                    BreakTorque = 14000f,
                    IconFile = "Icon_SteelBeam.png",
                    MaterialName = "SteelGray",
                    JointType = JointTypeNames.Fixed,
                    Description = "คานเหล็กโครงสร้างแข็งแรงสำหรับทำแชสซีรถ"
                },
                new PartSpec
                {
                    AssetFileName = "Part_WoodPlank.asset",
                    PrefabFileName = "PF_WoodPlank.prefab",
                    FbxFileName = "SM_WoodPlank.fbx",
                    PartId = "wood_plank",
                    DisplayName = "แผ่นไม้",
                    Category = PartCategory.Structural,
                    Size = new Vector3(0.45f, 0.12f, 2.0f),
                    Mass = 4f,
                    Price = 10,
                    BreakForce = 5500f,
                    BreakTorque = 4000f,
                    IconFile = "Icon_WoodPlank.png",
                    MaterialName = "WoodPlank",
                    JointType = JointTypeNames.Fixed,
                    Description = "แผ่นไม้น้ำหนักเบาราคาประหยัด แตกหักง่ายเมื่อรับแรงหนัก"
                },
                new PartSpec
                {
                    AssetFileName = "Part_MetalPlate.asset",
                    PrefabFileName = "PF_MetalPlate.prefab",
                    FbxFileName = "SM_MetalPlate.fbx",
                    PartId = "metal_plate",
                    DisplayName = "แผ่นเหล็ก",
                    Category = PartCategory.Structural,
                    Size = new Vector3(1.5f, 0.12f, 1.5f),
                    Mass = 15f,
                    Price = 30,
                    BreakForce = 22000f,
                    BreakTorque = 18000f,
                    IconFile = "Icon_MetalPlate.png",
                    MaterialName = "OffWhite",
                    JointType = JointTypeNames.Fixed,
                    Description = "แผ่นเหล็กฐานกว้างสำหรับวางเครื่องยนต์ เบาะ และบรรทุกของ"
                },
                new PartSpec
                {
                    AssetFileName = "Part_WeightBlock.asset",
                    PrefabFileName = "PF_WeightBlock.prefab",
                    FbxFileName = "SM_WeightBlock.fbx",
                    PartId = "weight_block",
                    DisplayName = "ก้อนถ่วงน้ำหนัก",
                    Category = PartCategory.Structural,
                    Size = new Vector3(0.75f, 0.75f, 0.75f),
                    Mass = 80f,
                    Price = 40,
                    BreakForce = 25000f,
                    BreakTorque = 20000f,
                    IconFile = "Icon_WeightBlock.png",
                    MaterialName = "Charcoal",
                    JointType = JointTypeNames.Fixed,
                    Description = "ก้อนเหล็กหล่อหนัก 80 กก. ใช้ถ่วงสมดุลจุดศูนย์ถ่วงรถ"
                },
                new PartSpec
                {
                    AssetFileName = "Part_RubberBumper.asset",
                    PrefabFileName = "PF_RubberBumper.prefab",
                    FbxFileName = "SM_RubberBumper.fbx",
                    PartId = "rubber_bumper",
                    DisplayName = "กันชนยาง",
                    Category = PartCategory.Structural,
                    Size = new Vector3(0.9f, 0.4f, 0.4f),
                    Mass = 6f,
                    Price = 20,
                    BreakForce = 12000f,
                    BreakTorque = 9000f,
                    IconFile = "Icon_RubberBumper.png",
                    MaterialName = "WarningOrange",
                    JointType = JointTypeNames.Fixed,
                    UseBouncyPhysicsMaterial = true,
                    Description = "กันชนยางอุตสาหกรรมช่วยซับแรงกระแทก"
                },

                // --- Milestone 2: Wheels (2) ---
                new PartSpec
                {
                    AssetFileName = "Part_SmallWheel.asset",
                    PrefabFileName = "PF_SmallWheel.prefab",
                    FbxFileName = "SM_SmallWheel.fbx",
                    PartId = "small_wheel",
                    DisplayName = "ล้อเล็ก",
                    Category = PartCategory.Wheel,
                    Size = new Vector3(0.32f, 0.64f, 0.64f),
                    Mass = 14f,
                    Price = 35,
                    BreakForce = 18000f,
                    BreakTorque = 15000f,
                    IconFile = "Icon_SmallWheel.png",
                    MaterialName = "Charcoal",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "ล้อขับเคลื่อนขนาดกะทัดรัดพร้อมช่วงล่างและการเลี้ยว"
                },
                new PartSpec
                {
                    AssetFileName = "Part_LargeWheel.asset",
                    PrefabFileName = "PF_LargeWheel.prefab",
                    FbxFileName = "SM_LargeWheel.fbx",
                    PartId = "large_wheel",
                    DisplayName = "ล้อใหญ่",
                    Category = PartCategory.Wheel,
                    Size = new Vector3(0.46f, 1.10f, 1.10f),
                    Mass = 30f,
                    Price = 65,
                    BreakForce = 26000f,
                    BreakTorque = 22000f,
                    IconFile = "Icon_LargeWheel.png",
                    MaterialName = "Charcoal",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "ล้อออฟโรดขนาดใหญ่ แรงบิดสูง ลุยเนินและทางขรุขระได้ดี"
                },

                // --- Milestone 2: Power (2) ---
                new PartSpec
                {
                    AssetFileName = "Part_ElectricMotor.asset",
                    PrefabFileName = "PF_ElectricMotor.prefab",
                    FbxFileName = "SM_ElectricMotor.fbx",
                    PartId = "electric_motor",
                    DisplayName = "มอเตอร์ไฟฟ้า",
                    Category = PartCategory.Power,
                    Size = new Vector3(0.55f, 0.55f, 0.70f),
                    Mass = 18f,
                    Price = 70,
                    BreakForce = 18000f,
                    BreakTorque = 14000f,
                    IconFile = "Icon_ElectricMotor.png",
                    MaterialName = "IndustrialYellow",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "มอเตอร์ไฟฟ้าตอบสนองทันใจ ส่งกำลังนุ่มนวล"
                },
                new PartSpec
                {
                    AssetFileName = "Part_GasEngine.asset",
                    PrefabFileName = "PF_GasEngine.prefab",
                    FbxFileName = "SM_GasEngine.fbx",
                    PartId = "gas_engine",
                    DisplayName = "เครื่องยนต์เบนซิน",
                    Category = PartCategory.Power,
                    Size = new Vector3(0.85f, 0.75f, 0.95f),
                    Mass = 45f,
                    Price = 110,
                    BreakForce = 24000f,
                    BreakTorque = 18000f,
                    IconFile = "Icon_GasEngine.png",
                    MaterialName = "RustRed",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "เครื่องยนต์สันดาปแรงบิดสูง เหมาะสำหรับงานหนักและไต่เนิน"
                },

                // --- Milestone 2: Joints (4) ---
                new PartSpec
                {
                    AssetFileName = "Part_Hinge.asset",
                    PrefabFileName = "PF_Hinge.prefab",
                    FbxFileName = "SM_Hinge.fbx",
                    PartId = "hinge",
                    DisplayName = "บานพับ",
                    Category = PartCategory.Joint,
                    Size = new Vector3(0.36f, 0.24f, 0.36f),
                    Mass = 5f,
                    Price = 25,
                    BreakForce = 14000f,
                    BreakTorque = 12000f,
                    IconFile = "Icon_Hinge.png",
                    MaterialName = "SteelGray",
                    JointType = JointTypeNames.Hinge,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Action1,
                    Description = "บานพับขับเคลื่อนด้วยมอเตอร์สำหรับแขนกลหรือประตูพับ"
                },
                new PartSpec
                {
                    AssetFileName = "Part_Bearing.asset",
                    PrefabFileName = "PF_Bearing.prefab",
                    FbxFileName = "SM_Bearing.fbx",
                    PartId = "bearing",
                    DisplayName = "ตลับลูกปืน",
                    Category = PartCategory.Joint,
                    Size = new Vector3(0.42f, 0.20f, 0.42f),
                    Mass = 6f,
                    Price = 30,
                    BreakForce = 16000f,
                    BreakTorque = 14000f,
                    IconFile = "Icon_Bearing.png",
                    MaterialName = "OffWhite",
                    JointType = JointTypeNames.Hinge,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Action1,
                    Description = "ตลับลูกปืนหมุนลื่นแรงเสียดทานต่ำ ใช้ทำจุดหมุนหรือระบบเลี้ยว"
                },
                new PartSpec
                {
                    AssetFileName = "Part_Spring.asset",
                    PrefabFileName = "PF_Spring.prefab",
                    FbxFileName = "SM_Spring.fbx",
                    PartId = "spring",
                    DisplayName = "สปริง",
                    Category = PartCategory.Joint,
                    Size = new Vector3(0.32f, 0.65f, 0.32f),
                    Mass = 5f,
                    Price = 25,
                    BreakForce = 15000f,
                    BreakTorque = 12000f,
                    IconFile = "Icon_Spring.png",
                    MaterialName = "WarningOrange",
                    JointType = JointTypeNames.Spring,
                    Description = "สปริงขดรับแรงกระแทกสำหรับช่วงล่างแบบยืดหยุ่น"
                },
                new PartSpec
                {
                    AssetFileName = "Part_Piston.asset",
                    PrefabFileName = "PF_Piston.prefab",
                    FbxFileName = "SM_Piston.fbx",
                    PartId = "piston",
                    DisplayName = "กระบอกไฮดรอลิก",
                    Category = PartCategory.Joint,
                    Size = new Vector3(0.36f, 0.85f, 0.36f),
                    Mass = 10f,
                    Price = 55,
                    BreakForce = 18000f,
                    BreakTorque = 14000f,
                    IconFile = "Icon_Piston.png",
                    MaterialName = "IndustrialYellow",
                    JointType = JointTypeNames.Piston,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Action1,
                    Description = "กระบอกไฮดรอลิกยืด-หดสำหรับยกตัวรถหรือดันวัตถุ"
                },

                // --- Milestone 2: Control (2) ---
                new PartSpec
                {
                    AssetFileName = "Part_DriverSeat.asset",
                    PrefabFileName = "PF_DriverSeat.prefab",
                    FbxFileName = "SM_DriverSeat.fbx",
                    PartId = "driver_seat",
                    DisplayName = "เบาะคนขับ",
                    Category = PartCategory.Control,
                    Size = new Vector3(0.75f, 0.95f, 0.85f),
                    Mass = 20f,
                    Price = 60,
                    BreakForce = 20000f,
                    BreakTorque = 16000f,
                    IconFile = "Icon_DriverSeat.png",
                    MaterialName = "Charcoal",
                    JointType = JointTypeNames.Fixed,
                    IsControlSource = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "เบาะควบคุมหลัก ต่อสายไฟไปที่ล้อและมอเตอร์แล้วกด F เพื่อขับ"
                },
                new PartSpec
                {
                    AssetFileName = "Part_ControlSwitch.asset",
                    PrefabFileName = "PF_ControlSwitch.prefab",
                    FbxFileName = "SM_ControlSwitch.fbx",
                    PartId = "control_switch",
                    DisplayName = "สวิตช์ควบคุม",
                    Category = PartCategory.Control,
                    Size = new Vector3(0.34f, 0.34f, 0.34f),
                    Mass = 4f,
                    Price = 25,
                    BreakForce = 12000f,
                    BreakTorque = 10000f,
                    IconFile = "Icon_ControlSwitch.png",
                    MaterialName = "WarningOrange",
                    JointType = JointTypeNames.Fixed,
                    IsControlSource = true,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Toggle,
                    Description = "สวิตช์เปิด-ปิดอุปกรณ์ กด F เพื่อสับคันโยกหรือต่อสายจากเบาะคนขับ"
                },

                // --- Milestone 2: Utility (3) ---
                new PartSpec
                {
                    AssetFileName = "Part_RopeCable.asset",
                    PrefabFileName = "PF_RopeCable.prefab",
                    FbxFileName = "SM_RopeCable.fbx",
                    PartId = "rope_cable",
                    DisplayName = "เชือกสลิง",
                    Category = PartCategory.Utility,
                    Size = new Vector3(0.32f, 0.32f, 0.32f),
                    Mass = 3f,
                    Price = 15,
                    BreakForce = 14000f,
                    BreakTorque = 10000f,
                    IconFile = "Icon_RopeCable.png",
                    MaterialName = "OffWhite",
                    JointType = JointTypeNames.Rope,
                    Description = "เชือกสลิงยึดโยงแบบยืดหยุ่นสำหรับลากจูงหรือแขวนน้ำหนัก"
                },
                new PartSpec
                {
                    AssetFileName = "Part_WinchHook.asset",
                    PrefabFileName = "PF_WinchHook.prefab",
                    FbxFileName = "SM_WinchHook.fbx",
                    PartId = "winch_hook",
                    DisplayName = "รอกกว้าน",
                    Category = PartCategory.Utility,
                    Size = new Vector3(0.55f, 0.50f, 0.55f),
                    Mass = 14f,
                    Price = 75,
                    BreakForce = 22000f,
                    BreakTorque = 16000f,
                    IconFile = "Icon_WinchHook.png",
                    MaterialName = "WarningOrange",
                    JointType = JointTypeNames.Rope,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Winch,
                    Description = "รอกกว้านไฟฟ้าสำหรับดึงเก็บและปล่อยสายสลิง"
                },
                new PartSpec
                {
                    AssetFileName = "Part_HeadlightHorn.asset",
                    PrefabFileName = "PF_HeadlightHorn.prefab",
                    FbxFileName = "SM_HeadlightHorn.fbx",
                    PartId = "headlight_horn",
                    DisplayName = "ไฟหน้าและแตร",
                    Category = PartCategory.Utility,
                    Size = new Vector3(0.45f, 0.35f, 0.45f),
                    Mass = 5f,
                    Price = 30,
                    BreakForce = 12000f,
                    BreakTorque = 9000f,
                    IconFile = "Icon_HeadlightHorn.png",
                    MaterialName = "IndustrialYellow",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Horn,
                    Description = "ไฟหน้าส่องสว่าง (กด L) และแตรลมอุตสาหกรรม (กด H)"
                },

                // --- Non-vehicle contraption & furniture parts (6 new Blender models) ---
                new PartSpec
                {
                    AssetFileName = "Part_FanBlade.asset",
                    PrefabFileName = "PF_FanBlade.prefab",
                    FbxFileName = "SM_FanBlade.fbx",
                    PartId = "fan_blade",
                    DisplayName = "ใบพัดพัดลมยักษ์",
                    Category = PartCategory.Machine,
                    Size = new Vector3(1.80f, 1.80f, 0.45f),
                    Mass = 22f,
                    Price = 120,
                    BreakForce = 20000f,
                    BreakTorque = 16000f,
                    IconFile = "Icon_FanBlade.png",
                    MaterialName = "MeshIndustrialYellow",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "พัดลมโรงนาขนาดใหญ่ ใบพัดหมุนและเป่าลมผลักของจริงเมื่อสับสวิตช์"
                },
                new PartSpec
                {
                    AssetFileName = "Part_SawBlade.asset",
                    PrefabFileName = "PF_SawBlade.prefab",
                    FbxFileName = "SM_SawBlade.fbx",
                    PartId = "saw_blade",
                    DisplayName = "ใบเลื่อยวงเดือน",
                    Category = PartCategory.Machine,
                    Size = new Vector3(1.10f, 1.10f, 0.30f),
                    Mass = 18f,
                    Price = 110,
                    BreakForce = 18000f,
                    BreakTorque = 14000f,
                    IconFile = "Icon_SawBlade.png",
                    MaterialName = "MeshSteelGray",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "ใบเลื่อยวงเดือนโรงช่าง หมุนความเร็วสูงเมื่อสับสวิตช์ควบคุม"
                },
                new PartSpec
                {
                    AssetFileName = "Part_RocketThruster.asset",
                    PrefabFileName = "PF_RocketThruster.prefab",
                    FbxFileName = "SM_RocketThruster.fbx",
                    PartId = "rocket_thruster",
                    DisplayName = "ท่อจรวด DIY",
                    Category = PartCategory.Machine,
                    Size = new Vector3(0.55f, 0.90f, 0.55f),
                    Mass = 20f,
                    Price = 150,
                    BreakForce = 22000f,
                    BreakTorque = 17000f,
                    IconFile = "Icon_RocketThruster.png",
                    MaterialName = "MeshPaintRed",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Throttle,
                    Description = "ท่อจรวดทำมือ จุดติดแล้วดันแรงตามแกน +Y ของท่อ พร้อมเปลวไฟและประกาย"
                },
                new PartSpec
                {
                    AssetFileName = "Part_CargoCrate.asset",
                    PrefabFileName = "PF_CargoCrate.prefab",
                    FbxFileName = "SM_CargoCrate.fbx",
                    PartId = "cargo_crate",
                    DisplayName = "ลังขนของ",
                    Category = PartCategory.Furniture,
                    Size = new Vector3(0.90f, 0.80f, 0.90f),
                    Mass = 26f,
                    Price = 60,
                    BreakForce = 16000f,
                    BreakTorque = 12000f,
                    IconFile = "Icon_CargoCrate.png",
                    MaterialName = "MeshWoodPlank",
                    JointType = JointTypeNames.Fixed,
                    Description = "ลังไม้ใส่ของสำหรับขนย้ายหรือถ่วงน้ำหนักโครงสร้าง"
                },
                new PartSpec
                {
                    AssetFileName = "Part_TableFrame.asset",
                    PrefabFileName = "PF_TableFrame.prefab",
                    FbxFileName = "SM_TableFrame.fbx",
                    PartId = "table_frame",
                    DisplayName = "โครงโต๊ะช่าง",
                    Category = PartCategory.Furniture,
                    Size = new Vector3(1.60f, 0.90f, 0.80f),
                    Mass = 20f,
                    Price = 55,
                    BreakForce = 15000f,
                    BreakTorque = 11000f,
                    IconFile = "Icon_TableFrame.png",
                    MaterialName = "MeshTownTimber",
                    JointType = JointTypeNames.Fixed,
                    Description = "โครงโต๊ะทำงานช่าง ใช้เป็นฐานวางโคมไฟหรือเครื่องจักรได้"
                },
                new PartSpec
                {
                    AssetFileName = "Part_LampBulb.asset",
                    PrefabFileName = "PF_LampBulb.prefab",
                    FbxFileName = "SM_LampBulb.fbx",
                    PartId = "lamp_bulb",
                    DisplayName = "โคมไฟโรงช่าง",
                    Category = PartCategory.Machine,
                    Size = new Vector3(0.45f, 0.60f, 0.45f),
                    Mass = 6f,
                    Price = 45,
                    BreakForce = 9000f,
                    BreakTorque = 7000f,
                    IconFile = "Icon_LampBulb.png",
                    MaterialName = "MeshIndustrialYellow",
                    JointType = JointTypeNames.Fixed,
                    IsActuator = true,
                    DefaultBinding = InputBindings.Toggle,
                    Description = "โคมไฟโรงช่าง เปิด-ปิดแสงไฟและหลอดสว่างด้วยสวิตช์ควบคุม"
                }
            };

            List<PartDataSO> createdParts = new List<PartDataSO>();

            for (int i = 0; i < specs.Length; i++)
            {
                PartSpec spec = specs[i];
                GameObject prefab = CreateOrUpdatePartPrefab(
                    spec,
                    materials,
                    spec.UseBouncyPhysicsMaterial ? rubberPhysMat : null);

                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtUiPath}/{spec.IconFile}");
                string soPath = $"{DataPartsPath}/{spec.AssetFileName}";
                PartDataSO so = AssetDatabase.LoadAssetAtPath<PartDataSO>(soPath);
                if (so == null)
                {
                    so = ScriptableObject.CreateInstance<PartDataSO>();
                    AssetDatabase.CreateAsset(so, soPath);
                }

                so.ConfigureRuntime(
                    spec.PartId,
                    spec.DisplayName,
                    spec.Category,
                    prefab,
                    icon,
                    spec.Size,
                    spec.Mass,
                    spec.Price,
                    spec.BreakForce,
                    spec.BreakTorque,
                    weldable: true,
                    desc: spec.Description,
                    jointType: spec.JointType,
                    controlSource: spec.IsControlSource,
                    actuator: spec.IsActuator,
                    bindingName: spec.DefaultBinding);

                EditorUtility.SetDirty(so);
                createdParts.Add(so);
            }

            PartCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PartCatalogSO>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PartCatalogSO>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.SetParts(createdParts);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static TraitCatalogSO CreateTraitsAndCatalog()
        {
            List<HiddenTraitSO> createdTraits = new List<HiddenTraitSO>
            {
                CreateOrUpdateTrait(
                    "Trait_Overheat.asset",
                    "trait_overheat",
                    "Overheat",
                    HiddenTraitType.Overheat,
                    positive: false,
                    desc: "Builds heat under load -> smokes & hisses -> torque drops and temporarily stalls.",
                    torqueMult: 1f,
                    breakForceMult: 1f,
                    breakTorqueMult: 1f,
                    cueThresh: 0.35f,
                    critThresh: 0.85f,
                    heatRate: 0.48f,
                    coolRate: 0.22f,
                    weight: 1.2f,
                    categories: new[] { PartCategory.Power, PartCategory.Wheel, PartCategory.Joint, PartCategory.Utility }),

                CreateOrUpdateTrait(
                    "Trait_LooseBolt.asset",
                    "trait_loose_bolt",
                    "Loose Bolt",
                    HiddenTraitType.LooseBolt,
                    positive: false,
                    desc: "Vibration loosens fasteners -> rattling cues & wobble -> joint breakForce degrades until bolts shear.",
                    torqueMult: 1f,
                    breakForceMult: 0.9f,
                    breakTorqueMult: 0.9f,
                    cueThresh: 0.35f,
                    critThresh: 0.90f,
                    looseRate: 0.30f,
                    weight: 1.2f,
                    categories: new[] { PartCategory.Structural, PartCategory.Joint, PartCategory.Wheel, PartCategory.Power, PartCategory.Control, PartCategory.Utility }),

                CreateOrUpdateTrait(
                    "Trait_Brittle.asset",
                    "trait_brittle",
                    "Brittle",
                    HiddenTraitType.Brittle,
                    positive: false,
                    desc: "Micro-fractured alloy (-70% joint break strength). Emits sparks and snaps easily on impact.",
                    torqueMult: 1f,
                    breakForceMult: 0.30f,
                    breakTorqueMult: 0.30f,
                    cueThresh: 0.25f,
                    critThresh: 0.80f,
                    weight: 1.2f,
                    categories: new[] { PartCategory.Structural, PartCategory.Joint, PartCategory.Wheel, PartCategory.Utility }),

                CreateOrUpdateTrait(
                    "Trait_WheelMisalignment.asset",
                    "trait_wheel_misalignment",
                    "Wheel Misalignment",
                    HiddenTraitType.WheelMisalignment,
                    positive: false,
                    desc: "Bent axle pulls steering off-center with uneven rolling drag and steering wobble.",
                    torqueMult: 0.92f,
                    breakForceMult: 1f,
                    breakTorqueMult: 1f,
                    cueThresh: 0.30f,
                    critThresh: 0.85f,
                    steerBias: 9.5f,
                    wobbleAmp: 4.5f,
                    dragTorque: 115f,
                    weight: 1.8f,
                    categories: new[] { PartCategory.Wheel }),

                CreateOrUpdateTrait(
                    "Trait_OverSpec.asset",
                    "trait_over_spec",
                    "Over-Spec",
                    HiddenTraitType.OverSpec,
                    positive: true,
                    desc: "Lucky black-market gem! Boosts actuator power (+45%) and structural break tolerance (+35%).",
                    torqueMult: 1.45f,
                    breakForceMult: 1.35f,
                    breakTorqueMult: 1.35f,
                    cueThresh: 0.40f,
                    critThresh: 0.95f,
                    weight: 0.75f,
                    categories: new[] { PartCategory.Structural, PartCategory.Joint, PartCategory.Wheel, PartCategory.Power, PartCategory.Control, PartCategory.Utility })
            };

            TraitCatalogSO traitCatalog = AssetDatabase.LoadAssetAtPath<TraitCatalogSO>(TraitCatalogAssetPath);
            if (traitCatalog == null)
            {
                traitCatalog = ScriptableObject.CreateInstance<TraitCatalogSO>();
                AssetDatabase.CreateAsset(traitCatalog, TraitCatalogAssetPath);
            }

            traitCatalog.SetTraits(createdTraits);
            EditorUtility.SetDirty(traitCatalog);
            return traitCatalog;
        }

        private static HiddenTraitSO CreateOrUpdateTrait(
            string fileName,
            string id,
            string label,
            HiddenTraitType type,
            bool positive,
            string desc,
            float torqueMult = 1f,
            float breakForceMult = 1f,
            float breakTorqueMult = 1f,
            float cueThresh = 0.35f,
            float critThresh = 0.85f,
            float heatRate = 0.45f,
            float coolRate = 0.22f,
            float looseRate = 0.28f,
            float steerBias = 9.5f,
            float wobbleAmp = 4.5f,
            float dragTorque = 110f,
            float weight = 1f,
            PartCategory[] categories = null)
        {
            string path = $"{DataTraitsPath}/{fileName}";
            HiddenTraitSO asset = AssetDatabase.LoadAssetAtPath<HiddenTraitSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HiddenTraitSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.ConfigureRuntime(
                id,
                label,
                type,
                positive,
                desc,
                torqueMult,
                breakForceMult,
                breakTorqueMult,
                cueThresh,
                critThresh,
                heatRate,
                coolRate,
                looseRate,
                steerBias,
                wobbleAmp,
                dragTorque,
                weight,
                categories);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateOrUpdatePartPrefab(
            PartSpec spec,
            Dictionary<string, Material> materials,
            PhysicsMaterial physMat)
        {
            string prefabPath = $"{PrefabsPartsPath}/{spec.PrefabFileName}";
            GameObject root = new GameObject(spec.PartId);

            BoxCollider boxCol = root.AddComponent<BoxCollider>();
            boxCol.size = spec.Size;
            if (physMat != null)
            {
                boxCol.sharedMaterial = physMat;
            }

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = spec.Mass;
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            root.AddComponent<ContraptionPart>();

            Material primaryMat = materials[spec.MaterialName];
            BuildPartVisualsAndComponents(root, boxCol, spec, primaryMat, materials);

            // Fit BoxCollider cleanly to the actual Blender FBX bounds
            Bounds fbxBounds = ComputeLocalHierarchyBounds(root.transform);
            boxCol.center = fbxBounds.center;
            boxCol.size = new Vector3(
                Mathf.Max(0.14f, fbxBounds.size.x),
                Mathf.Max(0.14f, fbxBounds.size.y),
                Mathf.Max(0.14f, fbxBounds.size.z));
            Debug.Log($"[ITGI Models] Wired {spec.PrefabFileName} <- {spec.FbxFileName} | BoundsSize=({fbxBounds.size.x:F2}, {fbxBounds.size.y:F2}, {fbxBounds.size.z:F2}) Center=({fbxBounds.center.x:F2}, {fbxBounds.center.y:F2}, {fbxBounds.center.z:F2})");

            GameLayers.SetLayerRecursively(root, GameLayers.BuildPreview);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void BuildPartVisualsAndComponents(
            GameObject root,
            BoxCollider proxyCollider,
            PartSpec spec,
            Material primaryMat,
            Dictionary<string, Material> materials)
        {
            switch (spec.PartId)
            {
                case "small_wheel":
                case "large_wheel":
                {
                    bool isLarge = spec.PartId == "large_wheel";
                    float radius = isLarge ? 0.55f : 0.32f;
                    float suspension = isLarge ? 0.30f : 0.25f;

                    WheelCollider wc = root.AddComponent<WheelCollider>();
                    wc.radius = radius;
                    wc.suspensionDistance = suspension;
                    wc.forceAppPointDistance = 0.05f;
                    wc.mass = spec.Mass;
                    JointSpring stableSpring = wc.suspensionSpring;
                    stableSpring.spring = 3000f;
                    stableSpring.damper = stableSpring.spring * 0.32f;
                    stableSpring.targetPosition = 0.85f;
                    wc.suspensionSpring = stableSpring;
                    wc.enabled = false;

                    GameObject wheelPivot = new GameObject("WheelMeshPivot");
                    wheelPivot.transform.SetParent(root.transform, false);

                    GameObject fbxWheel = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, wheelPivot.transform, materials, primaryMat);
                    if (fbxWheel != null)
                    {
                        Bounds wb = ComputeLocalHierarchyBounds(wheelPivot.transform);
                        // Ensure axle width is along local X for WheelCollider rotation
                        if (wb.size.z < wb.size.x * 0.85f)
                        {
                            fbxWheel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                            wb = ComputeLocalHierarchyBounds(wheelPivot.transform);
                        }
                        float measuredRadius = Mathf.Max(0.22f, Mathf.Max(wb.size.y, wb.size.z) * 0.5f);
                        radius = measuredRadius;
                        wc.radius = radius;
                    }
                    else
                    {
                        float width = isLarge ? 0.44f : 0.30f;
                        CreateVisualPrimitive("Tire", PrimitiveType.Cylinder, wheelPivot.transform,
                            Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(radius * 2f, width * 0.5f, radius * 2f), materials["Charcoal"]);
                    }

                    WheelActuator wa = root.AddComponent<WheelActuator>();
                    wa.Configure(
                        wc,
                        wheelPivot.transform,
                        proxyCollider,
                        motorTorque: isLarge ? 950f : 550f,
                        brakeTorque: isLarge ? 1400f : 900f,
                        steerAngle: 32f,
                        radius: radius,
                        suspension: suspension,
                        allowSteer: true);
                    break;
                }

                case "electric_motor":
                case "gas_engine":
                {
                    bool isGas = spec.PartId == "gas_engine";
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("MotorBody", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, primaryMat);
                    }

                    AudioSource src = AddPartAudioSource(root);
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                        isGas ? $"{AudioPath}/SFX_GasEngine.wav" : $"{AudioPath}/SFX_ElectricMotor.wav");

                    MotorActuator motor = root.AddComponent<MotorActuator>();
                    motor.Configure(
                        isGas ? MotorKind.Gas : MotorKind.Electric,
                        torque: isGas ? 680f : 360f,
                        driveForce: isGas ? 780f : 440f,
                        rpm: isGas ? 3600f : 1600f,
                        ramp: isGas ? 3.2f : 8.5f,
                        source: src,
                        clip: clip);
                    break;
                }

                case "hinge":
                case "bearing":
                {
                    bool isBearing = spec.PartId == "bearing";
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("BasePlate", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, primaryMat);
                    }

                    HingeActuator ha = root.AddComponent<HingeActuator>();
                    ha.Configure(freeBearing: isBearing, motorVelocity: isBearing ? 240f : 150f, force: 1400f);
                    break;
                }

                case "spring":
                {
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("CoilCore", PrimitiveType.Cylinder, root.transform, Vector3.zero, Quaternion.identity, spec.Size, materials["WarningOrange"]);
                    }
                    break;
                }

                case "piston":
                {
                    GameObject fbxPiston = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat);
                    Transform rodTransform = FindChildByKeyword(fbxPiston != null ? fbxPiston.transform : null, "rod", "plunger", "shaft");

                    AudioSource src = AddPartAudioSource(root);
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Piston.wav");

                    PistonActuator pa = root.AddComponent<PistonActuator>();
                    pa.Configure(rodTransform, extension: 1.2f, speed: 1.8f, source: src, clip: clip);
                    break;
                }

                case "rope_cable":
                case "winch_hook":
                {
                    bool isPassive = spec.PartId == "rope_cable";
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("DrumBody", PrimitiveType.Cylinder, root.transform, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), spec.Size, primaryMat);
                    }

                    LineRenderer lr = root.AddComponent<LineRenderer>();
                    lr.useWorldSpace = true;
                    lr.startWidth = 0.045f;
                    lr.endWidth = 0.045f;
                    lr.sharedMaterial = materials["WireLine"];
                    lr.enabled = false;

                    AudioSource src = AddPartAudioSource(root);
                    AudioClip clip = isPassive ? null : AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Winch.wav");

                    WinchActuator wa = root.AddComponent<WinchActuator>();
                    wa.Configure(isPassive, minLen: 0.45f, maxLen: 12f, startLen: 3.5f, speed: 2.5f, lineRenderer: lr, source: src, clip: clip);
                    break;
                }

                case "driver_seat":
                {
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("SeatCushion", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, materials["Charcoal"]);
                    }

                    GameObject eyeAnchor = new GameObject("DriverEyeAnchor");
                    eyeAnchor.transform.SetParent(root.transform, false);
                    eyeAnchor.transform.localPosition = new Vector3(0f, 0.85f, 0.05f);

                    SeatController seat = root.AddComponent<SeatController>();
                    seat.ConfigureEyeAnchor(eyeAnchor.transform);
                    break;
                }

                case "control_switch":
                {
                    GameObject fbxSwitch = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat);
                    Transform leverTransform = FindChildByKeyword(fbxSwitch != null ? fbxSwitch.transform : null, "lever", "handle", "toggle");

                    AudioSource src = AddPartAudioSource(root);
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_SwitchClick.wav");

                    ControlSwitchController sw = root.AddComponent<ControlSwitchController>();
                    sw.Configure(leverTransform, src, clip);
                    break;
                }

                case "headlight_horn":
                {
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("Housing", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, materials["IndustrialYellow"]);
                    }

                    GameObject lightObj = new GameObject("HeadlightSpot");
                    lightObj.transform.SetParent(root.transform, false);
                    lightObj.transform.localPosition = new Vector3(0f, 0f, spec.Size.z * 0.55f);
                    Light spot = lightObj.AddComponent<Light>();
                    spot.type = LightType.Spot;
                    spot.range = 28f;
                    spot.spotAngle = 55f;
                    spot.intensity = 6f;
                    spot.color = new Color(1f, 0.96f, 0.82f);
                    spot.enabled = false;

                    AudioSource src = AddPartAudioSource(root);
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/SFX_Horn.wav");

                    HornLightActuator hornLight = root.AddComponent<HornLightActuator>();
                    hornLight.Configure(spot, src, clip);
                    break;
                }

                case "fan_blade":
                {
                    GameObject fbxFan = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat);
                    Transform rotorTransform;
                    if (fbxFan != null)
                    {
                        // Upright SM_FanBlade stands in the XY plane (0.91 x 0.91 x 0.21) with built-in blades:
                        // spin around local +Z and blow forward along local +Z.
                        rotorTransform = fbxFan.transform;
                    }
                    else
                    {
                        CreateVisualPrimitive("FanFrame", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, primaryMat);
                        GameObject rotor = new GameObject("FanRotor");
                        rotor.transform.SetParent(root.transform, false);
                        rotorTransform = rotor.transform;
                    }

                    FanActuator fan = root.AddComponent<FanActuator>();
                    fan.Configure(rotorTransform, rpm: 620f, force: 1100f, range: 6.5f, radius: 2.4f,
                        spinAxis: Vector3.forward, blowAxis: Vector3.forward);
                    break;
                }

                case "saw_blade":
                {
                    GameObject fbxSaw = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat);
                    if (fbxSaw == null)
                    {
                        CreateVisualPrimitive("SawDisc", PrimitiveType.Cylinder, root.transform, Vector3.zero,
                            Quaternion.Euler(90f, 0f, 0f), new Vector3(1.0f, 0.05f, 1.0f), materials["MeshSteelGray"]);
                    }

                    // Upright SM_SawBlade stands in the XY plane (0.76 x 0.73 x 0.14) -> spin around local +Z.
                    SawActuator saw = root.AddComponent<SawActuator>();
                    saw.Configure(fbxSaw != null ? fbxSaw.transform : root.transform, rpm: 2900f, axis: Vector3.forward);
                    break;
                }

                case "rocket_thruster":
                {
                    GameObject fbxRocket = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat);
                    if (fbxRocket == null)
                    {
                        CreateVisualPrimitive("ThrusterTube", PrimitiveType.Cylinder, root.transform, Vector3.zero,
                            Quaternion.identity, spec.Size, primaryMat);
                    }

                    // Upright SM_RocketThruster stands vertically along +Y (0.43 x 0.84 x 0.46):
                    // nozzle bell sits at min.y (-Y), thrust pushes upward along +Y.
                    Bounds rocketBounds = ComputeLocalHierarchyBounds(root.transform);
                    Vector3 nozzle = new Vector3(rocketBounds.center.x, rocketBounds.min.y - 0.02f, rocketBounds.center.z);
                    ParticleSystem flame = CreateFlameVfx(root.transform, nozzle, materials["SparkParticle"]);
                    Light glow = CreateFireLight(root.transform, nozzle);

                    RocketThrusterActuator rocket = root.AddComponent<RocketThrusterActuator>();
                    rocket.Configure(thrust: 2600f, flame: flame, glowLight: glow, axis: Vector3.up);
                    break;
                }

                case "lamp_bulb":
                {
                    GameObject fbxLamp = InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat);
                    if (fbxLamp == null)
                    {
                        CreateVisualPrimitive("LampShell", PrimitiveType.Sphere, root.transform, Vector3.zero,
                            Quaternion.identity, spec.Size, primaryMat);
                    }

                    // Upright SM_LampBulb hangs from +Y loop with the conical shade above and the glass bulb near min.y.
                    Bounds lampBounds = ComputeLocalHierarchyBounds(root.transform);
                    Vector3 bulbCenter = new Vector3(lampBounds.center.x, lampBounds.min.y + lampBounds.size.y * 0.20f, lampBounds.center.z);

                    GameObject lightObj = new GameObject("LampPointLight");
                    lightObj.transform.SetParent(root.transform, false);
                    lightObj.transform.localPosition = new Vector3(lampBounds.center.x, lampBounds.min.y - 0.08f, lampBounds.center.z);
                    Light pointLight = lightObj.AddComponent<Light>();
                    pointLight.type = LightType.Point;
                    pointLight.range = 9f;
                    pointLight.intensity = 0f;
                    pointLight.color = new Color(1f, 0.93f, 0.72f);
                    pointLight.shadows = LightShadows.Soft;
                    pointLight.enabled = false;

                    GameObject bulbGlow = CreateVisualPrimitive("BulbGlow", PrimitiveType.Sphere, root.transform, bulbCenter,
                        Quaternion.identity, Vector3.one * Mathf.Max(0.09f, lampBounds.size.x * 0.30f), materials["MeshHeadlightGlass"]);

                    LampActuator lamp = root.AddComponent<LampActuator>();
                    lamp.Configure(pointLight, bulbGlow.GetComponent<Renderer>());
                    break;
                }

                case "cargo_crate":
                case "table_frame":
                {
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("FurnitureBody", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, primaryMat);
                    }
                    break;
                }

                default:
                {
                    if (InstantiateFbxWithPainterlyMaterials(spec.FbxFileName, root.transform, materials, primaryMat) == null)
                    {
                        CreateVisualPrimitive("VisualMesh", PrimitiveType.Cube, root.transform, Vector3.zero, Quaternion.identity, spec.Size, primaryMat);
                    }
                    break;
                }
            }
        }

        private static ParticleSystem CreateFlameVfx(Transform parent, Vector3 localPos, Material particleMat)
        {
            GameObject vfxObj = new GameObject("RocketFlameVfx");
            vfxObj.transform.SetParent(parent, false);
            vfxObj.transform.localPosition = localPos;
            vfxObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.38f;
            main.startSpeed = 3.2f;
            main.startSize = 0.28f;
            main.startColor = new Color(1f, 0.72f, 0.28f, 0.9f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 90f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.12f;

            ParticleSystem.ColorOverLifetimeModule colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.94f, 0.62f), 0f),
                    new GradientColorKey(new Color(1f, 0.48f, 0.14f), 0.55f),
                    new GradientColorKey(new Color(0.35f, 0.33f, 0.33f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = gradient;

            ParticleSystemRenderer renderer = vfxObj.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && particleMat != null)
            {
                renderer.sharedMaterial = particleMat;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static Light CreateFireLight(Transform parent, Vector3 localPos)
        {
            GameObject lightObj = new GameObject("RocketThrustLight");
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = localPos + Vector3.down * 0.15f;

            Light fire = lightObj.AddComponent<Light>();
            fire.type = LightType.Point;
            fire.range = 7f;
            fire.intensity = 0f;
            fire.color = new Color(1f, 0.66f, 0.28f);
            fire.enabled = false;
            return fire;
        }

        private static Transform FindChildByKeyword(Transform root, params string[] keywords)
        {
            if (root == null || keywords == null || keywords.Length == 0) return null;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == root) continue;
                string lower = children[i].name.ToLowerInvariant();
                for (int k = 0; k < keywords.Length; k++)
                {
                    if (lower.Contains(keywords[k]))
                    {
                        return children[i];
                    }
                }
            }
            return null;
        }

        private static GameObject CreateVisualPrimitive(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject visual = GameObject.CreatePrimitive(primitiveType);
            visual.name = name;
            Collider col = visual.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = localPos;
            visual.transform.localRotation = localRot;
            visual.transform.localScale = localScale;

            MeshRenderer mr = visual.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }
            return visual;
        }

        private static AudioSource AddPartAudioSource(GameObject host)
        {
            AudioSource src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0.7f;
            src.maxDistance = 30f;
            return src;
        }
    }
}
