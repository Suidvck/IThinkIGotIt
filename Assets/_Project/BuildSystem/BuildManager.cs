using System;
using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using ITGI.Data;
using ITGI.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.BuildSystem
{
    /// <summary>
    /// Controls Build Mode placement, Ghost preview, Surface-Snap + Welding, Undo/Redo,
    /// Blueprint Save/Load JSON, and transitions into SimulationManager.
    /// </summary>
    public class BuildManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private PartCatalogSO partCatalog;
        [SerializeField] private SurfaceSnapper surfaceSnapper;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private WiringManager wiringManager;
        [SerializeField] private Camera buildCamera;
        [SerializeField] private Transform contraptionRoot;

        [Header("Ghost Preview Materials")]
        [SerializeField] private Material ghostValidMaterial;
        [SerializeField] private Material ghostInvalidMaterial;

        [Header("Build Options")]
        [SerializeField] private bool autoWeldNearbyParts = true;
        [SerializeField] private float maxRemoveDistance = 12f;
        [SerializeField] private string quickSaveName = "quicksave";
        [SerializeField] private bool startEmptyHanded;
        [SerializeField] private bool disableHotbarNumberKeys;
        [SerializeField] private bool physicsCarryBuildMode;

        [Header("SFX (Optional)")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip placeSfx;
        [SerializeField] private AudioClip weldSfx;
        [SerializeField] private AudioClip removeSfx;

        private readonly Dictionary<string, ContraptionPart> spawnedParts = new Dictionary<string, ContraptionPart>();
        private readonly List<BlueprintConnectionData> connections = new List<BlueprintConnectionData>();
        private readonly List<BlueprintWireData> wires = new List<BlueprintWireData>();
        private readonly UndoRedoManager undoRedo = new UndoRedoManager(100);

        private int nextPartCounter = 1;
        private int nextConnectionCounter = 1;
        private int selectedSlotIndex = -1;
        private PartDataSO selectedPart;
        private PartCategory activeHotkeyCategory = PartCategory.Structural;

        private GameObject ghostObject;
        private Renderer[] ghostRenderers;
        private SnapResult latestSnap;
        private ContraptionPart manualWeldFirstPart;
        private bool inputEnabled = true;
        private bool interactableAimOverride;
        private IPartInventoryProvider inventoryProvider;

        public PartCatalogSO PartCatalog => partCatalog;
        public SurfaceSnapper SurfaceSnapper => surfaceSnapper;
        public SimulationManager SimulationManager => simulationManager;
        public WiringManager WiringManager => wiringManager;
        public UndoRedoManager UndoRedo => undoRedo;
        public PartDataSO SelectedPart => selectedPart;
        public int SelectedSlotIndex => selectedSlotIndex;
        public WorkshopMode CurrentMode => simulationManager != null ? simulationManager.CurrentMode : WorkshopMode.Build;
        public int PartCount => spawnedParts.Count;
        public int ConnectionCount => connections.Count;
        public int WireCount => wires.Count;
        public IReadOnlyDictionary<string, ContraptionPart> SpawnedParts => spawnedParts;
        public IReadOnlyList<BlueprintConnectionData> Connections => connections;
        public IReadOnlyList<BlueprintWireData> Wires => wires;
        public bool StartEmptyHanded => startEmptyHanded;
        public bool IsPhysicsCarryBuildMode => physicsCarryBuildMode;
        public bool IsHoldingPart => !physicsCarryBuildMode && selectedPart != null;
        public bool HasGhostPreviewObject => ghostObject != null;
        public bool IsGhostPreviewVisible => ghostObject != null && ghostObject.activeSelf;
        public Material GhostValidMaterial => ghostValidMaterial;
        public Material GhostInvalidMaterial => ghostInvalidMaterial;
        public bool InputEnabled
        {
            get => inputEnabled;
            set => inputEnabled = value;
        }

        private void Awake()
        {
            if (surfaceSnapper == null)
            {
                surfaceSnapper = GetComponent<SurfaceSnapper>();
            }

            if (simulationManager == null)
            {
                simulationManager = GetComponent<SimulationManager>();
            }

            if (wiringManager == null)
            {
                wiringManager = GetComponent<WiringManager>();
            }

            if (buildCamera == null)
            {
                buildCamera = Camera.main;
            }

            if (contraptionRoot == null)
            {
                GameObject rootObj = new GameObject("ContraptionRoot");
                contraptionRoot = rootObj.transform;
            }
        }

        private void Start()
        {
            if (physicsCarryBuildMode)
            {
                startEmptyHanded = true;
                disableHotbarNumberKeys = true;
                selectedSlotIndex = -1;
                selectedPart = null;
                DestroyGhost();
                return;
            }

            if (!startEmptyHanded && partCatalog != null && partCatalog.Count > 0 && selectedPart == null)
            {
                SelectPartByIndex(0);
            }
        }

        private void OnDestroy()
        {
            DestroyGhost();
        }

        private void Update()
        {
            if (!inputEnabled)
            {
                SetGhostVisible(false);
                return;
            }

            HandleGlobalHotkeys();

            if (CurrentMode != WorkshopMode.Build)
            {
                SetGhostVisible(false);
                return;
            }

            if (wiringManager != null && wiringManager.IsWiringMode)
            {
                SetGhostVisible(false);
                return;
            }

            if (physicsCarryBuildMode)
            {
                if (ghostObject != null)
                {
                    DestroyGhost();
                }
                if (selectedPart != null)
                {
                    selectedPart = null;
                    selectedSlotIndex = -1;
                }
                HandlePhysicsCarryUtilityHotkeys();
                return;
            }

            HandleBuildModeInput();
            UpdateGhostPreview();
        }

        public void ConfigureReferences(
            PartCatalogSO catalog,
            SurfaceSnapper snapper,
            SimulationManager simManager,
            Camera cam,
            Transform root,
            Material validMat,
            Material invalidMat,
            AudioSource audioSource,
            AudioClip placeClip,
            AudioClip weldClip,
            AudioClip removeClip)
        {
            partCatalog = catalog;
            surfaceSnapper = snapper;
            simulationManager = simManager;
            buildCamera = cam;
            contraptionRoot = root;
            ghostValidMaterial = validMat;
            ghostInvalidMaterial = invalidMat;
            sfxSource = audioSource;
            placeSfx = placeClip;
            weldSfx = weldClip;
            removeSfx = removeClip;
        }

        public void ConfigureWiringManager(WiringManager wiring)
        {
            wiringManager = wiring;
        }

        public void SetInventoryProvider(IPartInventoryProvider provider)
        {
            inventoryProvider = provider;
        }

        public void ConfigureDiegeticBuildOptions(bool emptyHanded, bool disableNumberKeys)
        {
            startEmptyHanded = emptyHanded;
            disableHotbarNumberKeys = disableNumberKeys;
            if (emptyHanded && selectedPart != null)
            {
                ClearSelectedPart();
            }
        }

        public void SetPhysicsCarryBuildMode(bool enabled)
        {
            physicsCarryBuildMode = enabled;
            if (enabled)
            {
                startEmptyHanded = true;
                disableHotbarNumberKeys = true;
                ghostValidMaterial = null;
                ghostInvalidMaterial = null;
                ClearSelectedPart();
            }
        }

        public bool TryReservePartForLoosePickup(
            PartDataSO partAsset,
            out string reservedInstanceId,
            out string hiddenTraitId)
        {
            reservedInstanceId = null;
            hiddenTraitId = null;

            if (partAsset == null)
            {
                return false;
            }

            if (inventoryProvider != null && inventoryProvider.UseInventoryEnforcement)
            {
                if (!inventoryProvider.TryReserveForPlacement(partAsset.PartId, out string id, out string traitId))
                {
                    EventBus.Publish(new WorkshopNotificationEvent(
                        $"อะไหล่หมด: {partAsset.DisplayName} — สั่งซื้อเพิ่มได้ที่คอมพิวเตอร์โรงรถ",
                        isWarning: true));
                    return false;
                }

                reservedInstanceId = string.IsNullOrWhiteSpace(id) || spawnedParts.ContainsKey(id)
                    ? GeneratePartInstanceId()
                    : id;
                hiddenTraitId = traitId;
                return true;
            }

            reservedInstanceId = GeneratePartInstanceId();
            return true;
        }

        public void ReturnLoosePartToInventory(string instanceId, string partDataId, string hiddenTraitId)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || string.IsNullOrWhiteSpace(partDataId))
            {
                return;
            }

            inventoryProvider?.ReturnToInventory(instanceId, partDataId, hiddenTraitId);
        }

        public ContraptionPart CommitPhysicsWeldedPart(
            PartDataSO partAsset,
            string reservedInstanceId,
            string hiddenTraitId,
            Vector3 position,
            Quaternion rotation,
            IReadOnlyList<ContraptionPart> weldTargets,
            Vector3 weldWorldPoint,
            Vector3 weldAxis,
            bool autoWire = true)
        {
            if (CurrentMode != WorkshopMode.Build || partAsset == null)
            {
                return null;
            }

            string finalId = string.IsNullOrWhiteSpace(reservedInstanceId) || spawnedParts.ContainsKey(reservedInstanceId)
                ? GeneratePartInstanceId()
                : reservedInstanceId;

            BlueprintPartData partRecord = new BlueprintPartData
            {
                instanceId = finalId,
                partDataId = partAsset.PartId,
                hiddenTraitId = hiddenTraitId
            };
            partRecord.SetPosition(position);
            partRecord.SetRotation(rotation);

            List<BlueprintConnectionData> newConnections = new List<BlueprintConnectionData>();
            if (partAsset.CanBeWelded && weldTargets != null && weldTargets.Count > 0)
            {
                Quaternion invNewRot = Quaternion.Inverse(rotation);
                Vector3 axis = weldAxis.sqrMagnitude > 0.001f ? weldAxis.normalized : Vector3.up;

                for (int i = 0; i < weldTargets.Count; i++)
                {
                    ContraptionPart target = weldTargets[i];
                    if (target == null || target.InstanceId == finalId) continue;
                    if (target.PartData != null && !target.PartData.CanBeWelded) continue;

                    Vector3 point = i == 0 ? weldWorldPoint : (position + target.transform.position) * 0.5f;
                    BlueprintConnectionData conn = new BlueprintConnectionData
                    {
                        connectionId = GenerateConnectionId(),
                        partAId = finalId,
                        partBId = target.InstanceId,
                        jointType = ResolveConnectionJointType(partAsset, target.PartData)
                    };
                    conn.SetAnchorA(invNewRot * (point - position));
                    conn.SetAnchorB(target.transform.InverseTransformPoint(point));
                    conn.SetAxis(axis);
                    newConnections.Add(conn);
                }
            }

            PlacePartCommand cmd = new PlacePartCommand(this, partRecord, newConnections);
            undoRedo.ExecuteCommand(cmd);

            ContraptionPart weldedPart = GetPartById(finalId);
            if (weldedPart != null && autoWire)
            {
                AutoWireContraptionForPart(weldedPart);
            }

            return weldedPart;
        }

        public bool DetachWeldedPartForUnweld(string instanceId, out BlueprintPartData detachedPartData)
        {
            detachedPartData = null;
            if (CurrentMode != WorkshopMode.Build || string.IsNullOrWhiteSpace(instanceId))
            {
                return false;
            }

            if (!spawnedParts.TryGetValue(instanceId, out ContraptionPart part) || part == null)
            {
                return false;
            }

            detachedPartData = part.ToBlueprintPartData();
            List<BlueprintConnectionData> attachedConnections = CollectConnectionsForPart(instanceId);
            List<BlueprintWireData> attachedWires = CollectWiresForPart(instanceId);

            for (int i = 0; i < attachedWires.Count; i++)
            {
                BlueprintWireData w = attachedWires[i];
                RemoveWireInternal(w.sourcePartId, w.targetPartId, w.bindingName);
            }

            for (int i = 0; i < attachedConnections.Count; i++)
            {
                RemoveConnectionInternal(attachedConnections[i].connectionId);
            }

            DespawnPartInternal(instanceId);
            if (manualWeldFirstPart == part)
            {
                manualWeldFirstPart = null;
            }

            // Clear undo stack entries referencing the now-loose physics instance to avoid ghost re-spawns
            undoRedo.Clear();
            return true;
        }

        public int AutoWireContraptionForPart(ContraptionPart part)
        {
            if (part == null || part.PartData == null)
            {
                return 0;
            }

            int added = 0;
            string partType = part.PartData.PartId;

            if (partType == "driver_seat")
            {
                foreach (KeyValuePair<string, ContraptionPart> kvp in spawnedParts)
                {
                    ContraptionPart other = kvp.Value;
                    if (other == null || other == part || other.PartData == null) continue;
                    added += TryAutoWireSeatToTarget(part, other);
                }
            }
            else
            {
                foreach (KeyValuePair<string, ContraptionPart> kvp in spawnedParts)
                {
                    ContraptionPart seat = kvp.Value;
                    if (seat == null || seat == part || seat.PartData == null) continue;
                    if (seat.PartData.PartId == "driver_seat")
                    {
                        added += TryAutoWireSeatToTarget(seat, part);
                    }
                }
            }

            return added;
        }

        private int TryAutoWireSeatToTarget(ContraptionPart seat, ContraptionPart target)
        {
            if (seat == null || target == null || target.PartData == null) return 0;

            int count = 0;
            string tid = target.PartData.PartId;
            if (tid == "small_wheel" || tid == "large_wheel")
            {
                if (TryAddWireIfMissing(seat.InstanceId, target.InstanceId, InputBindings.Throttle)) count++;
                if (TryAddWireIfMissing(seat.InstanceId, target.InstanceId, InputBindings.Brake)) count++;

                // Front wheels (in front of seat forward axis) receive Steer automatically
                Vector3 seatToWheel = target.transform.position - seat.transform.position;
                if (Vector3.Dot(seat.transform.forward, seatToWheel) >= -0.05f)
                {
                    if (TryAddWireIfMissing(seat.InstanceId, target.InstanceId, InputBindings.Steer)) count++;
                }
            }
            else if (tid == "electric_motor" || tid == "gas_engine")
            {
                if (TryAddWireIfMissing(seat.InstanceId, target.InstanceId, InputBindings.Throttle)) count++;
            }
            else if (tid == "headlight_horn")
            {
                if (TryAddWireIfMissing(seat.InstanceId, target.InstanceId, InputBindings.Horn)) count++;
                if (TryAddWireIfMissing(seat.InstanceId, target.InstanceId, InputBindings.Lights)) count++;
            }

            return count;
        }

        private bool TryAddWireIfMissing(string sourceId, string targetId, string binding)
        {
            if (HasWire(sourceId, targetId, binding))
            {
                return false;
            }

            AddWireInternal(new BlueprintWireData
            {
                sourcePartId = sourceId,
                targetPartId = targetId,
                bindingName = binding
            });
            return true;
        }

        private void HandlePhysicsCarryUtilityHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            bool ctrlHeld = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            bool shiftHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            if (ctrlHeld && kb.zKey.wasPressedThisFrame)
            {
                if (shiftHeld) Redo();
                else Undo();
            }
            else if (ctrlHeld && kb.yKey.wasPressedThisFrame)
            {
                Redo();
            }

            if (kb.f5Key.wasPressedThisFrame)
            {
                SaveCurrentBlueprint(quickSaveName);
            }

            if (kb.f9Key.wasPressedThisFrame)
            {
                LoadBlueprintFromFile(quickSaveName);
            }
        }

        public void SetInteractableAimOverride(bool aimingInteractable)
        {
            interactableAimOverride = aimingInteractable;
            if (aimingInteractable)
            {
                SetGhostVisible(false);
            }
        }

        public void ClearSelectedPart()
        {
            selectedSlotIndex = -1;
            selectedPart = null;
            DestroyGhost();
            EventBus.Publish(new SelectedPartChangedEvent(string.Empty, -1));
        }

        public void SetActiveHotkeyCategory(PartCategory category)
        {
            activeHotkeyCategory = category;
        }

        public bool SelectPartInActiveCategory(int slotInCategory)
        {
            if (partCatalog == null)
            {
                return false;
            }

            List<PartDataSO> list = partCatalog.GetByCategory(activeHotkeyCategory);
            if (slotInCategory < 0 || slotInCategory >= list.Count)
            {
                return false;
            }

            return SelectPartById(list[slotInCategory].PartId);
        }

        public bool SelectPartByIndex(int index)
        {
            if (physicsCarryBuildMode)
            {
                DestroyGhost();
                selectedSlotIndex = -1;
                selectedPart = null;
                return false;
            }

            if (partCatalog == null || index < 0 || index >= partCatalog.Count)
            {
                return false;
            }

            PartDataSO part = partCatalog.GetAt(index);
            if (part == null)
            {
                return false;
            }

            selectedSlotIndex = index;
            selectedPart = part;
            RebuildGhostObject();
            EventBus.Publish(new SelectedPartChangedEvent(part.PartId, index));
            return true;
        }

        public bool SelectPartById(string partId)
        {
            if (physicsCarryBuildMode)
            {
                DestroyGhost();
                selectedSlotIndex = -1;
                selectedPart = null;
                return false;
            }

            if (partCatalog == null)
            {
                return false;
            }

            for (int i = 0; i < partCatalog.Count; i++)
            {
                PartDataSO part = partCatalog.GetAt(i);
                if (part != null && part.PartId == partId)
                {
                    return SelectPartByIndex(i);
                }
            }

            return false;
        }

        public bool TryPlaceSelectedPart()
        {
            if (physicsCarryBuildMode)
            {
                return false;
            }

            if (CurrentMode != WorkshopMode.Build || selectedPart == null || !latestSnap.HasHit || !latestSnap.IsValidPlacement)
            {
                return false;
            }

            return TryPlacePartAt(selectedPart, latestSnap.Position, latestSnap.Rotation, latestSnap);
        }

        public bool TryPlacePartDirectly(
            PartDataSO partAsset,
            Vector3 position,
            Quaternion rotation,
            ContraptionPart weldTarget = null)
        {
            if (CurrentMode != WorkshopMode.Build || partAsset == null)
            {
                return false;
            }

            SnapResult syntheticSnap = new SnapResult
            {
                HasHit = true,
                IsValidPlacement = true,
                Position = position,
                Rotation = rotation,
                HitPoint = weldTarget != null ? (position + weldTarget.transform.position) * 0.5f : position,
                SurfaceNormal = Vector3.up,
                TargetPart = weldTarget,
                NearbyWeldCandidates = weldTarget != null
                    ? new List<ContraptionPart> { weldTarget }
                    : new List<ContraptionPart>()
            };

            return TryPlacePartAt(partAsset, position, rotation, syntheticSnap);
        }

        private bool TryPlacePartAt(
            PartDataSO partAsset,
            Vector3 position,
            Quaternion rotation,
            SnapResult snap)
        {
            string newPartId;
            string traitId = null;

            if (inventoryProvider != null && inventoryProvider.UseInventoryEnforcement)
            {
                if (!inventoryProvider.TryReserveForPlacement(partAsset.PartId, out string reservedId, out string reservedTraitId))
                {
                    EventBus.Publish(new WorkshopNotificationEvent(
                        $"อะไหล่หมด: {partAsset.DisplayName} — สั่งซื้อเพิ่มได้ที่คอมพิวเตอร์โรงรถ",
                        isWarning: true));
                    return false;
                }

                newPartId = string.IsNullOrWhiteSpace(reservedId) || spawnedParts.ContainsKey(reservedId)
                    ? GeneratePartInstanceId()
                    : reservedId;
                traitId = reservedTraitId;
            }
            else
            {
                newPartId = GeneratePartInstanceId();
            }

            BlueprintPartData partRecord = new BlueprintPartData
            {
                instanceId = newPartId,
                partDataId = partAsset.PartId,
                hiddenTraitId = traitId
            };
            partRecord.SetPosition(position);
            partRecord.SetRotation(rotation);

            List<BlueprintConnectionData> newConnections = BuildAutoWeldConnections(
                partRecord,
                partAsset,
                snap);

            PlacePartCommand cmd = new PlacePartCommand(this, partRecord, newConnections);
            undoRedo.ExecuteCommand(cmd);

            PlaySfx(placeSfx);
            if (newConnections.Count > 0)
            {
                PlaySfx(weldSfx);
            }

            if (startEmptyHanded &&
                selectedPart == partAsset &&
                inventoryProvider != null &&
                inventoryProvider.UseInventoryEnforcement &&
                !inventoryProvider.HasAvailablePart(partAsset.PartId))
            {
                ClearSelectedPart();
                EventBus.Publish(new WorkshopNotificationEvent($"วาง {partAsset.DisplayName} ชิ้นสุดท้ายแล้ว — สั่งซื้อเพิ่มได้ที่คอมพิวเตอร์"));
            }

            return true;
        }

        public bool TryRemoveAimedPart()
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            ContraptionPart target = RaycastBuildPart();
            if (target == null)
            {
                return false;
            }

            return RemovePartWithUndo(target.InstanceId);
        }

        public bool RemovePartWithUndo(string instanceId)
        {
            if (CurrentMode != WorkshopMode.Build || string.IsNullOrEmpty(instanceId))
            {
                return false;
            }

            if (!spawnedParts.TryGetValue(instanceId, out ContraptionPart part) || part == null)
            {
                return false;
            }

            BlueprintPartData partSnapshot = part.ToBlueprintPartData();
            List<BlueprintConnectionData> attachedConnections = CollectConnectionsForPart(instanceId);
            List<BlueprintWireData> attachedWires = CollectWiresForPart(instanceId);

            RemovePartCommand cmd = new RemovePartCommand(this, partSnapshot, attachedConnections, attachedWires);
            undoRedo.ExecuteCommand(cmd);
            PlaySfx(removeSfx);

            if (manualWeldFirstPart == part)
            {
                manualWeldFirstPart = null;
            }

            return true;
        }

        public bool TryManualWeldStep()
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            ContraptionPart aimed = RaycastBuildPart();
            if (aimed == null)
            {
                manualWeldFirstPart = null;
                EventBus.Publish(new WorkshopNotificationEvent("ยกเลิกการเลือกจุดเชื่อม"));
                return false;
            }

            if (manualWeldFirstPart == null)
            {
                manualWeldFirstPart = aimed;
                EventBus.Publish(new WorkshopNotificationEvent($"เริ่มเชื่อม: {aimed.PartData?.DisplayName ?? aimed.InstanceId} (เล็งชิ้นที่สองแล้วกด B)"));
                return true;
            }

            if (manualWeldFirstPart == aimed)
            {
                manualWeldFirstPart = null;
                EventBus.Publish(new WorkshopNotificationEvent("ยกเลิกการเชื่อม"));
                return false;
            }

            if (HasConnectionBetween(manualWeldFirstPart.InstanceId, aimed.InstanceId))
            {
                EventBus.Publish(new WorkshopNotificationEvent("ชิ้นส่วนนี้เชื่อมติดกันอยู่แล้ว", true));
                manualWeldFirstPart = null;
                return false;
            }

            Vector3 weldPoint = (manualWeldFirstPart.transform.position + aimed.transform.position) * 0.5f;
            BlueprintConnectionData conn = CreateWeldConnectionData(manualWeldFirstPart, aimed, weldPoint, Vector3.up);
            WeldConnectionCommand cmd = new WeldConnectionCommand(this, conn);
            undoRedo.ExecuteCommand(cmd);
            PlaySfx(weldSfx);
            EventBus.Publish(new WorkshopNotificationEvent("Welded parts together"));

            manualWeldFirstPart = null;
            return true;
        }

        public bool Undo()
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            bool done = undoRedo.Undo();
            if (done)
            {
                PlaySfx(removeSfx);
            }
            return done;
        }

        public bool Redo()
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            bool done = undoRedo.Redo();
            if (done)
            {
                PlaySfx(placeSfx);
            }
            return done;
        }

        public void ToggleBuildSimulate()
        {
            if (simulationManager == null)
            {
                Debug.LogWarning("[BuildManager] SimulationManager reference is missing.");
                return;
            }

            if (simulationManager.CurrentMode == WorkshopMode.Build)
            {
                if (wiringManager != null && wiringManager.IsWiringMode)
                {
                    wiringManager.SetWiringMode(false);
                }

                manualWeldFirstPart = null;
                SetGhostVisible(false);
                BlueprintData snapshot = ExportCurrentBlueprint("ActiveSession");
                simulationManager.EnterSimulateMode(snapshot, spawnedParts);
            }
            else
            {
                simulationManager.ExitSimulateMode(restoredBlueprint =>
                {
                    LoadBlueprintInternal(restoredBlueprint, clearUndoStack: false, publishLoadEvent: false);
                });
            }
        }

        public BlueprintData ExportCurrentBlueprint(string blueprintName = "Workshop Blueprint")
        {
            BlueprintData bp = new BlueprintData
            {
                blueprintId = "bp_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                name = string.IsNullOrWhiteSpace(blueprintName) ? "Workshop Blueprint" : blueprintName,
                version = BlueprintSerializer.CurrentSchemaVersion
            };

            foreach (KeyValuePair<string, ContraptionPart> kvp in spawnedParts)
            {
                if (kvp.Value != null)
                {
                    bp.parts.Add(kvp.Value.ToBlueprintPartData());
                }
            }

            for (int i = 0; i < connections.Count; i++)
            {
                bp.connections.Add(connections[i].Clone());
            }

            for (int i = 0; i < wires.Count; i++)
            {
                bp.wires.Add(wires[i].Clone());
            }

            return bp;
        }

        public string SaveCurrentBlueprint(string blueprintName = null)
        {
            string targetName = string.IsNullOrWhiteSpace(blueprintName) ? quickSaveName : blueprintName;
            BlueprintData bp = ExportCurrentBlueprint(targetName);
            string path = BlueprintSerializer.SaveToFile(bp, targetName);
            EventBus.Publish(new WorkshopNotificationEvent($"Saved blueprint: {targetName}"));
            return path;
        }

        public bool LoadBlueprintFromFile(string blueprintName = null)
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                ToggleBuildSimulate();
            }

            string targetName = string.IsNullOrWhiteSpace(blueprintName) ? quickSaveName : blueprintName;
            if (!BlueprintSerializer.TryLoadFromFile(targetName, out BlueprintData bp))
            {
                EventBus.Publish(new WorkshopNotificationEvent($"Blueprint not found: {targetName}", true));
                return false;
            }

            LoadBlueprintInternal(bp, clearUndoStack: true, publishLoadEvent: true);
            EventBus.Publish(new WorkshopNotificationEvent($"Loaded blueprint: {bp.name} ({bp.parts.Count} parts)"));
            return true;
        }

        public void LoadBlueprint(BlueprintData blueprint)
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                ToggleBuildSimulate();
            }

            LoadBlueprintInternal(blueprint, clearUndoStack: true, publishLoadEvent: true);
        }

        public void ClearAllParts()
        {
            if (CurrentMode != WorkshopMode.Build)
            {
                return;
            }

            ClearScenePartsOnly();
            inventoryProvider?.ReleaseAllPlacedParts();
            undoRedo.Clear();
            manualWeldFirstPart = null;
            EventBus.Publish(new WorkshopNotificationEvent("ล้างลานประกอบรถเรียบร้อย"));
        }

        public float ComputeTotalBuildMass()
        {
            float total = 0f;
            foreach (KeyValuePair<string, ContraptionPart> kvp in spawnedParts)
            {
                if (kvp.Value != null && kvp.Value.PartData != null)
                {
                    total += kvp.Value.PartData.BaseMass;
                }
            }
            return total;
        }

        private void HandleGlobalHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.tabKey.wasPressedThisFrame)
            {
                ToggleBuildSimulate();
            }
        }

        private void HandleBuildModeInput()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null)
            {
                if (!disableHotbarNumberKeys)
                {
                    if (kb.digit1Key.wasPressedThisFrame) SelectPartInActiveCategory(0);
                    else if (kb.digit2Key.wasPressedThisFrame) SelectPartInActiveCategory(1);
                    else if (kb.digit3Key.wasPressedThisFrame) SelectPartInActiveCategory(2);
                    else if (kb.digit4Key.wasPressedThisFrame) SelectPartInActiveCategory(3);
                    else if (kb.digit5Key.wasPressedThisFrame) SelectPartInActiveCategory(4);
                }

                bool ctrlHeld = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                bool shiftHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (ctrlHeld && kb.zKey.wasPressedThisFrame)
                {
                    if (shiftHeld) Redo();
                    else Undo();
                }
                else if (ctrlHeld && kb.yKey.wasPressedThisFrame)
                {
                    Redo();
                }

                if (surfaceSnapper != null && !interactableAimOverride)
                {
                    if (kb.rKey.wasPressedThisFrame)
                    {
                        surfaceSnapper.ToggleSnapMode();
                        EventBus.Publish(new WorkshopNotificationEvent(
                            surfaceSnapper.SnapAngleEnabled ? "การหมุน: ล็อกทีละ 15°" : "การหมุน: อิสระ"));
                    }

                    if (surfaceSnapper.SnapAngleEnabled)
                    {
                        if (kb.qKey.wasPressedThisFrame) surfaceSnapper.RotateStep(-1);
                        if (kb.eKey.wasPressedThisFrame) surfaceSnapper.RotateStep(1);
                    }
                    else
                    {
                        if (kb.qKey.isPressed) surfaceSnapper.RotateFine(-surfaceSnapper.FineRotateSpeed * Time.deltaTime);
                        if (kb.eKey.isPressed) surfaceSnapper.RotateFine(surfaceSnapper.FineRotateSpeed * Time.deltaTime);
                    }
                }

                if (kb.bKey.wasPressedThisFrame)
                {
                    TryManualWeldStep();
                }

                if (kb.xKey.wasPressedThisFrame)
                {
                    if (!TryRemoveAimedPart() && startEmptyHanded && selectedPart != null)
                    {
                        ClearSelectedPart();
                    }
                }

                if (kb.f5Key.wasPressedThisFrame)
                {
                    SaveCurrentBlueprint(quickSaveName);
                }

                if (kb.f9Key.wasPressedThisFrame)
                {
                    LoadBlueprintFromFile(quickSaveName);
                }

                if (kb.cKey.wasPressedThisFrame && ctrlHeld)
                {
                    ClearAllParts();
                }
            }

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (surfaceSnapper != null && !interactableAimOverride && Mathf.Abs(scrollY) > 0.01f)
                {
                    if (surfaceSnapper.SnapAngleEnabled)
                    {
                        surfaceSnapper.RotateStep(scrollY > 0f ? 1 : -1);
                    }
                    else
                    {
                        surfaceSnapper.RotateFine(Mathf.Sign(scrollY) * 5f);
                    }
                }

                if (mouse.leftButton.wasPressedThisFrame && !interactableAimOverride)
                {
                    TryPlaceSelectedPart();
                }
                else if (mouse.rightButton.wasPressedThisFrame)
                {
                    if (!TryRemoveAimedPart() && startEmptyHanded && selectedPart != null)
                    {
                        ClearSelectedPart();
                    }
                }
            }
        }

        private void UpdateGhostPreview()
        {
            if (physicsCarryBuildMode)
            {
                DestroyGhost();
                return;
            }

            if (interactableAimOverride || selectedPart == null || surfaceSnapper == null || buildCamera == null)
            {
                SetGhostVisible(false);
                return;
            }

            Ray aimRay = GetAimRay();
            bool hasHit = surfaceSnapper.TryComputeSnap(aimRay, selectedPart, out latestSnap);

            EventBus.Publish(new PlacementStatusChangedEvent(
                hasHit,
                latestSnap.IsValidPlacement,
                latestSnap.StatusMessage,
                surfaceSnapper.SnapAngleEnabled,
                surfaceSnapper.CurrentRotationAngle));

            if (!hasHit)
            {
                SetGhostVisible(false);
                return;
            }

            if (ghostObject == null)
            {
                RebuildGhostObject();
            }

            if (ghostObject != null)
            {
                SetGhostVisible(true);
                ghostObject.transform.SetPositionAndRotation(latestSnap.Position, latestSnap.Rotation);
                ApplyGhostMaterial(latestSnap.IsValidPlacement ? ghostValidMaterial : ghostInvalidMaterial);
            }
        }

        private Ray GetAimRay()
        {
            return buildCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        public ContraptionPart GetPartById(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId))
            {
                return null;
            }

            return spawnedParts.TryGetValue(instanceId, out ContraptionPart part) ? part : null;
        }

        public bool HasWire(string sourcePartId, string targetPartId, string bindingName)
        {
            for (int i = 0; i < wires.Count; i++)
            {
                BlueprintWireData w = wires[i];
                if (w.sourcePartId == sourcePartId &&
                    w.targetPartId == targetPartId &&
                    w.bindingName == bindingName)
                {
                    return true;
                }
            }
            return false;
        }

        public List<BlueprintWireData> CollectWiresForPart(string partInstanceId)
        {
            List<BlueprintWireData> result = new List<BlueprintWireData>();
            for (int i = 0; i < wires.Count; i++)
            {
                BlueprintWireData w = wires[i];
                if (w.sourcePartId == partInstanceId || w.targetPartId == partInstanceId)
                {
                    result.Add(w.Clone());
                }
            }
            return result;
        }

        internal void AddWireInternal(BlueprintWireData wire)
        {
            if (wire == null || HasWire(wire.sourcePartId, wire.targetPartId, wire.bindingName))
            {
                return;
            }

            wires.Add(wire.Clone());
            EventBus.Publish(new WireAddedEvent(wire.sourcePartId, wire.targetPartId, wire.bindingName));
        }

        internal bool RemoveWireInternal(string sourcePartId, string targetPartId, string bindingName)
        {
            for (int i = wires.Count - 1; i >= 0; i--)
            {
                BlueprintWireData w = wires[i];
                if (w.sourcePartId == sourcePartId &&
                    w.targetPartId == targetPartId &&
                    w.bindingName == bindingName)
                {
                    wires.RemoveAt(i);
                    EventBus.Publish(new WireRemovedEvent(sourcePartId, targetPartId, bindingName));
                    return true;
                }
            }
            return false;
        }

        public ContraptionPart RaycastBuildPart()
        {
            if (buildCamera == null)
            {
                return null;
            }

            int buildLayerMask = 1 << GameLayers.BuildPreview;
            if (Physics.Raycast(GetAimRay(), out RaycastHit hit, maxRemoveDistance, buildLayerMask, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.GetComponentInParent<ContraptionPart>();
            }

            return null;
        }

        private List<BlueprintConnectionData> BuildAutoWeldConnections(
            BlueprintPartData newPartData,
            PartDataSO partAsset,
            SnapResult snap)
        {
            List<BlueprintConnectionData> list = new List<BlueprintConnectionData>();
            if (partAsset == null || !partAsset.CanBeWelded)
            {
                return list;
            }

            Vector3 newPos = newPartData.GetPosition();
            Quaternion newRot = newPartData.GetRotation();
            Quaternion invNewRot = Quaternion.Inverse(newRot);

            List<ContraptionPart> targets = new List<ContraptionPart>();
            if (snap.TargetPart != null && (snap.TargetPart.PartData == null || snap.TargetPart.PartData.CanBeWelded))
            {
                targets.Add(snap.TargetPart);
            }

            if (autoWeldNearbyParts && snap.NearbyWeldCandidates != null)
            {
                for (int i = 0; i < snap.NearbyWeldCandidates.Count; i++)
                {
                    ContraptionPart candidate = snap.NearbyWeldCandidates[i];
                    if (candidate != null && !targets.Contains(candidate))
                    {
                        targets.Add(candidate);
                    }
                }
            }

            for (int i = 0; i < targets.Count; i++)
            {
                ContraptionPart other = targets[i];
                Vector3 weldWorldPoint = i == 0 && other == snap.TargetPart
                    ? snap.HitPoint
                    : (newPos + other.transform.position) * 0.5f;

                Vector3 anchorA = invNewRot * (weldWorldPoint - newPos);
                Vector3 anchorB = other.transform.InverseTransformPoint(weldWorldPoint);

                string resolvedJointType = ResolveConnectionJointType(partAsset, other.PartData);
                BlueprintConnectionData conn = new BlueprintConnectionData
                {
                    connectionId = GenerateConnectionId(),
                    partAId = newPartData.instanceId,
                    partBId = other.InstanceId,
                    jointType = resolvedJointType
                };
                conn.SetAnchorA(anchorA);
                conn.SetAnchorB(anchorB);
                conn.SetAxis(snap.SurfaceNormal);
                list.Add(conn);
            }

            return list;
        }

        private BlueprintConnectionData CreateWeldConnectionData(
            ContraptionPart partA,
            ContraptionPart partB,
            Vector3 weldWorldPoint,
            Vector3 axis)
        {
            string resolvedJointType = ResolveConnectionJointType(partA.PartData, partB.PartData);
            BlueprintConnectionData conn = new BlueprintConnectionData
            {
                connectionId = GenerateConnectionId(),
                partAId = partA.InstanceId,
                partBId = partB.InstanceId,
                jointType = resolvedJointType
            };
            conn.SetAnchorA(partA.transform.InverseTransformPoint(weldWorldPoint));
            conn.SetAnchorB(partB.transform.InverseTransformPoint(weldWorldPoint));
            conn.SetAxis(axis);
            return conn;
        }

        private static string ResolveConnectionJointType(PartDataSO partA, PartDataSO partB)
        {
            if (partA != null && partA.DefaultJointType != JointTypeNames.Fixed)
            {
                return partA.DefaultJointType;
            }

            if (partB != null && partB.DefaultJointType != JointTypeNames.Fixed)
            {
                return partB.DefaultJointType;
            }

            return JointTypeNames.Fixed;
        }

        private ContraptionPart SpawnPartInternal(BlueprintPartData partDataRecord)
        {
            if (partCatalog == null || partDataRecord == null)
            {
                return null;
            }

            PartDataSO asset = partCatalog.GetById(partDataRecord.partDataId);
            if (asset == null)
            {
                Debug.LogWarning($"[BuildManager] Unknown partDataId '{partDataRecord.partDataId}'.");
                return null;
            }

            GameObject instanceObj;
            if (asset.Prefab != null)
            {
                instanceObj = Instantiate(asset.Prefab, partDataRecord.GetPosition(), partDataRecord.GetRotation(), contraptionRoot);
            }
            else
            {
                instanceObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                instanceObj.transform.SetParent(contraptionRoot, true);
                instanceObj.transform.SetPositionAndRotation(partDataRecord.GetPosition(), partDataRecord.GetRotation());
                instanceObj.transform.localScale = asset.DefaultSize;
            }

            instanceObj.name = $"{asset.PartId}_{partDataRecord.instanceId}";
            ContraptionPart contraptionPart = instanceObj.GetComponent<ContraptionPart>();
            if (contraptionPart == null)
            {
                contraptionPart = instanceObj.AddComponent<ContraptionPart>();
            }

            contraptionPart.Initialize(partDataRecord.instanceId, asset, partDataRecord.hiddenTraitId);
            contraptionPart.SetBuildModeState();

            spawnedParts[partDataRecord.instanceId] = contraptionPart;
            EventBus.Publish(new PartPlacedEvent(partDataRecord.instanceId, asset.PartId, partDataRecord.GetPosition()));
            return contraptionPart;
        }

        private void DespawnPartInternal(string instanceId)
        {
            if (!spawnedParts.TryGetValue(instanceId, out ContraptionPart part))
            {
                return;
            }

            string partDataId = part != null && part.PartData != null ? part.PartData.PartId : string.Empty;
            spawnedParts.Remove(instanceId);

            if (part != null)
            {
                part.ClearHostedJoints();
                if (Application.isPlaying)
                {
                    Destroy(part.gameObject);
                }
                else
                {
                    DestroyImmediate(part.gameObject);
                }
            }

            EventBus.Publish(new PartRemovedEvent(instanceId, partDataId));
        }

        private void AddConnectionInternal(BlueprintConnectionData connection)
        {
            if (connection == null)
            {
                return;
            }

            connections.Add(connection.Clone());
            Vector3 weldPos = Vector3.zero;
            if (spawnedParts.TryGetValue(connection.partAId, out ContraptionPart partA) && partA != null)
            {
                weldPos = partA.transform.TransformPoint(connection.GetAnchorA());
            }

            EventBus.Publish(new PartsWeldedEvent(connection.connectionId, connection.partAId, connection.partBId, weldPos));
        }

        private void RemoveConnectionInternal(string connectionId)
        {
            for (int i = connections.Count - 1; i >= 0; i--)
            {
                if (connections[i].connectionId == connectionId)
                {
                    connections.RemoveAt(i);
                }
            }
        }

        private List<BlueprintConnectionData> CollectConnectionsForPart(string partInstanceId)
        {
            List<BlueprintConnectionData> result = new List<BlueprintConnectionData>();
            for (int i = 0; i < connections.Count; i++)
            {
                BlueprintConnectionData c = connections[i];
                if (c.partAId == partInstanceId || c.partBId == partInstanceId)
                {
                    result.Add(c.Clone());
                }
            }
            return result;
        }

        private bool HasConnectionBetween(string idA, string idB)
        {
            for (int i = 0; i < connections.Count; i++)
            {
                BlueprintConnectionData c = connections[i];
                if ((c.partAId == idA && c.partBId == idB) || (c.partAId == idB && c.partBId == idA))
                {
                    return true;
                }
            }
            return false;
        }

        private void LoadBlueprintInternal(BlueprintData blueprint, bool clearUndoStack, bool publishLoadEvent)
        {
            ClearScenePartsOnly();
            if (clearUndoStack)
            {
                undoRedo.Clear();
            }

            if (blueprint == null)
            {
                return;
            }

            if (blueprint.parts != null)
            {
                for (int i = 0; i < blueprint.parts.Count; i++)
                {
                    SpawnPartInternal(blueprint.parts[i]);
                }
            }

            if (blueprint.connections != null)
            {
                for (int i = 0; i < blueprint.connections.Count; i++)
                {
                    BlueprintConnectionData c = blueprint.connections[i];
                    if (c != null && spawnedParts.ContainsKey(c.partAId) && spawnedParts.ContainsKey(c.partBId))
                    {
                        connections.Add(c.Clone());
                    }
                }
            }

            if (blueprint.wires != null)
            {
                for (int i = 0; i < blueprint.wires.Count; i++)
                {
                    if (blueprint.wires[i] != null)
                    {
                        wires.Add(blueprint.wires[i].Clone());
                    }
                }
            }

            SyncCountersFromLoadedData();

            if (publishLoadEvent)
            {
                EventBus.Publish(new BlueprintLoadedEvent(blueprint.name, spawnedParts.Count, connections.Count));
            }
        }

        private void ClearScenePartsOnly()
        {
            foreach (KeyValuePair<string, ContraptionPart> kvp in spawnedParts)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.ClearHostedJoints();
                    if (Application.isPlaying)
                    {
                        Destroy(kvp.Value.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(kvp.Value.gameObject);
                    }
                }
            }

            spawnedParts.Clear();
            connections.Clear();
            wires.Clear();
        }

        private void RebuildGhostObject()
        {
            DestroyGhost();
            if (physicsCarryBuildMode || selectedPart == null)
            {
                return;
            }

            if (selectedPart.Prefab != null)
            {
                ghostObject = Instantiate(selectedPart.Prefab);
            }
            else
            {
                ghostObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ghostObject.transform.localScale = selectedPart.DefaultSize;
            }

            ghostObject.name = $"GhostPreview_{selectedPart.PartId}";

            ContraptionPart cp = ghostObject.GetComponent<ContraptionPart>();
            if (cp != null) DestroySafe(cp);

            Rigidbody[] rbs = ghostObject.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++) DestroySafe(rbs[i]);

            Collider[] cols = ghostObject.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) DestroySafe(cols[i]);

            GameLayers.SetLayerRecursively(ghostObject, GameLayers.GhostPreview);
            ghostRenderers = ghostObject.GetComponentsInChildren<Renderer>(true);
            ApplyGhostMaterial(ghostValidMaterial);
            ghostObject.SetActive(false);
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private void DestroyGhost()
        {
            if (ghostObject != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(ghostObject);
                }
                else
                {
                    DestroyImmediate(ghostObject);
                }
                ghostObject = null;
                ghostRenderers = null;
            }
        }

        private void SetGhostVisible(bool visible)
        {
            if (ghostObject != null && ghostObject.activeSelf != visible)
            {
                ghostObject.SetActive(visible);
            }
        }

        private void ApplyGhostMaterial(Material mat)
        {
            if (mat == null || ghostRenderers == null)
            {
                return;
            }

            for (int i = 0; i < ghostRenderers.Length; i++)
            {
                Renderer r = ghostRenderers[i];
                if (r != null)
                {
                    r.sharedMaterial = mat;
                }
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private string GeneratePartInstanceId()
        {
            string id;
            do
            {
                id = $"p_{nextPartCounter++:000}";
            }
            while (spawnedParts.ContainsKey(id));
            return id;
        }

        private string GenerateConnectionId()
        {
            return $"c_{nextConnectionCounter++:000}";
        }

        private void SyncCountersFromLoadedData()
        {
            nextPartCounter = Mathf.Max(nextPartCounter, spawnedParts.Count + 1);
            nextConnectionCounter = Mathf.Max(nextConnectionCounter, connections.Count + 1);
        }

        private sealed class PlacePartCommand : IBuildCommand
        {
            private readonly BuildManager manager;
            private readonly BlueprintPartData partData;
            private readonly List<BlueprintConnectionData> weldConnections;

            public string Description => $"Place {partData.partDataId}";

            public PlacePartCommand(
                BuildManager owner,
                BlueprintPartData part,
                List<BlueprintConnectionData> connectionsToAdd)
            {
                manager = owner;
                partData = part.Clone();
                weldConnections = new List<BlueprintConnectionData>();
                if (connectionsToAdd != null)
                {
                    for (int i = 0; i < connectionsToAdd.Count; i++)
                    {
                        weldConnections.Add(connectionsToAdd[i].Clone());
                    }
                }
            }

            public void Execute()
            {
                manager.inventoryProvider?.MarkInstancePlaced(partData.instanceId, partData.partDataId, partData.hiddenTraitId);
                manager.SpawnPartInternal(partData);
                for (int i = 0; i < weldConnections.Count; i++)
                {
                    manager.AddConnectionInternal(weldConnections[i]);
                }
            }

            public void Undo()
            {
                for (int i = 0; i < weldConnections.Count; i++)
                {
                    manager.RemoveConnectionInternal(weldConnections[i].connectionId);
                }
                manager.DespawnPartInternal(partData.instanceId);
                manager.inventoryProvider?.ReturnToInventory(partData.instanceId, partData.partDataId, partData.hiddenTraitId);
            }
        }

        private sealed class RemovePartCommand : IBuildCommand
        {
            private readonly BuildManager manager;
            private readonly BlueprintPartData partData;
            private readonly List<BlueprintConnectionData> removedConnections;
            private readonly List<BlueprintWireData> removedWires;

            public string Description => $"Remove {partData.partDataId}";

            public RemovePartCommand(
                BuildManager owner,
                BlueprintPartData part,
                List<BlueprintConnectionData> attachedConnections,
                List<BlueprintWireData> attachedWires)
            {
                manager = owner;
                partData = part.Clone();
                removedConnections = new List<BlueprintConnectionData>();
                if (attachedConnections != null)
                {
                    for (int i = 0; i < attachedConnections.Count; i++)
                    {
                        removedConnections.Add(attachedConnections[i].Clone());
                    }
                }

                removedWires = new List<BlueprintWireData>();
                if (attachedWires != null)
                {
                    for (int i = 0; i < attachedWires.Count; i++)
                    {
                        removedWires.Add(attachedWires[i].Clone());
                    }
                }
            }

            public void Execute()
            {
                for (int i = 0; i < removedWires.Count; i++)
                {
                    BlueprintWireData w = removedWires[i];
                    manager.RemoveWireInternal(w.sourcePartId, w.targetPartId, w.bindingName);
                }

                for (int i = 0; i < removedConnections.Count; i++)
                {
                    manager.RemoveConnectionInternal(removedConnections[i].connectionId);
                }
                manager.DespawnPartInternal(partData.instanceId);
                manager.inventoryProvider?.ReturnToInventory(partData.instanceId, partData.partDataId, partData.hiddenTraitId);
            }

            public void Undo()
            {
                manager.inventoryProvider?.MarkInstancePlaced(partData.instanceId, partData.partDataId, partData.hiddenTraitId);
                manager.SpawnPartInternal(partData);
                for (int i = 0; i < removedConnections.Count; i++)
                {
                    manager.AddConnectionInternal(removedConnections[i]);
                }

                for (int i = 0; i < removedWires.Count; i++)
                {
                    manager.AddWireInternal(removedWires[i]);
                }
            }
        }

        private sealed class WeldConnectionCommand : IBuildCommand
        {
            private readonly BuildManager manager;
            private readonly BlueprintConnectionData connection;

            public string Description => $"Weld {connection.partAId} <-> {connection.partBId}";

            public WeldConnectionCommand(BuildManager owner, BlueprintConnectionData conn)
            {
                manager = owner;
                connection = conn.Clone();
            }

            public void Execute()
            {
                manager.AddConnectionInternal(connection);
            }

            public void Undo()
            {
                manager.RemoveConnectionInternal(connection.connectionId);
            }
        }
    }
}
