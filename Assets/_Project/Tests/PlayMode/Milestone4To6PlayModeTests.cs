using System.Collections;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Simulation;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    public class Milestone4To6PlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayMode_TownGreyboxMVP_ContractDelivery_DisputeHeat_Tow_And_CleanUiModals()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Town_Greybox_MVP", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "Town_Greybox_MVP must be in Build Settings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            ContractManager contractManager = Object.FindFirstObjectByType<ContractManager>();
            EconomyManager economy = Object.FindFirstObjectByType<EconomyManager>();
            HeatManager heat = Object.FindFirstObjectByType<HeatManager>();
            WorkshopHUD hud = Object.FindFirstObjectByType<WorkshopHUD>();
            ContractBoardUI boardUi = Object.FindFirstObjectByType<ContractBoardUI>();
            ContractResultUI resultUi = Object.FindFirstObjectByType<ContractResultUI>();
            DisputeModalUI disputeUi = Object.FindFirstObjectByType<DisputeModalUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(contractManager);
            Assert.IsNotNull(economy);
            Assert.IsNotNull(heat);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(boardUi);
            Assert.IsNotNull(resultUi);
            Assert.IsNotNull(disputeUi);

            buildManager.InputEnabled = false;

            // 1. Clean UX verification: Help hidden by default; opening modal unlocks cursor cleanly
            Assert.IsFalse(hud.IsHelpPanelOpen);
            boardUi.OpenBoard();
            Assert.IsTrue(boardUi.IsOpen);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsTrue(Cursor.visible);
            boardUi.CloseBoard();
            Assert.IsFalse(boardUi.IsOpen);

            // 2. Accept Goal-Based Contract (Main Street Express -> Zone_DockA) & deliver
            ContractSO dockContract = workshop.ContractCatalog.GetById("contract_01_dock_run");
            Assert.IsNotNull(dockContract);
            Assert.IsTrue(workshop.AcceptContract(dockContract));
            int cashBefore = economy.CurrentMoney;

            BlueprintData simpleRig = new BlueprintData { blueprintId = "bp_mvp_test", name = "Dock Runner", version = 1 };
            BlueprintPartData plate = new BlueprintPartData { instanceId = "p_runner", partDataId = "metal_plate" };
            plate.SetPosition(new Vector3(0f, 0.8f, 195f)); // Inside Town_Greybox Zone_DockA (0, 0, 195)
            plate.SetRotation(Quaternion.identity);
            simpleRig.parts.Add(plate);

            buildManager.LoadBlueprint(simpleRig);
            workshop.ToggleBuildSimulate();
            Assert.AreEqual(WorkshopMode.Simulate, simManager.CurrentMode);

            // Wait physics frames for DeliveryZone trigger + steady hold evaluation
            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.AreEqual(1, contractManager.CompletedCount, "Contract should complete automatically inside Zone_DockA.");
            Assert.AreEqual(cashBefore + dockContract.RewardMoney, economy.CurrentMoney);
            Assert.IsTrue(resultUi.IsOpen, "ContractResultUI must display on PASS.");
            resultUi.CloseResult();

            // 3. Test Tow Back to Workshop from Simulate Mode
            int cashBeforeTow = economy.CurrentMoney;
            Assert.IsTrue(workshop.TowBackToWorkshop());
            yield return null;
            Assert.AreEqual(WorkshopMode.Build, simManager.CurrentMode);
            Assert.AreEqual(cashBeforeTow - 50, economy.CurrentMoney);

            // 4. Test Failed Contract -> DisputeModalUI -> Refuse & Flee (+1 Heat)
            ContractSO liftContract = workshop.ContractCatalog.GetById("contract_05_dummy_lift");
            Assert.IsTrue(workshop.AcceptContract(liftContract));
            workshop.SubmitActiveContractNow();
            yield return null;

            Assert.IsTrue(disputeUi.IsOpen, "DisputeModalUI must open on failed contract.");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsTrue(workshop.ResolveDispute(DisputeChoice.RefuseAndFlee));
            yield return null;

            Assert.IsFalse(disputeUi.IsOpen);
            Assert.AreEqual(1, heat.CurrentHeat);
        }
    }
}
