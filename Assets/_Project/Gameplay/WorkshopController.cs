using System.Collections.Generic;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay.Contracts;
using ITGI.Gameplay.Economy;
using ITGI.Simulation;
using ITGI.Simulation.Defects;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.Gameplay
{
    /// <summary>
    /// High-level Workshop & Town MVP facade in ITGI.Gameplay bridging BuildSystem, Wiring,
    /// Simulation, Inventory, Shop, DefectMonitor, Contracts, Economy, Heat, Dispute, Camera,
    /// and Audio so ITGI.UI remains cleanly decoupled from lower assemblies.
    /// </summary>
    public class WorkshopController : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private BuildManager buildManager;
        [SerializeField] private WiringManager wiringManager;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private PlayerFPSController playerController;
        [SerializeField] private CameraModeController cameraModeController;
        [SerializeField] private LocalInputSource localInputSource;
        [SerializeField] private PhysicsPartCarrier physicsPartCarrier;
        [SerializeField] private WorkshopInteractor workshopInteractor;

        [Header("M3-M6 Gameplay Systems")]
        [SerializeField] private InventoryManager inventoryManager;
        [SerializeField] private ShopManager shopManager;
        [SerializeField] private DefectMonitor defectMonitor;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private DisputeManager disputeManager;
        [SerializeField] private ContractManager contractManager;

        [Header("Workshop Spawn & Tow")]
        [SerializeField] private Vector3 workshopPlayerRespawnPos = new Vector3(0f, 1.1f, -6.5f);
        [SerializeField] private int baseTowFee = 50;

        [Header("Simulation & Global SFX")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip simulateStartSfx;
        [SerializeField] private AudioClip jointBreakSfx;

        [Header("Sandbox & Diegetic Workshop")]
        [SerializeField] private bool vehicleSandboxMode;
        [SerializeField] private bool diegeticWorkshopMode;

        [Header("Interaction")]
        [SerializeField] private float switchInteractDistance = 6f;

        private PartCategory activeCategory = PartCategory.Structural;
        private bool isModalOpen;

        // Build / Simulation
        public bool IsVehicleSandboxMode => vehicleSandboxMode;
        public bool IsDiegeticWorkshopMode => diegeticWorkshopMode;
        public bool IsPhysicsCarryMode => buildManager != null && buildManager.IsPhysicsCarryBuildMode;
        public PlayerFPSController PlayerController => playerController;
        public PhysicsPartCarrier PhysicsCarrier => physicsPartCarrier;
        public WorkshopInteractor Interactor
        {
            get
            {
                if (workshopInteractor == null)
                {
                    workshopInteractor = GetComponent<WorkshopInteractor>() ?? FindFirstObjectByType<WorkshopInteractor>();
                }
                return workshopInteractor;
            }
        }
        public bool IsCarryingPhysicsPart => physicsPartCarrier != null && physicsPartCarrier.IsCarrying;
        public PartDataSO CarriedPartData => physicsPartCarrier != null ? physicsPartCarrier.CarriedPartData : null;
        public PartDataSO HeldOrCarriedPart => IsPhysicsCarryMode ? CarriedPartData : (IsCarryingPhysicsPart ? CarriedPartData : SelectedPart);
        public bool UsesInventoryStock => inventoryManager != null && inventoryManager.UseInventoryEnforcement;
        public bool IsAnyModalOpen => isModalOpen;
        public PartCatalogSO PartCatalog => buildManager != null ? buildManager.PartCatalog : null;
        public WorkshopMode CurrentMode => simulationManager != null ? simulationManager.CurrentMode : WorkshopMode.Build;
        public int SelectedSlotIndex => buildManager != null ? buildManager.SelectedSlotIndex : -1;
        public PartDataSO SelectedPart => buildManager != null ? buildManager.SelectedPart : null;
        public PartCategory ActiveCategory => activeCategory;
        public int PartCount => buildManager != null ? buildManager.PartCount : 0;
        public int ConnectionCount => buildManager != null ? buildManager.ConnectionCount : 0;
        public int WireCount => buildManager != null ? buildManager.WireCount : 0;
        public IReadOnlyList<BlueprintWireData> CurrentWires => buildManager != null ? buildManager.Wires : null;
        public bool CanUndo => buildManager != null && buildManager.UndoRedo.CanUndo;
        public bool CanRedo => buildManager != null && buildManager.UndoRedo.CanRedo;
        public bool IsSnapAngleEnabled => buildManager != null && buildManager.SurfaceSnapper != null && buildManager.SurfaceSnapper.SnapAngleEnabled;
        public float CurrentRotationAngle => buildManager != null && buildManager.SurfaceSnapper != null ? buildManager.SurfaceSnapper.CurrentRotationAngle : 0f;
        public bool IsCursorLocked => playerController != null && playerController.IsCursorLocked;

        // Wiring
        public bool IsWiringMode => wiringManager != null && wiringManager.IsWiringMode;
        public string ActiveWireBinding => wiringManager != null ? wiringManager.ActiveBindingName : InputBindings.Throttle;
        public string SelectedWireSourceId => wiringManager != null && wiringManager.SelectedSourcePart != null ? wiringManager.SelectedSourcePart.InstanceId : string.Empty;
        public string SelectedWireSourceName => wiringManager != null && wiringManager.SelectedSourcePart != null
            ? (wiringManager.SelectedSourcePart.PartData != null ? wiringManager.SelectedSourcePart.PartData.DisplayName : wiringManager.SelectedSourcePart.InstanceId)
            : string.Empty;

        // Seat & Camera
        public bool IsSeated => simulationManager != null && simulationManager.GetOccupiedSeat() != null;
        public CameraViewMode CurrentCameraMode => cameraModeController != null ? cameraModeController.CurrentCameraMode : CameraViewMode.FirstPerson;
        public bool HasAnySeatInSimulation => simulationManager != null && simulationManager.ActiveSeats.Count > 0;

        // Shop & Inventory (M3)
        public InventoryManager Inventory => inventoryManager;
        public ShopManager Shop => shopManager;
        public IReadOnlyList<BlackMarketOffer> BlackMarketOffers => shopManager != null ? shopManager.BlackMarketOffers : null;
        public IReadOnlyList<PartInstance> OwnedPartInstances => inventoryManager != null ? inventoryManager.OwnedParts : null;
        public string SelectedInventoryInstanceId => inventoryManager != null ? inventoryManager.SelectedInstanceId : string.Empty;
        public int TotalOwnedParts => inventoryManager != null ? inventoryManager.TotalOwnedCount : 0;
        public int AvailableOwnedParts => inventoryManager != null ? inventoryManager.GetAvailableCount() : 0;

        // Economy, Heat, Contracts & Disputes (M4-M6)
        public EconomyManager Economy => economyManager;
        public HeatManager Heat => heatManager;
        public DisputeManager Dispute => disputeManager;
        public ContractManager Contracts => contractManager;
        public int CurrentMoney => economyManager != null ? economyManager.CurrentMoney : (shopManager != null ? shopManager.CurrentMoney : 0);
        public int CurrentReputation => economyManager != null ? economyManager.CurrentReputation : 50;
        public int CurrentDay => economyManager != null ? economyManager.CurrentDay : 1;
        public int DaysUntilRent => economyManager != null ? economyManager.DaysUntilRent : 7;
        public int WeeklyRentAmount => economyManager != null ? economyManager.WeeklyRentAmount : 250;
        public int CurrentDebt => economyManager != null ? economyManager.CurrentDebt : 0;
        public int CurrentHeat => heatManager != null ? heatManager.CurrentHeat : 0;
        public int CurrentTowFee => heatManager != null ? heatManager.GetTowFee(baseTowFee) : baseTowFee;
        public ContractCatalogSO ContractCatalog => contractManager != null ? contractManager.ContractCatalog : null;
        public ContractSO ActiveContract => contractManager != null ? contractManager.ActiveContract : null;
        public bool HasPendingDispute => disputeManager != null && disputeManager.HasPendingDispute;

        public float TotalMass
        {
            get
            {
                if (CurrentMode == WorkshopMode.Simulate && simulationManager != null)
                {
                    return simulationManager.TotalContraptionMass;
                }

                return buildManager != null ? buildManager.ComputeTotalBuildMass() : 0f;
            }
        }

        private void Awake()
        {
            if (buildManager == null) buildManager = GetComponent<BuildManager>();
            if (wiringManager == null) wiringManager = GetComponent<WiringManager>();
            if (simulationManager == null) simulationManager = GetComponent<SimulationManager>();
            if (localInputSource == null) localInputSource = GetComponent<LocalInputSource>();
            if (physicsPartCarrier == null) physicsPartCarrier = GetComponent<PhysicsPartCarrier>() ?? FindFirstObjectByType<PhysicsPartCarrier>();
            if (workshopInteractor == null) workshopInteractor = GetComponent<WorkshopInteractor>() ?? FindFirstObjectByType<WorkshopInteractor>();
            if (inventoryManager == null) inventoryManager = GetComponent<InventoryManager>();
            if (shopManager == null) shopManager = GetComponent<ShopManager>();
            if (defectMonitor == null) defectMonitor = GetComponent<DefectMonitor>();
            if (economyManager == null) economyManager = GetComponent<EconomyManager>();
            if (heatManager == null) heatManager = GetComponent<HeatManager>();
            if (disputeManager == null) disputeManager = GetComponent<DisputeManager>();
            if (contractManager == null) contractManager = GetComponent<ContractManager>();
            if (cameraModeController == null) cameraModeController = GetComponent<CameraModeController>() ?? FindFirstObjectByType<CameraModeController>();
            if (playerController == null) playerController = FindFirstObjectByType<PlayerFPSController>();

            if (buildManager != null)
            {
                bool bindInventory = (!vehicleSandboxMode || diegeticWorkshopMode) && inventoryManager != null;
                buildManager.SetInventoryProvider(bindInventory ? inventoryManager : null);
            }

            if (simulationManager != null && (!vehicleSandboxMode || diegeticWorkshopMode) && defectMonitor != null)
            {
                simulationManager.ConfigureDefectMonitor(defectMonitor);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ModeChangedEvent>(HandleModeChanged);
            EventBus.Subscribe<JointBrokenEvent>(HandleJointBroken);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ModeChangedEvent>(HandleModeChanged);
            EventBus.Unsubscribe<JointBrokenEvent>(HandleJointBroken);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (CurrentMode == WorkshopMode.Simulate)
            {
                if (kb.fKey.wasPressedThisFrame)
                {
                    TryInteractOrToggleSeat();
                }

                if (kb.vKey.wasPressedThisFrame)
                {
                    ToggleCameraMode();
                }

                if (kb.gKey.wasPressedThisFrame && (!IsSeated || vehicleSandboxMode))
                {
                    TowBackToWorkshop();
                }
            }
        }

        public void ConfigureReferences(
            BuildManager build,
            SimulationManager sim,
            PlayerFPSController player,
            AudioSource audioSource,
            AudioClip simStartClip,
            AudioClip jointBreakClip,
            WiringManager wiring = null,
            CameraModeController camController = null,
            LocalInputSource inputSource = null,
            InventoryManager inventory = null,
            ShopManager shop = null,
            DefectMonitor defects = null,
            EconomyManager economy = null,
            HeatManager heat = null,
            DisputeManager dispute = null,
            ContractManager contracts = null)
        {
            buildManager = build;
            simulationManager = sim;
            playerController = player;
            sfxSource = audioSource;
            simulateStartSfx = simStartClip;
            jointBreakSfx = jointBreakClip;
            wiringManager = wiring;
            cameraModeController = camController;
            localInputSource = inputSource;
            inventoryManager = inventory;
            shopManager = shop;
            defectMonitor = defects;
            economyManager = economy;
            heatManager = heat;
            disputeManager = dispute;
            contractManager = contracts;

            if (buildManager != null)
            {
                bool bindInventory = (!vehicleSandboxMode || diegeticWorkshopMode) && inventoryManager != null;
                buildManager.SetInventoryProvider(bindInventory ? inventoryManager : null);
            }

            if (simulationManager != null && (!vehicleSandboxMode || diegeticWorkshopMode) && defectMonitor != null)
            {
                simulationManager.ConfigureDefectMonitor(defectMonitor);
            }
        }

        public void SetVehicleSandboxMode(bool enabled)
        {
            vehicleSandboxMode = enabled;
            if (buildManager != null)
            {
                bool bindInventory = (!enabled || diegeticWorkshopMode) && inventoryManager != null;
                buildManager.SetInventoryProvider(bindInventory ? inventoryManager : null);
            }
        }

        public void SetDiegeticWorkshopMode(bool enabled, bool useInventoryEnforcement = true)
        {
            diegeticWorkshopMode = enabled;
            if (inventoryManager != null)
            {
                inventoryManager.UseInventoryEnforcement = useInventoryEnforcement;
            }

            if (buildManager != null)
            {
                bool bindInventory = enabled ? (useInventoryEnforcement && inventoryManager != null) : (!vehicleSandboxMode && inventoryManager != null);
                buildManager.SetInventoryProvider(bindInventory ? inventoryManager : null);
                buildManager.ConfigureDiegeticBuildOptions(emptyHanded: enabled, disableNumberKeys: enabled);
            }

            if (playerController != null)
            {
                playerController.SetPauseOwnsEscape(enabled);
            }
        }

        public void ConfigurePhysicsCarrier(PhysicsPartCarrier carrier)
        {
            physicsPartCarrier = carrier;
        }

        public bool PickUpPartFromShelf(PartDataSO partData, AudioClip pickupSfx = null)
        {
            if (partData == null || buildManager == null || CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            if (UsesInventoryStock && GetAvailablePartCount(partData.PartId) <= 0)
            {
                EventBus.Publish(new WorkshopNotificationEvent(
                    $"อะไหล่หมด: {partData.DisplayName} — สั่งซื้อเพิ่มได้ที่คอมพิวเตอร์โรงรถ",
                    isWarning: true));
                return false;
            }

            if (IsWiringMode)
            {
                ToggleWiringMode();
            }

            activeCategory = partData.Category;

            if (IsPhysicsCarryMode && physicsPartCarrier != null)
            {
                return physicsPartCarrier.SpawnAndCarryFromShelf(partData, pickupSfx);
            }

            bool selected = buildManager.SelectPartById(partData.PartId);
            if (!selected)
            {
                return false;
            }

            if (sfxSource != null && pickupSfx != null)
            {
                sfxSource.PlayOneShot(pickupSfx);
            }

            EventBus.Publish(new WorkshopNotificationEvent($"หยิบ {partData.DisplayName} แล้ว"));
            return true;
        }

        public bool GrabLoosePart(
            LoosePhysicsPart loosePart,
            GrabInputMode grabMode = GrabInputMode.HoldLeftMouse,
            bool trackLiveMouseButton = false)
        {
            if (loosePart == null || physicsPartCarrier == null || CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            if (IsWiringMode)
            {
                ToggleWiringMode();
            }

            return physicsPartCarrier.GrabPart(loosePart, grabMode, trackLiveMouseButton);
        }

        public bool PickUpLoosePart(LoosePhysicsPart loosePart)
        {
            return GrabLoosePart(loosePart, GrabInputMode.ToggleE, trackLiveMouseButton: false);
        }

        public void DropHeldPart()
        {
            if (IsCarryingPhysicsPart && physicsPartCarrier != null)
            {
                physicsPartCarrier.DropCarriedPart();
                return;
            }

            buildManager?.ClearSelectedPart();
        }

        public void OpenWorkshopComputer(AudioClip openSfx = null, string initialTab = "shop")
        {
            if (sfxSource != null && openSfx != null)
            {
                sfxSource.PlayOneShot(openSfx);
            }

            EventBus.Publish(new ComputerTerminalRequestedEvent(initialTab));
        }

        public bool SpawnStarterCar()
        {
            if (buildManager == null)
            {
                return false;
            }

            if (CurrentMode == WorkshopMode.Simulate)
            {
                ToggleBuildSimulate();
                RespawnPlayerInWorkshop();
            }

            if (IsWiringMode)
            {
                ToggleWiringMode();
            }

            physicsPartCarrier?.ClearAllLooseParts(returnToInventory: true);

            BlueprintData starterBp = VehiclePresetFactory.CreateStarterCarBlueprint();
            buildManager.LoadBlueprint(starterBp);
            EventBus.Publish(new WorkshopNotificationEvent("เสกรถเริ่มต้นแล้ว! กด [Tab] เพื่อขับทดสอบ"));
            return true;
        }

        // --- M4 Tow / Free Sandbox Reset Back to Workshop ---
        public bool TowBackToWorkshop()
        {
            if (CurrentMode != WorkshopMode.Simulate)
            {
                return false;
            }

            if (vehicleSandboxMode)
            {
                ToggleBuildSimulate();
                RespawnPlayerInWorkshop();
                EventBus.Publish(new WorkshopNotificationEvent("กลับมาที่ลานประกอบรถแล้ว"));
                return true;
            }

            int fee = CurrentTowFee;
            bool charged = false;
            if (economyManager != null && economyManager.CanAfford(fee))
            {
                economyManager.TrySpend(fee);
                charged = true;
            }

            ToggleBuildSimulate();
            RespawnPlayerInWorkshop();

            EventBus.Publish(new WorkshopNotificationEvent(
                charged ? $"เรียกรถลากกลับโรงรถ (-฿{fee})" : "รถลากฉุกเฉินกลับโรงรถ (ฟรี)"));
            return true;
        }

        public void RespawnPlayerInWorkshop()
        {
            if (playerController == null)
            {
                return;
            }

            CharacterController cc = playerController.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerController.transform.position = workshopPlayerRespawnPos;
            playerController.transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
        }

        // --- M5 Contracts ---
        public bool AcceptContract(ContractSO contract) => contractManager != null && contractManager.AcceptContract(contract);
        public void AbandonActiveContract() => contractManager?.AbandonActiveContract();
        public ContractEvaluationResult SubmitActiveContractNow() => contractManager?.EvaluateAndFinalizeActiveContract();
        public bool IsContractCompleted(string contractId) => contractManager != null && contractManager.IsContractCompleted(contractId);
        public string GetCompactObjectiveText() => contractManager != null ? contractManager.GetCompactObjectiveLine() : "ยังไม่ได้รับงาน";

        // --- M6 Disputes & Economy ---
        public bool ResolveDispute(DisputeChoice choice) => disputeManager != null && disputeManager.ResolveDispute(choice);
        public bool PayBailReduceHeat() => heatManager != null && heatManager.TryPayBailToReduceHeat(economyManager);
        public bool PayDebt(int amount) => economyManager != null && economyManager.TryPayDebt(amount);

        // --- M3 Shop & Inventory ---
        public int GetHardwarePrice(PartDataSO part) => shopManager != null ? shopManager.GetHardwarePrice(part) : (part != null ? part.BasePrice : 0);
        public int GetAvailablePartCount(string partDataId) => inventoryManager != null ? inventoryManager.GetAvailableCount(partDataId) : 0;
        public bool BuyFromHardwareStore(PartDataSO part) => shopManager != null && shopManager.TryBuyFromHardwareStore(part, out _);
        public bool BuyFromBlackMarketOffer(string offerId) => shopManager != null && shopManager.TryBuyBlackMarketOffer(offerId, out _);
        public bool BuyFromBlackMarketDirect(PartDataSO part) => shopManager != null && shopManager.TryBuyFromBlackMarket(part, out _);

        public void RefreshBlackMarketDeals()
        {
            if (shopManager != null)
            {
                shopManager.RefreshBlackMarketDeals();
                EventBus.Publish(new WorkshopNotificationEvent("สุ่มสินค้าตลาดมืดรอบใหม่แล้ว"));
            }
        }

        public bool SelectInventoryInstanceForPlacement(string instanceId)
        {
            if (inventoryManager == null || buildManager == null)
            {
                return false;
            }

            PartInstance inst = inventoryManager.GetInstance(instanceId);
            if (inst == null || inst.IsPlacedInWorkshop || inst.PartData == null)
            {
                return false;
            }

            if (!inventoryManager.SelectSpecificInstance(instanceId))
            {
                return false;
            }

            SetActiveCategory(inst.PartData.Category);
            buildManager.SelectPartById(inst.PartDataId);
            EventBus.Publish(new WorkshopNotificationEvent($"เลือกถือ: {inst.GetDisplayLabel()}"));
            return true;
        }

        public void SetModalOpenState(bool modalOpen)
        {
            isModalOpen = modalOpen;
            if (modalOpen)
            {
                MobileInputBridge.ResetAllInputs();
            }

            if (modalOpen && physicsPartCarrier != null && physicsPartCarrier.IsCarrying)
            {
                physicsPartCarrier.DropCarriedPart(playAudio: false);
            }

            if (buildManager != null)
            {
                buildManager.InputEnabled = !modalOpen;
            }

            if (playerController != null)
            {
                playerController.LookInputSuppressed = false;
                playerController.MovementAndLookEnabled = !modalOpen && !IsSeated;
                playerController.SetCursorLocked(!modalOpen);
            }
        }

        // --- Build & Wiring ---
        public List<PartDataSO> GetPartsInActiveCategory()
        {
            if (PartCatalog == null) return new List<PartDataSO>();
            return PartCatalog.GetByCategory(activeCategory);
        }

        public void SetActiveCategory(PartCategory category)
        {
            activeCategory = category;
            if (buildManager != null) buildManager.SetActiveHotkeyCategory(category);
            List<PartDataSO> categoryParts = GetPartsInActiveCategory();
            if (categoryParts.Count > 0 && buildManager != null)
            {
                buildManager.SelectPartById(categoryParts[0].PartId);
            }
        }

        public void SelectPartSlotInActiveCategory(int slotIndex)
        {
            List<PartDataSO> categoryParts = GetPartsInActiveCategory();
            if (slotIndex >= 0 && slotIndex < categoryParts.Count && buildManager != null)
            {
                buildManager.SelectPartById(categoryParts[slotIndex].PartId);
            }
        }

        public void SelectPartSlot(int index) { buildManager?.SelectPartByIndex(index); }
        public void SelectPartById(string partId) { buildManager?.SelectPartById(partId); }
        public void ToggleBuildSimulate() { buildManager?.ToggleBuildSimulate(); }
        public void ToggleWiringMode() { wiringManager?.ToggleWiringMode(); }
        public void SetWireBinding(string bindingName) { wiringManager?.SetActiveBinding(bindingName); }
        public void CycleWireBinding(int step) { wiringManager?.CycleBinding(step); }
        public void ClearWiringSelection() { wiringManager?.ClearSelection(); }
        public bool RemoveWire(string sourcePartId, string targetPartId, string bindingName) => wiringManager != null && wiringManager.TryRemoveWire(sourcePartId, targetPartId, bindingName);

        public bool TryPlaceSelectedPart() => buildManager != null && buildManager.TryPlaceSelectedPart();
        public bool TryRemoveAimedPart() => buildManager != null && buildManager.TryRemoveAimedPart();

        public void RotateSelectedPartStep(int direction = 1)
        {
            if (buildManager == null || buildManager.SurfaceSnapper == null)
            {
                return;
            }

            if (buildManager.SurfaceSnapper.SnapAngleEnabled)
            {
                buildManager.SurfaceSnapper.RotateStep(direction);
            }
            else
            {
                buildManager.SurfaceSnapper.RotateFine(Mathf.Sign(direction) * 15f);
            }
        }

        public bool HandleWiringClickAtCrosshair()
        {
            if (wiringManager == null || buildManager == null)
            {
                return false;
            }

            return wiringManager.HandleClickOnPart(buildManager.RaycastBuildPart());
        }

        public bool HandleWiringCancelOrRemoveAtCrosshair()
        {
            if (wiringManager == null || buildManager == null)
            {
                return false;
            }

            return wiringManager.HandleSecondaryActionOnPart(buildManager.RaycastBuildPart());
        }

        public bool HasWireForBinding(string bindingName)
        {
            if (string.IsNullOrEmpty(bindingName) || buildManager == null)
            {
                return false;
            }

            IReadOnlyList<BlueprintWireData> wireList = buildManager.Wires;
            if (wireList == null)
            {
                return false;
            }

            for (int i = 0; i < wireList.Count; i++)
            {
                if (wireList[i] != null && wireList[i].bindingName == bindingName)
                {
                    return true;
                }
            }

            return false;
        }

        public string GetPartDisplayLabel(string instanceId)
        {
            if (buildManager == null) return instanceId;
            ContraptionPart part = buildManager.GetPartById(instanceId);
            return part != null && part.PartData != null ? part.PartData.DisplayName : instanceId;
        }

        public void ToggleCameraMode()
        {
            if (cameraModeController != null)
            {
                cameraModeController.ToggleCameraMode();
            }
        }

        public bool TryInteractOrToggleSeat()
        {
            if (CurrentMode != WorkshopMode.Simulate || simulationManager == null)
            {
                return false;
            }

            SeatController occupied = simulationManager.GetOccupiedSeat();
            if (occupied != null)
            {
                occupied.ExitSeat();
                return true;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                int contraptionMask = 1 << GameLayers.Contraption;
                if (Physics.Raycast(ray, out RaycastHit hit, switchInteractDistance, contraptionMask, QueryTriggerInteraction.Ignore))
                {
                    ControlSwitchController sw = hit.collider.GetComponentInParent<ControlSwitchController>();
                    if (sw != null)
                    {
                        sw.ToggleSwitch();
                        EventBus.Publish(new WorkshopNotificationEvent(sw.IsSwitchedOn ? "สวิตช์ควบคุม: เปิด" : "สวิตช์ควบคุม: ปิด"));
                        return true;
                    }
                }
            }

            Vector3 refPos = playerController != null ? playerController.transform.position : Vector3.zero;
            SeatController nearestSeat = simulationManager.FindNearestSeat(refPos);
            if (nearestSeat != null && localInputSource != null)
            {
                nearestSeat.EnterSeat(localInputSource);
                return true;
            }

            EventBus.Publish(new WorkshopNotificationEvent("กรุณาวางเบาะคนขับก่อนขับทดสอบ", isWarning: true));
            return false;
        }

        public void Undo() { buildManager?.Undo(); }
        public void Redo() { buildManager?.Redo(); }
        public void QuickSaveBlueprint(string blueprintName = "quicksave") { buildManager?.SaveCurrentBlueprint(blueprintName); }
        public void QuickLoadBlueprint(string blueprintName = "quicksave") { buildManager?.LoadBlueprintFromFile(blueprintName); }
        public void ClearWorkshop()
        {
            if (CurrentMode == WorkshopMode.Simulate)
            {
                ToggleBuildSimulate();
                RespawnPlayerInWorkshop();
            }

            physicsPartCarrier?.ClearAllLooseParts(returnToInventory: true);
            buildManager?.ClearAllParts();
        }
        public void ToggleSnapRotation() { buildManager?.SurfaceSnapper?.ToggleSnapMode(); }
        public void ToggleCursorLock() { playerController?.ToggleCursorLock(); }

        private void HandleModeChanged(ModeChangedEvent evt)
        {
            MobileInputBridge.ResetAllInputs();

            if (evt.CurrentMode == WorkshopMode.Simulate)
            {
                if (sfxSource != null && simulateStartSfx != null)
                {
                    sfxSource.PlayOneShot(simulateStartSfx);
                }

                // In Vehicle Sandbox mode, auto-board the Driver Seat immediately for instant driving!
                if (vehicleSandboxMode &&
                    simulationManager != null &&
                    localInputSource != null &&
                    simulationManager.ActiveSeats.Count > 0 &&
                    simulationManager.GetOccupiedSeat() == null)
                {
                    simulationManager.ActiveSeats[0].EnterSeat(localInputSource);
                }
            }
            else if (evt.CurrentMode == WorkshopMode.Build && vehicleSandboxMode && playerController != null)
            {
                if (Vector3.Distance(playerController.transform.position, workshopPlayerRespawnPos) > 16f)
                {
                    RespawnPlayerInWorkshop();
                }
            }
        }

        private void HandleJointBroken(JointBrokenEvent evt)
        {
            if (sfxSource != null && jointBreakSfx != null)
            {
                sfxSource.PlayOneShot(jointBreakSfx);
            }

            EventBus.Publish(new WorkshopNotificationEvent($"จุดเชื่อมขาด! ({evt.BreakForce:F0} N)", isWarning: true));
        }
    }
}
