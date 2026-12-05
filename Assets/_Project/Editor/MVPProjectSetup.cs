using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Gameplay.World;
using ITGI.Simulation;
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
    /// Phase 1 MVP Project Setup (Milestones 4-6 + Clean HUD Redesign):
    /// - Configures M4-M6 Sprites (including 9-slice UI_PanelRounded.png)
    /// - Creates 6 Modular ContractSO assets + ContractCatalog_M5.asset
    /// - Generates the clean, uncluttered HUD + Shop/Inventory/Contracts/Result/Dispute modals
    /// - Generates Town_Greybox_MVP.unity (~1x1 km town with Workshop, Stores, Hazards & 4 Delivery Zones)
    /// - Keeps Workshop_Test.unity synced with the exact same clean HUD & M1-M6 systems
    /// </summary>
    public static class MVPProjectSetup
    {
        private const string ArtUiPath = "Assets/_Project/Art/UI";
        private const string AudioPath = "Assets/_Project/Audio";
        private const string DataContractsPath = "Assets/_Project/Data/Contracts";
        private const string ContractCatalogPath = "Assets/_Project/Data/ContractCatalog_M5.asset";
        private const string TownScenePath = "Assets/_Project/Scenes/Town_Greybox_MVP.unity";
        private const string WorkshopScenePath = "Assets/_Project/Scenes/Workshop_Test.unity";

        [MenuItem("ITGI/Setup Complete Phase 1 MVP (M1-M6 Assets, Clean HUD, Town 1x1km & Workshop)")]
        public static void BuildCompleteMvpProject()
        {
            Debug.Log("[ITGI MVP Setup] Building complete Phase 1 MVP (M1-M6)...");

            // 1. Ensure M1-M3 assets (18 parts, 5 traits, materials, prefabs) are up-to-date.
            Milestone1ProjectSetup.BuildCorePartsTraitsAndMaterials(
                out PartCatalogSO partCatalog,
                out TraitCatalogSO traitCatalog,
                out Dictionary<string, Material> materials);

            // 2. Import M4-M6 UI sprites including 9-slice rounded panel.
            ConfigureM4ToM6UiSprites();

            // 3. Create 6 modular ContractSO assets + ContractCatalog_M5.
            ContractCatalogSO contractCatalog = CreateContractsAndCatalog();

            // 4. Build Workshop_Test.unity (clean HUD + all M1-M6 systems + 1 local Delivery Zone for tests).
            BuildScene(WorkshopScenePath, isFullTownMap: false, partCatalog, traitCatalog, contractCatalog, materials);

            // 5. Build Town_Greybox_MVP.unity (~1x1 km Town with Workshop, Stores, Hazards, 4 Delivery Zones).
            BuildScene(TownScenePath, isFullTownMap: true, partCatalog, traitCatalog, contractCatalog, materials);

            // 6. Build MainMenu.unity (Scene 0) & Diegetic Vehicle_Sandbox.unity (Scene 1).
            VehicleSandboxSetup.BuildMainMenuScene(partCatalog, materials);
            VehicleSandboxSetup.BuildVehicleSandboxScene(partCatalog, materials, traitCatalog, contractCatalog);

            // 7. Register MainMenu (Scene 0), Vehicle_Sandbox (Scene 1), Town_Greybox_MVP (Scene 2), Workshop_Test (Scene 3).
            VehicleSandboxSetup.RegisterBuildSettingsWithMainMenuFirst();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ITGI MVP Setup] Complete! Parts={partCatalog.Count}, Traits={traitCatalog.Count}, Contracts={contractCatalog.Count}");
        }

        private static void ConfigureM4ToM6UiSprites()
        {
            string[] sprites =
            {
                "Btn_Contracts.png",
                "Btn_Help.png",
                "Icon_Money.png",
                "Icon_Reputation.png",
                "Icon_Heat.png",
                "Icon_DeliveryZone.png",
                "Icon_ContractPass.png",
                "Icon_ContractFail.png",
                "UI_PanelRounded.png",
                "UI_ButtonWatercolor.png",
                "Btn_BuildMode.png",
                "Btn_SimulateMode.png"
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

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        /// <summary>Rebuilds/refreshes ContractCatalog_M5.asset (9 contracts) without touching other scenes.</summary>
        public static ContractCatalogSO RebuildContractCatalog()
        {
            ContractCatalogSO catalog = CreateContractsAndCatalog();
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static ContractCatalogSO CreateContractsAndCatalog()
        {
            if (!AssetDatabase.IsValidFolder(DataContractsPath))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Contracts");
            }

            List<ContractSO> list = new List<ContractSO>
            {
                CreateOrUpdateContract(
                    "Contract_01_MainStreetExpress.asset",
                    "contract_01_dock_run",
                    "ส่งด่วนท่าเรือ A",
                    "บริษัทขนส่งท่าเรือ",
                    ContractArchetype.GoalBased,
                    "ขับรถของคุณผ่านลูกระนาดไปส่งให้ถึงจุดส่งของท่าเรือ A",
                    reward: 180, rep: 8, fine: 80, deadline: 3,
                    zoneId: "Zone_DockA", zoneName: "ท่าเรือ A",
                    conditions: new[]
                    {
                        new ConditionSpec("c1_goal", "ไปถึงจุดส่งของท่าเรือ A", ConditionKind.ReachDeliveryZone, 1f, "Zone_DockA", required: true)
                    }),

                CreateOrUpdateContract(
                    "Contract_02_FourWheelInspector.asset",
                    "contract_02_four_wheeler",
                    "ตรวจสภาพรถ 4 ล้อ",
                    "กรมการขนส่งเมือง",
                    ContractArchetype.SpecificationBased,
                    "นำรถที่มีอย่างน้อย 4 ล้อไปส่งที่ท่าเรือ A และทำความเร็วให้ถึง 6 ม./วินาที",
                    reward: 260, rep: 10, fine: 110, deadline: 3,
                    zoneId: "Zone_DockA", zoneName: "ท่าเรือ A",
                    conditions: new[]
                    {
                        new ConditionSpec("c2_goal", "ไปถึงจุดส่งของท่าเรือ A", ConditionKind.ReachDeliveryZone, 1f, "Zone_DockA", required: true),
                        new ConditionSpec("c2_wheels", "ติดล้ออย่างน้อย 4 ล้อ", ConditionKind.MinPartCountByCategory, 4f, category: PartCategory.Wheel, required: true),
                        new ConditionSpec("c2_speed", "ทำความเร็วถึง 6.0 ม./วินาที", ConditionKind.MinTopSpeed, 6f, required: false)
                    }),

                CreateOrUpdateContract(
                    "Contract_03_BridgeFreight.asset",
                    "contract_03_bridge_freight",
                    "ขนของข้ามสะพานแคบ",
                    "โรงหล่อฝั่งตะวันออก",
                    ContractArchetype.SpecificationBased,
                    "ข้ามสะพานไม้แคบไปยังคลังสะพานโดยคุมน้ำหนักรวมไม่เกิน 350 กก.",
                    reward: 340, rep: 12, fine: 140, deadline: 4,
                    zoneId: "Zone_BridgeDepot", zoneName: "คลังสะพาน",
                    conditions: new[]
                    {
                        new ConditionSpec("c3_goal", "ไปถึงคลังสะพาน", ConditionKind.ReachDeliveryZone, 1f, "Zone_BridgeDepot", required: true),
                        new ConditionSpec("c3_mass", "น้ำหนักรวมไม่เกิน 350 กก.", ConditionKind.MaxTotalMass, 350f, required: true),
                        new ConditionSpec("c3_wheels", "ติดล้ออย่างน้อย 4 ล้อ", ConditionKind.MinPartCountByCategory, 4f, category: PartCategory.Wheel, required: false)
                    }),

                CreateOrUpdateContract(
                    "Contract_04_HilltopClimb.asset",
                    "contract_04_hilltop_climb",
                    "ทดสอบแรงขึ้นเนินชัน",
                    "สถานีสื่อสารยอดเขา",
                    ContractArchetype.SpecificationBased,
                    "ขับรถติดเครื่องยนต์ไต่เนินชันไปยังหอคอยยอดเขาให้สำเร็จ",
                    reward: 420, rep: 15, fine: 160, deadline: 4,
                    zoneId: "Zone_HilltopTower", zoneName: "หอคอยยอดเขา",
                    conditions: new[]
                    {
                        new ConditionSpec("c4_goal", "ไปถึงหอคอยยอดเขา", ConditionKind.ReachDeliveryZone, 1f, "Zone_HilltopTower", required: true),
                        new ConditionSpec("c4_power", "ติดชุดต้นกำลังอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Power, required: true),
                        new ConditionSpec("c4_speed", "ทำความเร็วถึง 5.0 ม./วินาที", ConditionKind.MinTopSpeed, 5f, required: false)
                    }),

                CreateOrUpdateContract(
                    "Contract_05_DummyCraneLift.asset",
                    "contract_05_dummy_lift",
                    "ทดสอบเครนยกหุ่นจำลอง",
                    "สำนักงานตรวจความปลอดภัย",
                    ContractArchetype.SituationBased,
                    "ยกรถให้สูงเกิน 2.5 ม. ที่ลานเครนโดยคุมแรงกระแทกไม่เกิน 4.5G และนิ่ง 3 วิ",
                    reward: 380, rep: 14, fine: 150, deadline: 4,
                    zoneId: "Zone_CraneLiftPad", zoneName: "ลานเครนยก",
                    conditions: new[]
                    {
                        new ConditionSpec("c5_goal", "เข้าสู่พื้นที่ลานเครนยก", ConditionKind.ReachDeliveryZone, 1f, "Zone_CraneLiftPad", required: true),
                        new ConditionSpec("c5_height", "ยกสูงอย่างน้อย 2.5 ม.", ConditionKind.LiftAboveHeight, 2.5f, required: true),
                        new ConditionSpec("c5_gforce", "แรงกระแทกไม่เกิน 4.5G", ConditionKind.MaxPeakGForce, 4.5f, required: true),
                        new ConditionSpec("c5_hold", "ทรงตัวนิ่ง 3.0 วินาที", ConditionKind.HoldStabilityDuration, 3.0f, required: true)
                    }),

                CreateOrUpdateContract(
                    "Contract_06_FragileGlassCourier.asset",
                    "contract_06_fragile_express",
                    "ส่งกระจกเปราะบางด่วน",
                    "โรงงานเครื่องแก้ว",
                    ContractArchetype.SituationBased,
                    "ขับส่งของถึงท่าเรือ A อย่างนุ่มนวล คุมแรงกระแทกไม่เกิน 3.5G และจอดนิ่ง 3 วิ",
                    reward: 450, rep: 18, fine: 180, deadline: 5,
                    zoneId: "Zone_DockA", zoneName: "ท่าเรือ A",
                    conditions: new[]
                    {
                        new ConditionSpec("c6_goal", "ไปถึงจุดส่งของท่าเรือ A", ConditionKind.ReachDeliveryZone, 1f, "Zone_DockA", required: true),
                        new ConditionSpec("c6_gforce", "แรงกระแทกไม่เกิน 3.5G", ConditionKind.MaxPeakGForce, 3.5f, required: true),
                        new ConditionSpec("c6_hold", "ทรงตัวนิ่ง 3.0 วินาที", ConditionKind.HoldStabilityDuration, 3.0f, required: true)
                    }),

                // --- Non-vehicle contraption contracts (3) -> 9 total ---
                CreateOrUpdateContract(
                    "Contract_07_BarnVentFan.asset",
                    "contract_07_barn_fan",
                    "ประกอบพัดลมยักษ์ระบายอากาศโรงนา",
                    "โรงนาโคนมบ้านนา",
                    ContractArchetype.SpecificationBased,
                    "ประกอบพัดลมยักษ์ระบายอากาศบนโครงโต๊ะช่าง พร้อมสวิตช์ควบคุม แล้วส่งที่ลานเครนยก",
                    reward: 320, rep: 12, fine: 130, deadline: 4,
                    zoneId: "Zone_CraneLiftPad", zoneName: "ลานเครนยก",
                    conditions: new[]
                    {
                        new ConditionSpec("c7_goal", "ไปถึงลานเครนยก", ConditionKind.ReachDeliveryZone, 1f, "Zone_CraneLiftPad", required: true),
                        new ConditionSpec("c7_fan", "ติดใบพัดพัดลมยักษ์อย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Machine, required: true),
                        new ConditionSpec("c7_frame", "ติดโครงโต๊ะช่างเป็นฐานอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Furniture, required: true),
                        new ConditionSpec("c7_switch", "ติดสวิตช์ควบคุมอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Control, required: true)
                    }),

                CreateOrUpdateContract(
                    "Contract_08_WorkbenchLamp.asset",
                    "contract_08_workbench_lamp",
                    "ทำโต๊ะทำงานพร้อมโคมไฟเปิด-ปิดได้",
                    "ช่างไม้เมืองเก่า",
                    ContractArchetype.SpecificationBased,
                    "ทำโต๊ะทำงานช่างพร้อมโคมไฟโรงช่างที่เปิด-ปิดได้ด้วยสวิตช์ แล้วส่งที่ท่าเรือ A",
                    reward: 380, rep: 14, fine: 150, deadline: 4,
                    zoneId: "Zone_DockA", zoneName: "ท่าเรือ A",
                    conditions: new[]
                    {
                        new ConditionSpec("c8_goal", "ไปถึงจุดส่งของท่าเรือ A", ConditionKind.ReachDeliveryZone, 1f, "Zone_DockA", required: true),
                        new ConditionSpec("c8_table", "ติดโครงโต๊ะช่างอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Furniture, required: true),
                        new ConditionSpec("c8_lamp", "ติดโคมไฟโรงช่างอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Machine, required: true),
                        new ConditionSpec("c8_switch", "ติดสวิตช์ควบคุมอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Control, required: true)
                    }),

                CreateOrUpdateContract(
                    "Contract_09_SawOrRocketRig.asset",
                    "contract_09_saw_or_rocket_rig",
                    "เครื่องตัดไม้หรือแท่นทดสอบจรวด DIY",
                    "โรงเลื่อยชายป่า",
                    ContractArchetype.SituationBased,
                    "ประกอบเครื่องตัดไม้หรือแท่นทดสอบจรวด DIY ให้มีลังขนของบรรทุกของ แล้วขับส่งให้ถึงคลังสะพานโดยแรงกระแทกไม่เกิน 6G",
                    reward: 460, rep: 16, fine: 180, deadline: 5,
                    zoneId: "Zone_BridgeDepot", zoneName: "คลังสะพาน",
                    conditions: new[]
                    {
                        new ConditionSpec("c9_goal", "ไปถึงคลังสะพาน", ConditionKind.ReachDeliveryZone, 1f, "Zone_BridgeDepot", required: true),
                        new ConditionSpec("c9_machine", "ติดเครื่องจักรอย่างน้อย 2 ชิ้น", ConditionKind.MinPartCountByCategory, 2f, category: PartCategory.Machine, required: true),
                        new ConditionSpec("c9_crate", "ติดลังขนของอย่างน้อย 1 ใบ", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Furniture, required: true),
                        new ConditionSpec("c9_switch", "ติดสวิตช์ควบคุมอย่างน้อย 1 ตัว", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Control, required: true),
                        new ConditionSpec("c9_gforce", "แรงกระแทกไม่เกิน 6.0G", ConditionKind.MaxPeakGForce, 6f, required: false)
                    }),

                // === Stage Density v3 P3: three contracts for the new non-vehicle categories ===
                CreateOrUpdateContract(
                    "Contract_10_WashingMachineHaul.asset",
                    "contract_10_washing_machine",
                    "ส่งเครื่องซักผ้าผีไปตลาด",
                    "ร้านซักผ้าริมตลาด",
                    ContractArchetype.GoalBased,
                    "ขนเครื่องซักผ้าผีไปส่งที่ตลาด ต้องถึงโดยไม่มีชิ้นส่วนหลุดระหว่างทาง",
                    reward: 320, rep: 12, fine: 130, deadline: 4,
                    zoneId: "Zone_DockA", zoneName: "ท่าเรือ A",
                    conditions: new[]
                    {
                        new ConditionSpec("c10_goal", "ไปถึงท่าเรือ A", ConditionKind.ReachDeliveryZone, 1f, "Zone_DockA", required: true),
                        new ConditionSpec("c10_hold", "จอดนิ่งส่งของ 1.5 วินาที โดยไม่หลุดระหว่างทาง", ConditionKind.HoldStabilityDuration, 1.5f, required: true),
                        new ConditionSpec("c10_appliance", "ติดเครื่องใช้ในบ้านอย่างน้อย 1 ชิ้น", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.HomeAppliance, required: false)
                    }),

                CreateOrUpdateContract(
                    "Contract_11_MiniFerrisWheel.asset",
                    "contract_11_ferris_wheel",
                    "ส่งชิงช้าสวรรค์จิ๋วไปงานวัด",
                    "เจ้าของงานวัดทุ่งนา",
                    ContractArchetype.SituationBased,
                    "ขนชิงช้าสวรรค์จิ๋วขึ้นเนินชันไปงานวัด ต้องไม่เอียงเกิน 30 องศา (แรงเหวี่ยงไม่เกิน 0.8G)",
                    reward: 420, rep: 15, fine: 160, deadline: 5,
                    zoneId: "Zone_HilltopTower", zoneName: "หอคอยยอดเขา",
                    conditions: new[]
                    {
                        new ConditionSpec("c11_goal", "ไปถึงหอคอยยอดเขา", ConditionKind.ReachDeliveryZone, 1f, "Zone_HilltopTower", required: true),
                        new ConditionSpec("c11_tilt", "แรงเหวี่ยงไม่เกิน 0.8G (เอียงไม่เกิน 30 องศา)", ConditionKind.MaxPeakGForce, 0.8f, required: true),
                        new ConditionSpec("c11_carnival", "ติดของงานวัดอย่างน้อย 1 ชิ้น", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Carnival, required: false)
                    }),

                CreateOrUpdateContract(
                    "Contract_12_SugarcaneRush.asset",
                    "contract_12_sugarcane_rush",
                    "ส่งเครื่องคั้นน้ำอ้อยพร้อมของเหลว",
                    "ร้านน้ำอ้อยปากคลอง",
                    ContractArchetype.SpecificationBased,
                    "ขนเครื่องคั้นน้ำอ้อยไปส่งคลังสะพาน ห้ามน้ำหก ต้องขับนิ่ม ๆ และยังต้องแล่นได้จริง",
                    reward: 380, rep: 13, fine: 140, deadline: 4,
                    zoneId: "Zone_BridgeDepot", zoneName: "คลังสะพาน",
                    conditions: new[]
                    {
                        new ConditionSpec("c12_goal", "ไปถึงคลังสะพาน", ConditionKind.ReachDeliveryZone, 1f, "Zone_BridgeDepot", required: true),
                        new ConditionSpec("c12_rolls", "รถต้องแล่นได้จริง (ทำความเร็วถึง 2 ม./วินาที)", ConditionKind.MinTopSpeed, 2f, required: true),
                        new ConditionSpec("c12_gentle", "ขับนิ่ม ๆ แรงเหวี่ยงไม่เกิน 0.6G", ConditionKind.MaxPeakGForce, 0.6f, required: true),
                        new ConditionSpec("c12_carnival", "ติดของงานวัดอย่างน้อย 1 ชิ้น", ConditionKind.MinPartCountByCategory, 1f, category: PartCategory.Carnival, required: false)
                    })
            };

            ContractCatalogSO catalog = AssetDatabase.LoadAssetAtPath<ContractCatalogSO>(ContractCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ContractCatalogSO>();
                AssetDatabase.CreateAsset(catalog, ContractCatalogPath);
            }

            catalog.SetContracts(list);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static ContractSO CreateOrUpdateContract(
            string fileName,
            string id,
            string title,
            string client,
            ContractArchetype archetype,
            string desc,
            int reward,
            int rep,
            int fine,
            int deadline,
            string zoneId,
            string zoneName,
            IEnumerable<ConditionSpec> conditions)
        {
            string path = $"{DataContractsPath}/{fileName}";
            ContractSO asset = AssetDatabase.LoadAssetAtPath<ContractSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ContractSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.ConfigureRuntime(id, title, client, archetype, desc, reward, rep, fine, deadline, zoneId, zoneName, conditions);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void BuildScene(
            string scenePath,
            bool isFullTownMap,
            PartCatalogSO partCatalog,
            TraitCatalogSO traitCatalog,
            ContractCatalogSO contractCatalog,
            Dictionary<string, Material> materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Storybook Warm Sunlight, Pastel Skybox, Trilight Ambient & Soft Watercolor Fog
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
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.86f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.90f, 0.80f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.68f, 0.56f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.95f, 0.92f, 0.84f);
            RenderSettings.fogStartDistance = 95f;
            RenderSettings.fogEndDistance = 420f;

            // Player FPS Controller
            GameObject playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(0f, 1.1f, -7.2f);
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
            mainCam.farClipPlane = 1200f;
            mainCam.fieldOfView = 68f;
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.backgroundColor = new Color(0.76f, 0.87f, 0.94f);
            camObj.AddComponent<AudioListener>();

            PlayerFPSController fps = playerObj.AddComponent<PlayerFPSController>();
            fps.ConfigureCameraPivot(camObj.transform);

            GameObject contraptionRoot = new GameObject("ContraptionRoot");

            // Core & M1-M6 Workshop Systems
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
            AudioClip purchaseSfx = LoadClip("SFX_Purchase.wav");
            AudioClip overheatHissSfx = LoadClip("SFX_OverheatHiss.wav");
            AudioClip rattleLooseSfx = LoadClip("SFX_RattleLoose.wav");
            AudioClip sparkSnapSfx = LoadClip("SFX_SparkSnap.wav");
            AudioClip contractAcceptSfx = LoadClip("SFX_ContractAccept.wav");
            AudioClip deliverySuccessSfx = LoadClip("SFX_DeliverySuccess.wav");
            AudioClip deliveryFailSfx = LoadClip("SFX_DeliveryFail.wav");
            AudioClip cashPayoutSfx = LoadClip("SFX_CashPayout.wav");
            AudioClip heatWarningSfx = LoadClip("SFX_HeatWarning.wav");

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
                contractCatalog,
                simManager,
                economyManager,
                heatManager,
                disputeManager,
                sfxSource,
                contractAcceptSfx,
                deliverySuccessSfx,
                deliveryFailSfx);

            InventoryManager inventoryManager = systemsObj.AddComponent<InventoryManager>();
            inventoryManager.ConfigureReferences(partCatalog, traitCatalog, enforceInventory: true, seedStarter: true);

            ShopManager shopManager = systemsObj.AddComponent<ShopManager>();
            shopManager.ConfigureReferences(partCatalog, traitCatalog, inventoryManager, sfxSource, purchaseSfx, initialFunds: 500, economy: economyManager, heat: heatManager);

            BuildManager buildManager = systemsObj.AddComponent<BuildManager>();
            WiringManager wiringManager = systemsObj.AddComponent<WiringManager>();
            wiringManager.ConfigureReferences(buildManager, mainCam, sfxSource, wireConnectSfx, removeSfx, materials["WireLine"]);

            buildManager.ConfigureReferences(
                partCatalog, snapper, simManager, mainCam, contraptionRoot.transform,
                materials["GhostValid"], materials["GhostInvalid"],
                sfxSource, placeSfx, weldSfx, removeSfx);
            buildManager.ConfigureWiringManager(wiringManager);
            buildManager.SetInventoryProvider(inventoryManager);

            WorkshopController workshopController = systemsObj.AddComponent<WorkshopController>();
            workshopController.ConfigureReferences(
                buildManager, simManager, fps, sfxSource, simStartSfx, jointBreakSfx,
                wiringManager, camController, localInput,
                inventoryManager, shopManager, defectMonitor,
                economyManager, heatManager, disputeManager, contractManager);

            // Build World Geometry
            if (isFullTownMap)
            {
                BuildTown1KmWorld(materials, contractManager);
            }
            else
            {
                BuildWorkshopOnlyWorld(materials, contractManager);
            }

            // EventSystem (New Input System)
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            // Build Clean MVP HUD + Modals
            CreateCleanMvpHudCanvas(workshopController, partCatalog);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildWorkshopOnlyWorld(Dictionary<string, Material> materials, ContractManager contractManager)
        {
            GameObject envRoot = new GameObject("WorkshopEnvironment");

            GameObject floor = CreateBox("WorkshopFloor", envRoot.transform, new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), materials["WorkshopFloor"], GameLayers.WorkshopFloor);
            floor.tag = "WorkshopFloor";

            CreateVisualDecal("BuildPad_Trim", envRoot.transform, new Vector3(0f, 0.008f, 0f), new Vector3(10.4f, 0.012f, 10.4f), materials["IndustrialYellow"]);
            CreateVisualDecal("BuildPad_Inner", envRoot.transform, new Vector3(0f, 0.014f, 0f), new Vector3(9.4f, 0.012f, 9.4f), materials["WorkshopFloor"]);

            CreateBox("Wall_North", envRoot.transform, new Vector3(0f, 4f, 30f), new Vector3(60f, 8f, 0.5f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Wall_South", envRoot.transform, new Vector3(0f, 4f, -30f), new Vector3(60f, 8f, 0.5f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Wall_East", envRoot.transform, new Vector3(30f, 4f, 0f), new Vector3(0.5f, 8f, 60f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("Wall_West", envRoot.transform, new Vector3(-30f, 4f, 0f), new Vector3(0.5f, 8f, 60f), materials["WorkshopWall"], GameLayers.WorkshopFloor);

            // Cozy timber beams & studio props
            CreateBox("StudioBench_West", envRoot.transform, new Vector3(-11f, 0.6f, -3f), new Vector3(1.8f, 1.2f, 5.5f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("StudioCrate_1", envRoot.transform, new Vector3(11f, 0.55f, -4f), new Vector3(1.1f, 1.1f, 1.1f), materials["WoodPlank"], GameLayers.WorkshopFloor);
            CreateBox("StudioCrate_2", envRoot.transform, new Vector3(11.3f, 0.45f, -2.5f), new Vector3(0.9f, 0.9f, 0.9f), materials["WarningOrange"], GameLayers.WorkshopFloor);

            CreateBox("PhysicsTest_Platform", envRoot.transform, new Vector3(12f, 1f, 8f), new Vector3(5f, 2f, 5f), materials["TownTimber"], GameLayers.WorkshopFloor);
            GameObject ramp = CreateBox("PhysicsTest_Ramp", envRoot.transform, new Vector3(7.8f, 0.5f, 8f), new Vector3(4.8f, 0.25f, 4.4f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, 22f);

            CreateDeliveryZone("Zone_DockA", "Dock A", new Vector3(0f, 0f, 18f), new Vector3(10f, 5f, 10f), envRoot.transform, materials, contractManager);
        }

        private static void BuildTown1KmWorld(Dictionary<string, Material> materials, ContractManager contractManager)
        {
            GameObject worldRoot = new GameObject("TownGreybox_1km");

            // 1x1 km seamless watercolor meadow ground (-500m .. +500m)
            GameObject ground = CreateBox("TownGround_1000x1000", worldRoot.transform, new Vector3(0f, -0.5f, 0f), new Vector3(1000f, 1f, 1000f), materials["TownGrass"], GameLayers.WorkshopFloor);
            ground.tag = "WorkshopFloor";

            // Outer 1km painted stone boundary walls
            CreateBox("TownBorder_N", worldRoot.transform, new Vector3(0f, 3f, 498f), new Vector3(1000f, 6f, 4f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("TownBorder_S", worldRoot.transform, new Vector3(0f, 3f, -498f), new Vector3(1000f, 6f, 4f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("TownBorder_E", worldRoot.transform, new Vector3(498f, 3f, 0f), new Vector3(4f, 6f, 1000f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("TownBorder_W", worldRoot.transform, new Vector3(-498f, 3f, 0f), new Vector3(4f, 6f, 1000f), materials["WorkshopWall"], GameLayers.WorkshopFloor);

            // --- 1. Cozy Storybook Workshop Bay (Open North Garage onto sunlit town!) ---
            GameObject workshop = new GameObject("WorkshopBay");
            workshop.transform.SetParent(worldRoot.transform, false);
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
            CreateBox("BayAwning_Roof", workshop.transform, new Vector3(0f, 7.6f, 10.6f), new Vector3(23.2f, 0.6f, 2.8f), materials["TownRoof"], GameLayers.WorkshopFloor);

            // Cozy non-blocking props along Workshop side walls (outside build pad)
            CreateBox("Prop_WorkbenchWest", workshop.transform, new Vector3(-9.4f, 0.55f, -2f), new Vector3(1.8f, 1.1f, 5.2f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("Prop_ToolShelfWest", workshop.transform, new Vector3(-10.1f, 2.3f, -2f), new Vector3(0.7f, 0.25f, 4.4f), materials["IndustrialYellow"], GameLayers.WorkshopFloor);
            CreateBox("Prop_CrateEast1", workshop.transform, new Vector3(9.4f, 0.6f, -3.5f), new Vector3(1.2f, 1.2f, 1.2f), materials["WoodPlank"], GameLayers.WorkshopFloor);
            CreateBox("Prop_CrateEast2", workshop.transform, new Vector3(9.5f, 0.45f, -1.8f), new Vector3(0.9f, 0.9f, 0.9f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            CreateBox("Prop_CrateEast3", workshop.transform, new Vector3(9.4f, 1.65f, -3.5f), new Vector3(0.85f, 0.85f, 0.85f), materials["RustRed"], GameLayers.WorkshopFloor);

            // --- 2. Collider-Free Hand-Painted Cobblestone Road Network ---
            GameObject roads = new GameObject("RoadNetwork");
            roads.transform.SetParent(worldRoot.transform, false);
            CreateVisualDecal("Road_MainBlvd", roads.transform, new Vector3(0f, 0.006f, 105f), new Vector3(16f, 0.01f, 195f), materials["TownRoad"]);
            CreateVisualDecal("Road_CenterStripe", roads.transform, new Vector3(0f, 0.011f, 105f), new Vector3(0.45f, 0.01f, 190f), materials["IndustrialYellow"]);
            CreateVisualDecal("Road_EastWestAve", roads.transform, new Vector3(25f, 0.006f, 180f), new Vector3(370f, 0.01f, 14f), materials["TownRoad"]);
            CreateVisualDecal("Road_HairpinApproach", roads.transform, new Vector3(110f, 0.006f, -45f), new Vector3(220f, 0.01f, 14f), materials["TownRoad"]);
            CreateVisualDecal("Road_HairpinReturn", roads.transform, new Vector3(110f, 0.006f, -85f), new Vector3(220f, 0.01f, 14f), materials["TownRoad"]);
            CreateVisualDecal("Road_HairpinLink", roads.transform, new Vector3(215f, 0.006f, -65f), new Vector3(18f, 0.01f, 54f), materials["TownRoad"]);

            // --- 3. Hardware Store (Cream Plaster + Terracotta Roof + Yellow Awning) ---
            GameObject hwStore = new GameObject("Landmark_HardwareStore");
            hwStore.transform.SetParent(worldRoot.transform, false);
            CreateBox("HW_Building", hwStore.transform, new Vector3(44f, 5f, 38f), new Vector3(22f, 10f, 18f), materials["WorkshopWall"], GameLayers.WorkshopFloor);
            CreateBox("HW_Roof", hwStore.transform, new Vector3(44f, 10.9f, 38f), new Vector3(23.5f, 1.8f, 19.5f), materials["TownRoof"], GameLayers.WorkshopFloor);
            CreateBox("HW_SignAwning", hwStore.transform, new Vector3(32.5f, 4.2f, 38f), new Vector3(2.8f, 1.2f, 14f), materials["IndustrialYellow"], GameLayers.WorkshopFloor);
            CreateZoneTrigger("Zone_HardwareStore", "Hardware Store", ZoneKind.HardwareStore, new Vector3(28f, 2f, 38f), new Vector3(10f, 4f, 14f), hwStore.transform);

            // --- 4. Black Market Alley (Weathered Timber + Rust Red Shed) ---
            GameObject bmAlley = new GameObject("Landmark_BlackMarketAlley");
            bmAlley.transform.SetParent(worldRoot.transform, false);
            CreateBox("BM_Warehouse", bmAlley.transform, new Vector3(-44f, 4.5f, 42f), new Vector3(20f, 9f, 20f), materials["Charcoal"], GameLayers.WorkshopFloor);
            CreateBox("BM_Roof", bmAlley.transform, new Vector3(-44f, 9.7f, 42f), new Vector3(21.5f, 1.4f, 21.5f), materials["RustRed"], GameLayers.WorkshopFloor);
            CreateBox("BM_RustSign", bmAlley.transform, new Vector3(-33.5f, 3.8f, 42f), new Vector3(1.8f, 1.4f, 10f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            CreateZoneTrigger("Zone_BlackMarket", "Black Market Alley", ZoneKind.BlackMarket, new Vector3(-28f, 2f, 42f), new Vector3(10f, 4f, 14f), bmAlley.transform);

            // --- 5. Road Hazard: Speed Bump Strip (Main Road) ---
            GameObject bumps = new GameObject("Hazard_SpeedBumps");
            bumps.transform.SetParent(worldRoot.transform, false);
            for (int i = 0; i < 4; i++)
            {
                float z = 75f + i * 16f;
                CreateBox($"SpeedBump_{i + 1}", bumps.transform, new Vector3(0f, 0.09f, z), new Vector3(14f, 0.18f, 0.85f), materials["IndustrialYellow"], GameLayers.WorkshopFloor);
            }
            CreateHazardTrigger("HazardTrigger_SpeedBumps", RoadHazardType.SpeedBump, "CAUTION: Speed Bumps Ahead!", new Vector3(0f, 2f, 65f), new Vector3(16f, 4f, 6f), bumps.transform);

            // --- 6. Road Hazard: Narrow Timber Bridge (East Ave) ---
            GameObject bridge = new GameObject("Hazard_NarrowBridge");
            bridge.transform.SetParent(worldRoot.transform, false);
            GameObject rampUp = CreateBox("BridgeRamp_West", bridge.transform, new Vector3(72f, 1.95f, 180f), new Vector3(26f, 0.4f, 7.5f), materials["TownTimber"], GameLayers.WorkshopFloor);
            rampUp.transform.rotation = Quaternion.Euler(0f, 0f, 9f);
            CreateBox("BridgeDeck_Center", bridge.transform, new Vector3(115f, 4.0f, 180f), new Vector3(62f, 0.5f, 6.2f), materials["TownTimber"], GameLayers.WorkshopFloor);
            CreateBox("BridgeRail_N", bridge.transform, new Vector3(115f, 4.7f, 183.1f), new Vector3(62f, 0.9f, 0.35f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            CreateBox("BridgeRail_S", bridge.transform, new Vector3(115f, 4.7f, 176.9f), new Vector3(62f, 0.9f, 0.35f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            GameObject rampDown = CreateBox("BridgeRamp_East", bridge.transform, new Vector3(158f, 1.95f, 180f), new Vector3(26f, 0.4f, 7.5f), materials["TownTimber"], GameLayers.WorkshopFloor);
            rampDown.transform.rotation = Quaternion.Euler(0f, 0f, -9f);
            CreateHazardTrigger("HazardTrigger_Bridge", RoadHazardType.NarrowBridge, "CAUTION: Narrow Bridge — Watch Width & Weight!", new Vector3(55f, 2f, 180f), new Vector3(8f, 5f, 14f), bridge.transform);

            // --- 7. Road Hazard: Steep Industrial Hill (West Ave -> Hilltop Tower) ---
            GameObject hill = new GameObject("Hazard_SteepHill");
            hill.transform.SetParent(worldRoot.transform, false);
            GameObject hillRamp = CreateBox("SteepHill_Slope", hill.transform, new Vector3(-92f, 7.8f, 180f), new Vector3(66f, 0.6f, 14f), materials["TownRoad"], GameLayers.WorkshopFloor);
            hillRamp.transform.rotation = Quaternion.Euler(0f, 0f, -14f);
            CreateBox("Hilltop_Plateau", hill.transform, new Vector3(-155f, 7.9f, 212f), new Vector3(70f, 16f, 80f), materials["TownGrass"], GameLayers.WorkshopFloor);
            CreateBox("Hilltop_RadioTower", hill.transform, new Vector3(-175f, 28f, 235f), new Vector3(4f, 24f, 4f), materials["RustRed"], GameLayers.WorkshopFloor);
            CreateHazardTrigger("HazardTrigger_Hill", RoadHazardType.SteepHill, "CAUTION: Steep Hill Climb Ahead!", new Vector3(-54f, 2f, 180f), new Vector3(8f, 5f, 14f), hill.transform);

            // --- 8. Road Hazard: Hairpin Switchback Turn (South-East) ---
            GameObject hairpin = new GameObject("Hazard_HairpinTurn");
            hairpin.transform.SetParent(worldRoot.transform, false);
            CreateBox("HairpinChevron_1", hairpin.transform, new Vector3(228f, 2f, -45f), new Vector3(2f, 4f, 14f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            CreateBox("HairpinChevron_2", hairpin.transform, new Vector3(228f, 2f, -65f), new Vector3(2f, 4f, 14f), materials["RustRed"], GameLayers.WorkshopFloor);
            CreateBox("HairpinChevron_3", hairpin.transform, new Vector3(228f, 2f, -85f), new Vector3(2f, 4f, 14f), materials["WarningOrange"], GameLayers.WorkshopFloor);
            CreateHazardTrigger("HazardTrigger_Hairpin", RoadHazardType.HairpinTurn, "CAUTION: Sharp Hairpin Turn!", new Vector3(195f, 2f, -45f), new Vector3(8f, 4f, 16f), hairpin.transform);

            // --- 9. Storybook Town Cottages, Factories & Painted Trees ---
            GameObject blocks = new GameObject("TownStorybookBuildings");
            blocks.transform.SetParent(worldRoot.transform, false);
            CreateStorybookBuilding("Cottage_NE", blocks.transform, new Vector3(85f, 0f, 110f), new Vector3(34f, 18f, 28f), materials["WorkshopWall"], materials["TownRoof"]);
            CreateStorybookBuilding("Workshop_NW", blocks.transform, new Vector3(-88f, 0f, 105f), new Vector3(36f, 14f, 26f), materials["WorkshopWall"], materials["SteelGray"]);
            CreateStorybookBuilding("Silo_1", blocks.transform, new Vector3(65f, 0f, 240f), new Vector3(16f, 24f, 16f), materials["WorkshopWall"], materials["IndustrialYellow"]);
            CreateStorybookBuilding("Silo_2", blocks.transform, new Vector3(86f, 0f, 240f), new Vector3(16f, 20f, 16f), materials["IndustrialYellow"], materials["TownRoof"]);
            CreateStorybookBuilding("Barn_South", blocks.transform, new Vector3(-80f, 0f, -90f), new Vector3(40f, 14f, 30f), materials["RustRed"], materials["TownTimber"]);

            GameObject trees = new GameObject("StorybookTrees");
            trees.transform.SetParent(worldRoot.transform, false);
            Vector3[] treePositions =
            {
                new Vector3(16f, 0f, 22f), new Vector3(-16f, 0f, 24f),
                new Vector3(18f, 0f, 52f), new Vector3(-18f, 0f, 58f),
                new Vector3(22f, 0f, 98f), new Vector3(-22f, 0f, 118f),
                new Vector3(24f, 0f, 152f), new Vector3(-24f, 0f, 158f),
                new Vector3(52f, 0f, 68f), new Vector3(-56f, 0f, 74f),
                new Vector3(42f, 0f, 158f), new Vector3(-42f, 0f, 155f),
                new Vector3(195f, 0f, 155f), new Vector3(-140f, 16f, 210f)
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                CreateStorybookTree($"Tree_{i + 1}", trees.transform, treePositions[i], 0.9f + (i % 3) * 0.25f, materials);
            }

            // --- 10. Four Delivery & Situation Test Zones ---
            GameObject zones = new GameObject("DeliveryZones");
            zones.transform.SetParent(worldRoot.transform, false);
            CreateDeliveryZone("Zone_DockA", "Dock A", new Vector3(0f, 0f, 195f), new Vector3(16f, 6f, 16f), zones.transform, materials, contractManager);
            CreateDeliveryZone("Zone_BridgeDepot", "Bridge Depot", new Vector3(205f, 0f, 180f), new Vector3(18f, 6f, 18f), zones.transform, materials, contractManager);
            CreateDeliveryZone("Zone_HilltopTower", "Hilltop Tower", new Vector3(-155f, 16f, 235f), new Vector3(18f, 6f, 18f), zones.transform, materials, contractManager);
            CreateDeliveryZone("Zone_CraneLiftPad", "Crane Lift Pad", new Vector3(-28f, 0f, -4f), new Vector3(14f, 10f, 14f), zones.transform, materials, contractManager);
        }

        private static void CreateStorybookBuilding(string name, Transform parent, Vector3 basePos, Vector3 size, Material wallMat, Material roofMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            CreateBox($"{name}_Walls", root.transform, basePos + new Vector3(0f, size.y * 0.5f, 0f), size, wallMat, GameLayers.WorkshopFloor);
            CreateBox($"{name}_Roof", root.transform, basePos + new Vector3(0f, size.y + 1.1f, 0f), new Vector3(size.x + 1.8f, 2.2f, size.z + 1.8f), roofMat, GameLayers.WorkshopFloor);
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

            Vector3[] crownOffsets =
            {
                new Vector3(0f, 4.9f, 0f),
                new Vector3(1.1f, 4.3f, 0.5f),
                new Vector3(-1.0f, 4.2f, -0.4f)
            };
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

        private static void CreateDeliveryZone(
            string zoneId,
            string displayName,
            Vector3 worldPos,
            Vector3 triggerSize,
            Transform parent,
            Dictionary<string, Material> materials,
            ContractManager contractManager)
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

            // Tall transparent/glowing beacon pillar visible across the 1km town when this zone is the active contract target
            GameObject beacon = CreateVisualDecal("ActiveBeaconPillar", zoneObj.transform, new Vector3(0f, 25f, 0f), new Vector3(2.2f, 50f, 2.2f), materials["GhostValid"]);

            zoneObj.AddComponent<ZoneTrigger>();
            DeliveryZone dz = zoneObj.AddComponent<DeliveryZone>();
            dz.Configure(zoneId, displayName, contractManager, worldPos.y, beacon);
        }

        private static void CreateZoneTrigger(string id, string label, ZoneKind kind, Vector3 pos, Vector3 size, Transform parent)
        {
            GameObject go = new GameObject($"Trigger_{id}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            ZoneTrigger zt = go.AddComponent<ZoneTrigger>();
            zt.Configure(id, label, kind);
        }

        private static void CreateHazardTrigger(string name, RoadHazardType type, string warning, Vector3 pos, Vector3 size, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            RoadHazardMarker marker = go.AddComponent<RoadHazardMarker>();
            marker.Configure(type, warning);
        }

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

        private static void CreateCleanMvpHudCanvas(WorkshopController controller, PartCatalogSO catalog)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(CleanUITheme.PromptRegularPath)
                ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite panelSprite = LoadSprite("UI_PanelRounded.png");
            Sprite buttonSprite = LoadSprite("UI_ButtonWatercolor.png") ?? panelSprite;

            Sprite buildSprite = LoadSprite("Btn_BuildMode.png");
            Sprite simSprite = LoadSprite("Btn_SimulateMode.png");
            Sprite wiringSprite = LoadSprite("Btn_WiringMode.png");
            Sprite hwSprite = LoadSprite("Btn_HardwareStore.png");
            Sprite invSprite = LoadSprite("Btn_Inventory.png");
            Sprite contractsSprite = LoadSprite("Btn_Contracts.png");
            Sprite helpSprite = LoadSprite("Btn_Help.png");
            Sprite moneySprite = LoadSprite("Icon_Money.png");
            Sprite repSprite = LoadSprite("Icon_Reputation.png");
            Sprite heatSprite = LoadSprite("Icon_Heat.png");
            Sprite defectWarnSprite = LoadSprite("Icon_DefectWarning.png");
            Sprite passSprite = LoadSprite("Icon_ContractPass.png");
            Sprite failSprite = LoadSprite("Icon_ContractFail.png");

            GameObject canvasObj = new GameObject("WorkshopHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            WorkshopHUD hud = canvasObj.AddComponent<WorkshopHUD>();
            WiringHUD wiringHud = canvasObj.AddComponent<WiringHUD>();
            ShopUI shopUi = canvasObj.AddComponent<ShopUI>();
            InventoryUI inventoryUi = canvasObj.AddComponent<InventoryUI>();
            ContractBoardUI contractBoardUi = canvasObj.AddComponent<ContractBoardUI>();
            ContractResultUI contractResultUi = canvasObj.AddComponent<ContractResultUI>();
            DisputeModalUI disputeModalUi = canvasObj.AddComponent<DisputeModalUI>();

            // === 1. TOP-LEFT COMPACT STATUS PILL (Cream Parchment + Black Ink) ===
            GameObject statusPill = CreateCard("StatusPill", canvasObj.transform, panelSprite, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -78f), new Vector2(560f, -18f), WorkshopHUD.ParchmentPaper);
            CreateIcon("MoneyIcon", statusPill.transform, new Vector2(26f, 0f), new Vector2(26f, 26f), moneySprite);
            Text moneyTxt = CreateAnchoredText("MoneyText", statusPill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(82f, 0f), new Vector2(78f, 34f), "$500", font, 18, TextAnchor.MiddleLeft, WorkshopHUD.InkGold);
            moneyTxt.fontStyle = FontStyle.Bold;

            CreateIcon("RepIcon", statusPill.transform, new Vector2(142f, 0f), new Vector2(24f, 24f), repSprite);
            Text repTxt = CreateAnchoredText("RepText", statusPill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(196f, 0f), new Vector2(76f, 34f), "Rep 50", font, 15, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);

            Image heatIcon = CreateIcon("HeatIcon", statusPill.transform, new Vector2(252f, 0f), new Vector2(24f, 24f), heatSprite);
            Text heatTxt = CreateAnchoredText("HeatText", statusPill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(306f, 0f), new Vector2(78f, 34f), "Heat 0/3", font, 15, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);

            Text dayRentTxt = CreateAnchoredText("DayRentText", statusPill.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-96f, 0f), new Vector2(174f, 34f), "Day 1 • Rent $250 (7d)", font, 13, TextAnchor.MiddleRight, WorkshopHUD.InkSepia);

            // === 2. TOP-RIGHT COMPACT CONTRACT CARD + TINY '?' BUTTON ===
            GameObject contractCard = CreateCard("ContractCard", canvasObj.transform, panelSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-436f, -88f), new Vector2(-78f, -18f), WorkshopHUD.ParchmentPaper);
            Text contractTitleTxt = CreateAnchoredText("ContractTitle", contractCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -22f), new Vector2(-32f, 24f), "No Active Job", font, 15, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
            contractTitleTxt.fontStyle = FontStyle.Bold;
            Text contractObjTxt = CreateAnchoredText("ContractObj", contractCard.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 21f), new Vector2(-32f, 22f), "Press J to accept a delivery job", font, 13, TextAnchor.MiddleLeft, WorkshopHUD.InkSepia);

            Button helpBtn = CreateRoundedButton("HelpButton", canvasObj.transform, buttonSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -44f), new Vector2(46f, 46f), WorkshopHUD.ParchmentPaper, string.Empty, font, out _);
            CreateCenteredIcon("HelpIcon", helpBtn.transform, new Vector2(28f, 28f), helpSprite);

            // Hidden-by-default clean Controls Reference Modal (Storybook Paper Card)
            GameObject helpPanel = CreateCard("ControlsHelpModal", canvasObj.transform, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-270f, -220f), new Vector2(270f, 220f), WorkshopHUD.ParchmentPaper);
            Text helpTitle = CreateAnchoredText("HelpTitle", helpPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(460f, 32f), "QUICK CONTROLS", font, 20, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            helpTitle.fontStyle = FontStyle.Bold;
            CreateText(
                "HelpBody",
                helpPanel.transform,
                new Vector2(28f, 60f),
                new Vector2(-28f, -56f),
                "BUILD MODE\n" +
                "• WASD + Space: Walk / Jump\n" +
                "• 1–5 & Category Tabs: Pick Part\n" +
                "• LMB / RMB: Place / Remove\n" +
                "• Q / E / Scroll: Rotate  |  R: Snap 15° / Free\n" +
                "• B: Manual Weld  |  T: Wiring Mode\n" +
                "• Ctrl+Z / Ctrl+Y: Undo / Redo  |  F5 / F9: Save / Load\n\n" +
                "SIMULATE & DRIVING\n" +
                "• Tab: Switch Build <-> Test\n" +
                "• F: Enter/Exit Seat or Flip Switch  |  V: FPS/TPS Camera\n" +
                "• WASD / Space / Q,E / Z,X / H / L: Drive & Actuators\n" +
                "• G: Tow back to Workshop  |  K: Shop  |  I: Inventory  |  J: Jobs",
                font, 14, TextAnchor.UpperLeft, WorkshopHUD.InkBlack);
            Button helpClose = CreateRoundedButton("HelpCloseBtn", helpPanel.transform, buttonSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(144f, 38f), WorkshopHUD.PaperWarmYellow, "Got It", font, out Text helpCloseTxt);
            helpCloseTxt.color = WorkshopHUD.InkBlack;
            helpCloseTxt.fontStyle = FontStyle.Bold;
            helpPanel.SetActive(false);

            // === 3. CENTER RETICLE, TOAST & DEFECT BANNER ===
            GameObject crosshairObj = CreateCard("Crosshair", canvasObj.transform, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3f, -3f), new Vector2(3f, 3f), WorkshopHUD.InkBlack);
            Image crosshairImg = crosshairObj.GetComponent<Image>();

            Text toastTxt = CreateAnchoredText("ToastText", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(680f, 32f), string.Empty, font, 17, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            toastTxt.fontStyle = FontStyle.Bold;

            GameObject defectBanner = CreateCard("DefectAlertBanner", canvasObj.transform, panelSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-290f, -128f), new Vector2(290f, -84f), WorkshopHUD.PaperSoftCoral);
            Image defectAlertIcon = CreateIcon("DefectAlertIcon", defectBanner.transform, new Vector2(24f, 0f), new Vector2(26f, 26f), defectWarnSprite);
            Text defectAlertTxt = CreateText("DefectAlertText", defectBanner.transform, new Vector2(48f, 2f), new Vector2(-14f, -2f), string.Empty, font, 14, TextAnchor.MiddleLeft, WorkshopHUD.InkCrimson);
            defectAlertTxt.fontStyle = FontStyle.Bold;
            defectBanner.SetActive(false);

            // Single-line Context Hint inside clean translucent cream parchment pill
            GameObject hintPill = CreateCard("ContextHintPill", canvasObj.transform, panelSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-270f, 152f), new Vector2(270f, 182f), new Color(1f, 0.99f, 0.96f, 0.92f));
            Text contextHintTxt = CreateText("ContextHintText", hintPill.transform, new Vector2(14f, 2f), new Vector2(-14f, -2f), "LMB Place  •  Q/E Rotate  •  RMB Remove  •  Alt Cursor", font, 13, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);

            // === 4. BOTTOM DOCK: 4 ESSENTIAL BUTTONS (LEFT) + CLEAN HOTBAR (CENTER) + LIFTED INV BUTTON ===
            GameObject actionDock = CreateCard("ActionDock", canvasObj.transform, panelSprite, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 22f), new Vector2(510f, 92f), WorkshopHUD.ParchmentPaper);

            Button modeBtn = CreateRoundedButton("ModeBtn", actionDock.transform, buttonSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(130f, 48f), WorkshopHUD.PaperWarmYellow, string.Empty, font, out _);
            Image modeBg = modeBtn.GetComponent<Image>();
            Image modeIconImg = CreateIcon("Icon", modeBtn.transform, new Vector2(20f, 0f), new Vector2(24f, 24f), simSprite);
            Text modeLabel = CreateText("Label", modeBtn.transform, new Vector2(36f, 0f), new Vector2(-8f, 0f), "TEST [Tab]", font, 13, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            modeLabel.fontStyle = FontStyle.Bold;

            Button wireDriveBtn = CreateRoundedButton("WireDriveBtn", actionDock.transform, buttonSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, 0f), new Vector2(108f, 46f), WorkshopHUD.ParchmentPaper, string.Empty, font, out _);
            Image wireDriveBg = wireDriveBtn.GetComponent<Image>();
            Image wireDriveIcon = CreateIcon("Icon", wireDriveBtn.transform, new Vector2(18f, 0f), new Vector2(22f, 22f), wiringSprite);
            Text wireDriveLbl = CreateText("Label", wireDriveBtn.transform, new Vector2(32f, 0f), new Vector2(-6f, 0f), "Wire [T]", font, 13, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);

            Button shopTowBtn = CreateRoundedButton("ShopTowBtn", actionDock.transform, buttonSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(318f, 0f), new Vector2(108f, 46f), WorkshopHUD.ParchmentPaper, string.Empty, font, out _);
            Image shopTowBg = shopTowBtn.GetComponent<Image>();
            Image shopTowIcon = CreateIcon("Icon", shopTowBtn.transform, new Vector2(18f, 0f), new Vector2(22f, 22f), hwSprite);
            Text shopTowLbl = CreateText("Label", shopTowBtn.transform, new Vector2(32f, 0f), new Vector2(-6f, 0f), "Shop [K]", font, 13, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);

            Button jobsBtn = CreateRoundedButton("JobsBtn", actionDock.transform, buttonSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(428f, 0f), new Vector2(100f, 46f), WorkshopHUD.ParchmentPaper, string.Empty, font, out _);
            CreateIcon("Icon", jobsBtn.transform, new Vector2(18f, 0f), new Vector2(22f, 22f), contractsSprite);
            Text jobsLbl = CreateText("Label", jobsBtn.transform, new Vector2(32f, 0f), new Vector2(-6f, 0f), "Jobs [J]", font, 13, TextAnchor.MiddleCenter, WorkshopHUD.InkTeal);
            jobsLbl.fontStyle = FontStyle.Bold;

            // Shifted up & left from bottom-right corner so it never hugs edge or OS watermark
            Button invBtn = CreateRoundedButton("InventoryBtn", canvasObj.transform, buttonSprite, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 100f), new Vector2(124f, 48f), WorkshopHUD.ParchmentPaper, string.Empty, font, out _);
            CreateIcon("Icon", invBtn.transform, new Vector2(22f, 0f), new Vector2(26f, 26f), invSprite);
            Text invLbl = CreateText("Label", invBtn.transform, new Vector2(38f, 0f), new Vector2(-8f, 0f), "Inv [I]", font, 14, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            invLbl.fontStyle = FontStyle.Bold;

            // Center Build Hotbar Container (Clean Watercolor Paper, hidden during Simulate Mode)
            GameObject hotbarContainer = new GameObject("BuildHotbarContainer");
            hotbarContainer.transform.SetParent(canvasObj.transform, false);
            RectTransform hbRt = hotbarContainer.AddComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.5f, 0f);
            hbRt.anchorMax = new Vector2(0.5f, 0f);
            hbRt.anchoredPosition = new Vector2(0f, 78f);
            hbRt.sizeDelta = new Vector2(540f, 136f);

            Text selectedPartTxt = CreateAnchoredText("SelectedPartName", hotbarContainer.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(420f, 22f), "Steel Beam", font, 15, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            selectedPartTxt.fontStyle = FontStyle.Bold;

            // 6 Slim 1-Word Category Pills (Watercolor Paper + Ink Black Text)
            string[] shortCats = { "Frame", "Joint", "Wheel", "Power", "Ctrl", "Util" };
            List<Button> catButtons = new List<Button>();
            List<Image> catBgs = new List<Image>();
            float cw = 76f;
            float cgap = 6f;
            float cstart = -((shortCats.Length * cw + (shortCats.Length - 1) * cgap) * 0.5f) + cw * 0.5f;
            for (int i = 0; i < shortCats.Length; i++)
            {
                Button cb = CreateRoundedButton($"Cat_{shortCats[i]}", hotbarContainer.transform, buttonSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cstart + i * (cw + cgap), -36f), new Vector2(cw, 26f), i == 0 ? WorkshopHUD.PaperWarmYellow : WorkshopHUD.ParchmentPaper, shortCats[i], font, out Text cTxt);
                cTxt.fontSize = 12;
                cTxt.color = WorkshopHUD.InkBlack;
                cTxt.fontStyle = FontStyle.Bold;
                catButtons.Add(cb);
                catBgs.Add(cb.GetComponent<Image>());
            }

            // 5 Clean Square Icon Slots
            GameObject hotbarBg = CreateCard("HotbarTray", hotbarContainer.transform, panelSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-240f, 4f), new Vector2(240f, 86f), WorkshopHUD.ParchmentPaper);
            List<Button> slotBtns = new List<Button>();
            List<Image> slotFrames = new List<Image>();
            List<Image> slotIcons = new List<Image>();
            List<Text> slotHotkeys = new List<Text>();
            List<Text> slotStocks = new List<Text>();

            int slots = 5;
            float sw = 82f;
            float sgap = 10f;
            float sstart = -((slots * sw + (slots - 1) * sgap) * 0.5f) + sw * 0.5f;
            List<PartDataSO> initParts = catalog != null ? catalog.GetByCategory(PartCategory.Structural) : new List<PartDataSO>();

            for (int i = 0; i < slots; i++)
            {
                float sx = sstart + i * (sw + sgap);
                GameObject frame = CreateCard($"Slot_{i + 1}", hotbarBg.transform, buttonSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx - sw * 0.5f, -34f), new Vector2(sx + sw * 0.5f, 34f), i == 0 ? WorkshopHUD.PaperWarmYellow : WorkshopHUD.ParchmentPaper);
                Button sBtn = frame.AddComponent<Button>();

                PartDataSO p = i < initParts.Count ? initParts[i] : null;
                Image iconImg = CreateCenteredIcon("Icon", frame.transform, new Vector2(44f, 44f), p != null ? p.Icon : null);
                Text hkTxt = CreateAnchoredText("Hotkey", frame.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(18f, 16f), (i + 1).ToString(), font, 11, TextAnchor.UpperLeft, WorkshopHUD.InkSepia);
                hkTxt.fontStyle = FontStyle.Bold;
                Text stTxt = CreateAnchoredText("Stock", frame.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 12f), new Vector2(26f, 16f), p != null ? "x4" : string.Empty, font, 11, TextAnchor.LowerRight, WorkshopHUD.InkBlack);
                stTxt.fontStyle = FontStyle.Bold;

                slotBtns.Add(sBtn);
                slotFrames.Add(frame.GetComponent<Image>());
                slotIcons.Add(iconImg);
                slotHotkeys.Add(hkTxt);
                slotStocks.Add(stTxt);
            }

            // === 5. CLEAN WIRING PANEL (Hidden until T pressed) ===
            BuildCleanWiringPanel(canvasObj.transform, wiringHud, controller, panelSprite, buttonSprite, font);

            // === 6. MODALS (Storybook Cream Paper + Black Ink) ===
            BuildShopModalUI(canvasObj.transform, shopUi, controller, panelSprite, buttonSprite, font);
            BuildInventoryModalUI(canvasObj.transform, inventoryUi, controller, panelSprite, buttonSprite, font, defectWarnSprite);
            BuildContractBoardModalUI(canvasObj.transform, contractBoardUi, controller, panelSprite, buttonSprite, font);
            BuildContractResultModalUI(canvasObj.transform, contractResultUi, controller, panelSprite, buttonSprite, font, passSprite, failSprite);
            BuildDisputeModalUI(canvasObj.transform, disputeModalUi, controller, panelSprite, buttonSprite, font, failSprite, heatSprite);

            hud.ConfigureCleanHudReferences(
                controller, shopUi, inventoryUi, contractBoardUi,
                moneyTxt, repTxt, heatTxt, heatIcon, dayRentTxt,
                contractTitleTxt, contractObjTxt, helpBtn, helpPanel, helpClose,
                modeBtn, modeBg, modeIconImg, modeLabel, buildSprite, simSprite,
                wireDriveBtn, wireDriveBg, wireDriveIcon, wireDriveLbl, wiringSprite,
                shopTowBtn, shopTowBg, shopTowIcon, shopTowLbl, hwSprite,
                jobsBtn, invBtn,
                hotbarContainer, selectedPartTxt,
                catButtons, catBgs,
                slotBtns, slotFrames, slotIcons, slotHotkeys, slotStocks,
                crosshairImg, contextHintTxt, toastTxt,
                defectBanner, defectAlertTxt, defectAlertIcon);
        }

        private static void BuildCleanWiringPanel(Transform root, WiringHUD wiringHud, WorkshopController controller, Sprite panelSprite, Sprite btnSprite, Font font)
        {
            GameObject panel = CreateCard("WiringHUD_Panel", root, panelSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-416f, -500f), new Vector2(-22f, -98f), WorkshopHUD.ParchmentPaper);
            Text header = CreateAnchoredText("Header", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(360f, 32f), "Click Driver Seat or Switch", font, 14, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
            header.fontStyle = FontStyle.Bold;
            Text bindTxt = CreateAnchoredText("Binding", panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(360f, 24f), "Signal [Q/E]: Throttle", font, 13, TextAnchor.MiddleLeft, WorkshopHUD.InkSepia);

            List<Button> bindBtns = new List<Button>();
            List<Image> bindBgs = new List<Image>();
            for (int i = 0; i < InputBindings.All.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                Button b = CreateRoundedButton($"Bind_{InputBindings.All[i]}", panel.transform, btnSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-118f + col * 118f, -94f - row * 36f), new Vector2(110f, 30f), WorkshopHUD.ParchmentPaper, InputBindings.All[i], font, out _);
                bindBtns.Add(b);
                bindBgs.Add(b.GetComponent<Image>());
            }

            Button clearBtn = CreateRoundedButton("ClearSource", panel.transform, btnSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-88f, -214f), new Vector2(166f, 32f), WorkshopHUD.ParchmentPaper, "Clear Source", font, out _);
            Button exitBtn = CreateRoundedButton("ExitWire", panel.transform, btnSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(88f, -214f), new Vector2(166f, 32f), WorkshopHUD.PaperWarmApricot, "Done [T]", font, out _);
            Text listTxt = CreateText("WireList", panel.transform, new Vector2(18f, 16f), new Vector2(-18f, -242f), "No wires yet.", font, 13, TextAnchor.UpperLeft, WorkshopHUD.InkBlack);

            panel.SetActive(false);
            wiringHud.ConfigureReferences(controller, panel, header, bindTxt, listTxt, clearBtn, exitBtn, bindBtns, bindBgs);
        }

        private static void BuildShopModalUI(Transform canvasRoot, ShopUI shopUi, WorkshopController controller, Sprite panelSprite, Sprite btnSprite, Font font)
        {
            GameObject modal = CreateCard("ShopModal_Panel", canvasRoot, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460f, -310f), new Vector2(460f, 310f), WorkshopHUD.ParchmentPaper);
            Text titleTxt = CreateAnchoredText("ShopTitle", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(205f, -34f), new Vector2(360f, 36f), "HARDWARE STORE", font, 22, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
            titleTxt.fontStyle = FontStyle.Bold;
            Text cashTxt = CreateAnchoredText("ShopCash", modal.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-160f, -34f), new Vector2(200f, 36f), "Cash: $500", font, 20, TextAnchor.MiddleRight, WorkshopHUD.InkGold);
            cashTxt.fontStyle = FontStyle.Bold;
            Text subTxt = CreateAnchoredText("ShopSubtitle", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(860f, 24f), "100% Certified Clean", font, 14, TextAnchor.MiddleLeft, WorkshopHUD.InkSepia);

            Button hwTab = CreateRoundedButton("Tab_Hardware", modal.transform, btnSprite, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -108f), new Vector2(214f, 36f), WorkshopHUD.PaperWarmYellow, "Hardware Store", font, out _);
            Button bmTab = CreateRoundedButton("Tab_BlackMarket", modal.transform, btnSprite, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(362f, -108f), new Vector2(230f, 36f), WorkshopHUD.ParchmentPaper, "Black Market (-40%..60%)", font, out _);
            Button refreshBtn = CreateRoundedButton("Btn_RefreshDeals", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-208f, -108f), new Vector2(148f, 36f), WorkshopHUD.PaperWarmApricot, "Refresh Deals", font, out _);
            Button closeBtn = CreateRoundedButton("Btn_CloseShop", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -108f), new Vector2(96f, 36f), WorkshopHUD.PaperSoftCoral, "Close", font, out _);

            List<GameObject> rows = new List<GameObject>();
            List<Image> icons = new List<Image>();
            List<Text> titles = new List<Text>();
            List<Text> prices = new List<Text>();
            List<Button> buyBtns = new List<Button>();
            List<Text> buyTexts = new List<Text>();

            for (int i = 0; i < 6; i++)
            {
                float yTop = -144f - i * 65f;
                GameObject row = CreateCard($"ShopRow_{i}", modal.transform, panelSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-432f, yTop - 58f), new Vector2(432f, yTop), WorkshopHUD.CardSurface);
                Image icon = CreateIcon("Icon", row.transform, new Vector2(32f, 0f), new Vector2(42f, 42f), null);
                Text rowTitle = CreateAnchoredText("Title", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(292f, 11f), new Vector2(445f, 24f), "Part Name", font, 15, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
                rowTitle.fontStyle = FontStyle.Bold;
                Text rowPrice = CreateAnchoredText("Price", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(292f, -13f), new Vector2(445f, 22f), "$20", font, 13, TextAnchor.MiddleLeft, WorkshopHUD.InkGold);
                Button buyBtn = CreateRoundedButton("BuyBtn", row.transform, btnSprite, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-84f, 0f), new Vector2(140f, 38f), WorkshopHUD.PaperWarmYellow, "Buy", font, out Text buyTxt);

                rows.Add(row); icons.Add(icon); titles.Add(rowTitle); prices.Add(rowPrice); buyBtns.Add(buyBtn); buyTexts.Add(buyTxt);
            }

            Button prevBtn = CreateRoundedButton("Prev", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-118f, 28f), new Vector2(106f, 34f), WorkshopHUD.ParchmentPaper, "< Prev", font, out _);
            Text pageTxt = CreateAnchoredText("Page", modal.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(110f, 34f), "Page 1 / 1", font, 14, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            Button nextBtn = CreateRoundedButton("Next", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(118f, 28f), new Vector2(106f, 34f), WorkshopHUD.ParchmentPaper, "Next >", font, out _);

            modal.SetActive(false);
            shopUi.ConfigureReferences(controller, modal, titleTxt, subTxt, cashTxt, pageTxt, hwTab, hwTab.GetComponent<Image>(), bmTab, bmTab.GetComponent<Image>(), refreshBtn, prevBtn, nextBtn, closeBtn, rows, icons, titles, prices, buyBtns, buyTexts);
        }

        private static void BuildInventoryModalUI(Transform canvasRoot, InventoryUI invUi, WorkshopController controller, Sprite panelSprite, Sprite btnSprite, Font font, Sprite warnSprite)
        {
            GameObject modal = CreateCard("InventoryModal_Panel", canvasRoot, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460f, -310f), new Vector2(460f, 310f), WorkshopHUD.ParchmentPaper);
            Text summaryTxt = CreateAnchoredText("InvSummary", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(360f, -34f), new Vector2(680f, 34f), "WORKSHOP INVENTORY", font, 20, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
            summaryTxt.fontStyle = FontStyle.Bold;

            Button availBtn = CreateRoundedButton("Filter_Avail", modal.transform, btnSprite, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(98f, -78f), new Vector2(148f, 34f), WorkshopHUD.PaperWarmYellow, "Available", font, out _);
            Button bmBtn = CreateRoundedButton("Filter_BM", modal.transform, btnSprite, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(262f, -78f), new Vector2(162f, 34f), WorkshopHUD.ParchmentPaper, "Black Market", font, out _);
            Button allBtn = CreateRoundedButton("Filter_All", modal.transform, btnSprite, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(414f, -78f), new Vector2(124f, 34f), WorkshopHUD.ParchmentPaper, "All Parts", font, out _);
            Button closeBtn = CreateRoundedButton("CloseInv", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -78f), new Vector2(96f, 34f), WorkshopHUD.PaperSoftCoral, "Close", font, out _);

            List<GameObject> rows = new List<GameObject>();
            List<Image> partIcons = new List<Image>();
            List<Image> warnIcons = new List<Image>();
            List<Text> titles = new List<Text>();
            List<Text> statuses = new List<Text>();
            List<Button> equipBtns = new List<Button>();
            List<Text> equipTexts = new List<Text>();

            for (int i = 0; i < 7; i++)
            {
                float yTop = -110f - i * 61f;
                GameObject row = CreateCard($"InvRow_{i}", modal.transform, panelSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-432f, yTop - 54f), new Vector2(432f, yTop), WorkshopHUD.CardSurface);
                Image pIcon = CreateIcon("PartIcon", row.transform, new Vector2(28f, 0f), new Vector2(40f, 40f), null);
                Image wIcon = CreateIcon("WarnIcon", row.transform, new Vector2(72f, 0f), new Vector2(26f, 26f), warnSprite);
                wIcon.enabled = false;
                Text title = CreateAnchoredText("Title", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(342f, 10f), new Vector2(495f, 22f), "Part Instance", font, 14, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
                title.fontStyle = FontStyle.Bold;
                Text status = CreateAnchoredText("Status", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(342f, -12f), new Vector2(495f, 20f), "Certified", font, 12, TextAnchor.MiddleLeft, WorkshopHUD.InkSepia);
                Button eqBtn = CreateRoundedButton("EquipBtn", row.transform, btnSprite, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(124f, 36f), WorkshopHUD.PaperWarmYellow, "Equip", font, out Text eqTxt);

                rows.Add(row); partIcons.Add(pIcon); warnIcons.Add(wIcon); titles.Add(title); statuses.Add(status); equipBtns.Add(eqBtn); equipTexts.Add(eqTxt);
            }

            Button prevBtn = CreateRoundedButton("Prev", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-118f, 26f), new Vector2(106f, 32f), WorkshopHUD.ParchmentPaper, "< Prev", font, out _);
            Text pageTxt = CreateAnchoredText("Page", modal.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(110f, 32f), "Page 1 / 1", font, 14, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            Button nextBtn = CreateRoundedButton("Next", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(118f, 26f), new Vector2(106f, 32f), WorkshopHUD.ParchmentPaper, "Next >", font, out _);

            modal.SetActive(false);
            invUi.ConfigureReferences(controller, modal, summaryTxt, pageTxt, warnSprite, availBtn, availBtn.GetComponent<Image>(), bmBtn, bmBtn.GetComponent<Image>(), allBtn, allBtn.GetComponent<Image>(), prevBtn, nextBtn, closeBtn, rows, partIcons, warnIcons, titles, statuses, equipBtns, equipTexts);
        }

        private static void BuildContractBoardModalUI(Transform canvasRoot, ContractBoardUI boardUi, WorkshopController controller, Sprite panelSprite, Sprite btnSprite, Font font)
        {
            GameObject modal = CreateCard("ContractBoardModal_Panel", canvasRoot, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-490f, -330f), new Vector2(490f, 330f), WorkshopHUD.ParchmentPaper);
            Text boardTitle = CreateAnchoredText("BoardTitle", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -34f), new Vector2(360f, 36f), "CONTRACT BOARD", font, 22, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
            boardTitle.fontStyle = FontStyle.Bold;
            Button closeBtn = CreateRoundedButton("CloseBoard", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -34f), new Vector2(96f, 36f), WorkshopHUD.PaperSoftCoral, "Close", font, out _);

            Text activeBanner = CreateAnchoredText("ActiveBanner", modal.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300f, -78f), new Vector2(560f, 30f), "No active job", font, 15, TextAnchor.MiddleLeft, WorkshopHUD.InkTeal);
            activeBanner.fontStyle = FontStyle.Bold;
            Button submitBtn = CreateRoundedButton("SubmitJob", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-340f, -78f), new Vector2(138f, 34f), WorkshopHUD.PaperWarmYellow, "Submit Job", font, out _);
            Button cancelBtn = CreateRoundedButton("CancelJob", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-200f, -78f), new Vector2(118f, 34f), WorkshopHUD.ParchmentPaper, "Abandon", font, out _);
            Button bailBtn = CreateRoundedButton("PayBail", modal.transform, btnSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, -78f), new Vector2(124f, 34f), WorkshopHUD.PaperWarmApricot, "Clear Heat", font, out Text bailTxt);

            List<GameObject> rows = new List<GameObject>();
            List<Text> titles = new List<Text>();
            List<Text> details = new List<Text>();
            List<Text> rewards = new List<Text>();
            List<Button> acceptBtns = new List<Button>();
            List<Text> acceptTexts = new List<Text>();

            for (int i = 0; i < 6; i++)
            {
                float yTop = -114f - i * 85f;
                GameObject row = CreateCard($"ContractRow_{i}", modal.transform, panelSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-462f, yTop - 76f), new Vector2(462f, yTop), WorkshopHUD.CardSurface);
                Text title = CreateAnchoredText("Title", row.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(280f, -18f), new Vector2(520f, 24f), "Contract", font, 15, TextAnchor.MiddleLeft, WorkshopHUD.InkBlack);
                title.fontStyle = FontStyle.Bold;
                Text detail = CreateAnchoredText("Detail", row.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(360f, 24f), new Vector2(680f, 34f), "Details", font, 12, TextAnchor.MiddleLeft, WorkshopHUD.InkSepia);
                Text reward = CreateAnchoredText("Reward", row.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-250f, -18f), new Vector2(220f, 24f), "+$200 | Fine $80", font, 14, TextAnchor.MiddleRight, WorkshopHUD.InkGold);
                reward.fontStyle = FontStyle.Bold;
                Button accBtn = CreateRoundedButton("AcceptBtn", row.transform, btnSprite, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(116f, 40f), WorkshopHUD.PaperWarmYellow, "Accept", font, out Text accTxt);

                rows.Add(row); titles.Add(title); details.Add(detail); rewards.Add(reward); acceptBtns.Add(accBtn); acceptTexts.Add(accTxt);
            }

            modal.SetActive(false);
            boardUi.ConfigureReferences(controller, modal, activeBanner, submitBtn, cancelBtn, bailBtn, bailTxt, closeBtn, rows, titles, details, rewards, acceptBtns, acceptTexts);
        }

        private static void BuildContractResultModalUI(Transform canvasRoot, ContractResultUI resultUi, WorkshopController controller, Sprite panelSprite, Sprite btnSprite, Font font, Sprite passSprite, Sprite failSprite)
        {
            GameObject modal = CreateCard("ContractResultModal_Panel", canvasRoot, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -200f), new Vector2(300f, 200f), WorkshopHUD.ParchmentPaper);
            Image icon = CreateAnchoredIcon("StatusIcon", modal.transform, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(64f, 64f), passSprite);
            Text title = CreateAnchoredText("Title", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(540f, 34f), "JOB COMPLETE", font, 20, TextAnchor.MiddleCenter, WorkshopHUD.InkTeal);
            title.fontStyle = FontStyle.Bold;
            Text payout = CreateAnchoredText("Payout", modal.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(540f, 28f), "+$200", font, 16, TextAnchor.MiddleCenter, WorkshopHUD.InkGold);
            payout.fontStyle = FontStyle.Bold;
            Text details = CreateText("Details", modal.transform, new Vector2(28f, 72f), new Vector2(-28f, -162f), string.Empty, font, 14, TextAnchor.UpperCenter, WorkshopHUD.InkBlack);
            Button contBtn = CreateRoundedButton("ContinueBtn", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(180f, 40f), WorkshopHUD.PaperWarmYellow, "Continue", font, out _);

            modal.SetActive(false);
            resultUi.ConfigureReferences(controller, modal, icon, passSprite, failSprite, title, payout, details, contBtn);
        }

        private static void BuildDisputeModalUI(Transform canvasRoot, DisputeModalUI disputeUi, WorkshopController controller, Sprite panelSprite, Sprite btnSprite, Font font, Sprite failSprite, Sprite heatSprite)
        {
            GameObject modal = CreateCard("DisputeModal_Panel", canvasRoot, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-380f, -250f), new Vector2(380f, 250f), WorkshopHUD.ParchmentPaper);
            CreateAnchoredIcon("FailIcon", modal.transform, new Vector2(0f, 1f), new Vector2(46f, -44f), new Vector2(44f, 44f), failSprite);
            Text header = CreateAnchoredText("DisputeHeader", modal.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -44f), new Vector2(-110f, 36f), "CLIENT DISPUTE", font, 20, TextAnchor.MiddleLeft, WorkshopHUD.InkCrimson);
            header.fontStyle = FontStyle.Bold;
            Text summary = CreateText("DisputeSummary", modal.transform, new Vector2(28f, 240f), new Vector2(-28f, -86f), "Requirements not met.", font, 14, TextAnchor.UpperLeft, WorkshopHUD.InkBlack);

            Button payBtn = CreateRoundedButton("Choice_PayFine", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 184f), new Vector2(680f, 54f), WorkshopHUD.CardSurface, "PAY FINE", font, out Text payTxt);
            Button fleeBtn = CreateRoundedButton("Choice_RefuseFlee", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(680f, 54f), WorkshopHUD.PaperWarmApricot, "REFUSE & FLEE (+1 Heat)", font, out Text fleeTxt);
            Button gangBtn = CreateRoundedButton("Choice_HireGang", modal.transform, btnSprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(680f, 54f), WorkshopHUD.PaperSoftCoral, "HIRE GANG (+2 Heat)", font, out Text gangTxt);

            CreateIcon("HeatBadge1", fleeBtn.transform, new Vector2(28f, 0f), new Vector2(28f, 28f), heatSprite);
            CreateIcon("HeatBadge2", gangBtn.transform, new Vector2(28f, 0f), new Vector2(28f, 28f), heatSprite);

            modal.SetActive(false);
            disputeUi.ConfigureReferences(controller, modal, header, summary, payBtn, payTxt, fleeBtn, fleeTxt, gangBtn, gangTxt);
        }

        private static GameObject CreateCard(string name, Transform parent, Sprite roundedSprite, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            Image img = go.AddComponent<Image>();
            img.color = color;
            if (roundedSprite != null)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2.0f;
            }
            return go;
        }

        private static Button CreateRoundedButton(string name, Transform parent, Sprite roundedSprite, Vector2 aMin, Vector2 aMax, Vector2 anchoredPos, Vector2 size, Color bgColor, string text, Font font, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            if (roundedSprite != null)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2.2f;
            }
            Button btn = go.AddComponent<Button>();
            labelText = CreateText("Text", go.transform, new Vector2(8f, 4f), new Vector2(-8f, -4f), text, font, 14, TextAnchor.MiddleCenter, WorkshopHUD.InkBlack);
            labelText.fontStyle = FontStyle.Bold;
            return btn;
        }

        private static Image CreateIcon(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        private static Image CreateAnchoredIcon(string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        private static Image CreateCenteredIcon(string name, Transform parent, Vector2 size, Sprite sprite)
        {
            return CreateAnchoredIcon(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, size, sprite);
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

        private static Text CreateAnchoredText(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 anchoredPos, Vector2 size, string content, Font font, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.text = content;
            return txt;
        }

        private static Sprite LoadSprite(string fileName) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtUiPath}/{fileName}");
        private static AudioClip LoadClip(string fileName) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioPath}/{fileName}");
    }
}
