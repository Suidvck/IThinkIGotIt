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
    /// <summary>
    /// End-to-end counterfeit loop: print at the workshop PC sticker tab -> physical sheet appears on the
    /// printer tray -> drag it with the physics hand -> [Z] slap it onto a black market part ->
    /// IsSpecHidden = true and the customer's spec inspection is 85-95% fooled.
    /// </summary>
    public class FakeSpecStickerPlayModeTests
    {
        [UnityTest]
        public IEnumerator PrintDragSlapPeel_FakeSpecSticker_HidesBlackMarketSpecFromCustomer()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "Vehicle_Sandbox must be registered in Build Settings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            PhysicsPartCarrier carrier = Object.FindFirstObjectByType<PhysicsPartCarrier>();
            StickerPrinter printer = Object.FindFirstObjectByType<StickerPrinter>();
            WorkshopComputerTerminalUI terminal = Object.FindFirstObjectByType<WorkshopComputerTerminalUI>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(carrier);
            Assert.IsNotNull(printer, "3D sticker printer must exist in the workshop.");
            Assert.IsNotNull(terminal);

            buildManager.InputEnabled = false;

            // 1. The workshop PC has a 3rd Thai tab "ปริ้นสติ๊กเกอร์ปลอม"
            terminal.OpenTerminal("stickers");
            yield return null;
            Assert.IsTrue(terminal.IsOpen);
            Assert.AreEqual(WorkshopComputerTerminalUI.TerminalTab.FakeStickers, terminal.ActiveTab);
            terminal.CloseTerminal();
            yield return null;

            // 2. Black market part welded on the build pad (hidden trait = real spec customers must not see)
            PartDataSO plateData = buildManager.PartCatalog.GetById("metal_plate");
            Assert.IsNotNull(plateData);
            ContraptionPart bmPart = buildManager.CommitPhysicsWeldedPart(
                plateData,
                "bm_test_plate",
                "trait_overheat",
                new Vector3(0.4f, 0.35f, 0.2f),
                Quaternion.identity,
                null,
                Vector3.zero,
                Vector3.up,
                autoWire: false);
            Assert.IsNotNull(bmPart, "Black market part must be weldable for the camouflage test.");
            Assert.IsTrue(bmPart.HasRealSpecDefect);
            Assert.IsFalse(bmPart.IsSpecHidden);

            // 3. Order the premium counterfeit grade from the PC -> paper slides out of the printer tray
            int moneyBefore = workshop.CurrentMoney;
            StickerPrinter printerRef = printer;
            Assert.IsTrue(printerRef.TryPrint(FakeStickerGrade.PremiumForgedMot), "Printing a sticker must succeed.");
            yield return null;
            yield return null;

            Assert.AreEqual(1, printerRef.PrintCount);
            Assert.AreEqual(moneyBefore - 25, workshop.CurrentMoney, "Premium fake sticker must cost $25.");
            FakeSpecSticker printed = printerRef.LastPrinted;
            Assert.IsNotNull(printed, "Printed sticker must exist on the printer tray.");
            Assert.AreEqual(FakeStickerGrade.PremiumForgedMot, printed.Grade);
            Assert.AreEqual(0.95f, printed.CamouflageEffectiveness, 0.0001f);
            Assert.IsFalse(printed.IsSpecHidden);

            LoosePhysicsPart looseSticker = printed.GetComponent<LoosePhysicsPart>();
            Assert.IsNotNull(looseSticker, "Printed sticker must be a draggable LoosePhysicsPart sheet.");

            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            // B4: the sheet must settle ON the tray, not drop off the desk — at most 5 cm vertically
            // and still within arm's reach of the tray point horizontally.
            Vector3 trayPoint = printerRef.TrayOutputPoint.position;
            float verticalDrop = Mathf.Abs(printed.transform.position.y - trayPoint.y);
            float horizontalOffset = new Vector2(
                printed.transform.position.x - trayPoint.x,
                printed.transform.position.z - trayPoint.z).magnitude;

            Assert.LessOrEqual(verticalDrop, 0.05f,
                $"Printed sheet must rest on the tray within 5 cm vertically (dropped {verticalDrop:F3} m).");
            Assert.LessOrEqual(horizontalOffset, 0.30f,
                $"Printed sheet must stay on the tray/desk (drifted {horizontalOffset:F2} m horizontally).");

            BoxCollider solids = null;
            BoxCollider[] cols = printerRef.GetComponentsInChildren<BoxCollider>(true);
            for (int c = 0; c < cols.Length; c++)
            {
                if (cols[c].gameObject.name.Contains("Printer_SolidCollider")) solids = cols[c];
            }
            Assert.IsNotNull(solids, "Printer must keep its solid desk collider.");
            Vector3 sheetLocalInPrinter = solids.transform.InverseTransformPoint(printed.transform.position);
            Vector3 sheetHalf = solids.size * 0.5f;
            bool sheetInsidePrinterBox =
                Mathf.Abs(sheetLocalInPrinter.x - solids.center.x) < sheetHalf.x &&
                Mathf.Abs(sheetLocalInPrinter.y - solids.center.y) < sheetHalf.y &&
                Mathf.Abs(sheetLocalInPrinter.z - solids.center.z) < sheetHalf.z;
            Assert.IsFalse(sheetInsidePrinterBox,
                "Printed sheet must come out in front of the printer, not inside its collider box.");
            Assert.Greater(Vector3.Dot(printerRef.TrayOutputPoint.forward, printed.transform.position - printerRef.transform.position), 0f,
                "Sticker must slide out toward the player side.");
            Assert.IsFalse(looseSticker.Body.isKinematic, "Printed sheet must fall as live physics.");

            // 4. Hold-LMB hand drag the sticker just like a car part
            Assert.IsTrue(workshop.GrabLoosePart(looseSticker, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false));
            yield return null;
            Assert.IsTrue(carrier.IsCarrying);
            Assert.IsTrue(carrier.IsCarryingSticker, "Carrier must know it holds a fake spec sticker, not a build part.");

            // 5. Hover the sheet over the black market part -> Thai [Z] slap prompt
            carrier.SetCarriedWorldPoseForTest(bmPart.transform.position + Vector3.up * 0.30f, Quaternion.identity);
            yield return null;

            Assert.AreEqual(bmPart, carrier.CurrentWeldTarget, "Sticker must detect the welded part underneath it.");
            Assert.IsTrue(carrier.CanWeldNow, "Sticker can be slapped once it hovers a welded part.");
            StringAssert.Contains("[Z] แปะสติ๊กเกอร์ปลอมทับ", carrier.GetCarryPromptText());

            // 6. Press [Z] -> locks onto the surface, IsSpecHidden = true, drives with the vehicle
            Assert.IsTrue(carrier.TryWeldCarriedPart(), "[Z] must slap the sticker on instead of welding a part.");
            yield return null;

            Assert.IsFalse(carrier.IsCarrying, "Slapping the sticker must release the physics hand.");
            Assert.IsTrue(printed.IsApplied);
            Assert.AreSame(bmPart.transform, printed.transform.parent, "Slapped sticker must become a child of the part.");
            Assert.IsTrue(bmPart.IsSpecHidden, "IsSpecHidden must be true after slapping the fake sticker over the spec.");
            Assert.AreEqual(0.95f, bmPart.CamouflageEffectiveness, 0.0001f);
            Assert.AreEqual(1, buildManager.PartCount, "Stickers must not add vehicle parts to the build.");
            Assert.IsTrue(printed.GetComponent<Rigidbody>().isKinematic);
            Assert.IsFalse(printed.GetComponent<Collider>().enabled);

            // 7. Customer inspection: the 95% sticker fools the customer, the unstickered part does not
            System.Collections.Generic.List<ContraptionPart> deliveredParts = new System.Collections.Generic.List<ContraptionPart> { bmPart };
            SpecCamouflageReport fooled = CustomerSpecInspection.EvaluateParts(deliveredParts, "contract_test", 0.90f);
            Assert.AreEqual(1, fooled.RiskPartCount);
            Assert.AreEqual(1, fooled.HiddenPartCount, "Premium sticker must hide a 0.90 roll (95% hide chance).");
            Assert.AreEqual(0, fooled.DetectedPartCount);

            SpecCamouflageReport caught = CustomerSpecInspection.EvaluateParts(deliveredParts, "contract_test", 0.99f);
            Assert.AreEqual(1, caught.DetectedPartCount, "Above 95% the customer still catches the real spec.");

            // 8. [X] peel removes the sticker and restores the real spec
            Assert.IsTrue(printed.Peel());
            yield return null;
            Assert.IsFalse(bmPart.IsSpecHidden, "Peeling must restore the visible real spec.");
            Assert.IsNull(printed.transform.parent);
            Assert.IsTrue(printed.GetComponent<Collider>().enabled);
            Assert.IsFalse(printed.GetComponent<Rigidbody>().isKinematic);
        }

        [UnityTest]
        public IEnumerator PrintRejectsWhenBroke_AndTraySheetsAreUniquePhysicsSheets()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            StickerPrinter printer = Object.FindFirstObjectByType<StickerPrinter>();
            Assert.IsNotNull(workshop);
            Assert.IsNotNull(printer);

            // Drain the wallet down so the cheap grade is unaffordable.
            workshop.Economy.TrySpend(workshop.CurrentMoney);
            yield return null;
            Assert.AreEqual(0, workshop.CurrentMoney);
            Assert.IsFalse(printer.CanAfford(FakeStickerGrade.AuthenticClaim100));
            Assert.IsFalse(printer.TryPrint(FakeStickerGrade.AuthenticClaim100), "Broke players cannot print stickers.");
            Assert.AreEqual(0, printer.PrintCount);

            // Fund the workshop again and print both grades -> two distinct physical sheets.
            workshop.Economy.AddMoney(200);
            yield return null;
            Assert.IsTrue(printer.TryPrint(FakeStickerGrade.AuthenticClaim100));
            yield return null;
            FakeSpecSticker cheap = printer.LastPrinted;
            Assert.IsNotNull(cheap);
            Assert.AreEqual(0.85f, cheap.CamouflageEffectiveness, 0.0001f);
            Assert.AreEqual(15, cheap.Price);

            for (int i = 0; i < 90; i++)
            {
                yield return null;
            }

            yield return new WaitForSeconds(1.4f);
            Assert.IsFalse(printer.IsPrinting, "Printer must be ready again after the cooldown.");
            Assert.IsTrue(printer.TryPrint(FakeStickerGrade.PremiumForgedMot));
            yield return null;
            FakeSpecSticker premium = printer.LastPrinted;
            Assert.IsNotNull(premium);
            Assert.AreNotSame(cheap, premium, "Each print must spawn its own sticker sheet.");
            Assert.AreEqual(0.95f, premium.CamouflageEffectiveness, 0.0001f);
            Assert.AreEqual(2, printer.PrintCount);
        }

        [UnityTest]
        public IEnumerator ContractDelivery_UnstickeredBlackMarketPart_IsCaughtByCustomerAndFailsTheJob()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            ContractManager contracts = Object.FindFirstObjectByType<ContractManager>();
            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(contracts);

            buildManager.InputEnabled = false;

            PartDataSO plateData = buildManager.PartCatalog.GetById("metal_plate");
            ContraptionPart bmPart = buildManager.CommitPhysicsWeldedPart(
                plateData,
                "bm_contract_plate",
                "trait_overheat",
                new Vector3(-0.3f, 0.35f, 0.1f),
                Quaternion.identity,
                null,
                Vector3.zero,
                Vector3.up,
                autoWire: false);
            Assert.IsNotNull(bmPart);
            Assert.IsTrue(bmPart.HasRealSpecDefect);

            ContractSO job = workshop.ContractCatalog.GetById("contract_01_dock_run");
            Assert.IsNotNull(job);
            Assert.IsTrue(workshop.AcceptContract(job));

            workshop.ToggleBuildSimulate();
            yield return null;
            yield return null;
            Assert.AreEqual(WorkshopMode.Simulate, workshop.CurrentMode, "Contract delivery happens in Simulate mode.");

            ContractEvaluationResult result = workshop.SubmitActiveContractNow();
            yield return null;

            Assert.IsNotNull(result);
            Assert.IsNotNull(result.Camouflage, "Contract result must carry the customer spec inspection report.");
            Assert.AreEqual(1, result.CamouflageRiskCount, "The black market plate must be counted as a spec risk.");
            Assert.AreEqual(1, result.CamouflageDetectedCount, "An unstickered black market part must be spotted by the customer.");
            Assert.AreEqual(ContractOutcome.Fail, result.Outcome, "Customer catching the real spec must fail the delivery.");
            StringAssert.Contains("ลูกค้าจับสเปกจริงได้", result.SummaryText);

            workshop.Dispute?.ResolveDispute(DisputeChoice.PayFine);
            workshop.ToggleBuildSimulate();
            yield return null;
        }
    }
}
