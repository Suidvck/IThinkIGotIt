using System;
using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using ITGI.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITGI.BuildSystem
{
    /// <summary>
    /// Click-to-connect wiring tool for Build Mode (Driver Seat / Control Switch -> Actuators).
    /// Synchronizes BlueprintWireData with BuildManager, supports Undo/Redo, and renders live wire visuals.
    /// </summary>
    public class WiringManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BuildManager buildManager;
        [SerializeField] private Camera buildCamera;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip wireConnectSfx;
        [SerializeField] private AudioClip wireRemoveSfx;

        [Header("Visuals")]
        [SerializeField] private Material wireLineMaterial;
        [SerializeField] private float wireWidth = 0.035f;
        [SerializeField] private float maxAimDistance = 14f;

        private static readonly Color WireActiveColor = new Color(1.000f, 0.831f, 0.231f, 1f);
        private static readonly Color WirePreviewColor = new Color(1.000f, 0.549f, 0.196f, 0.9f);

        private readonly List<LineRenderer> wireVisualPool = new List<LineRenderer>();
        private LineRenderer previewLine;
        private Transform wireVisualsRoot;

        private bool isWiringMode;
        private int activeBindingIndex;
        private ContraptionPart selectedSourcePart;

        public bool IsWiringMode => isWiringMode;
        public string ActiveBindingName => InputBindings.All[Mathf.Clamp(activeBindingIndex, 0, InputBindings.All.Length - 1)];
        public ContraptionPart SelectedSourcePart => selectedSourcePart;

        private void Awake()
        {
            if (buildManager == null)
            {
                buildManager = GetComponent<BuildManager>();
            }

            if (buildCamera == null)
            {
                buildCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Subscribe<WireAddedEvent>(OnWireListChanged);
            EventBus.Subscribe<WireRemovedEvent>(OnWireListChanged);
            EventBus.Subscribe<BlueprintLoadedEvent>(OnBlueprintLoaded);
            EventBus.Subscribe<PartRemovedEvent>(OnPartRemoved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ModeChangedEvent>(OnModeChanged);
            EventBus.Unsubscribe<WireAddedEvent>(OnWireListChanged);
            EventBus.Unsubscribe<WireRemovedEvent>(OnWireListChanged);
            EventBus.Unsubscribe<BlueprintLoadedEvent>(OnBlueprintLoaded);
            EventBus.Unsubscribe<PartRemovedEvent>(OnPartRemoved);
        }

        private void Update()
        {
            if (buildManager == null || !buildManager.InputEnabled)
            {
                SetAllWireVisualsVisible(false);
                return;
            }

            if (buildManager.CurrentMode != WorkshopMode.Build)
            {
                if (isWiringMode)
                {
                    SetWiringMode(false);
                }
                SetAllWireVisualsVisible(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                bool ctrlHeld = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                bool toggleWiring = buildManager.IsPhysicsCarryBuildMode
                    ? (!ctrlHeld && kb.cKey.wasPressedThisFrame)
                    : kb.tKey.wasPressedThisFrame;
                if (toggleWiring)
                {
                    ToggleWiringMode();
                }
            }

            if (!isWiringMode)
            {
                SetPreviewLineVisible(false);
                SetAllWireVisualsVisible(false);
                return;
            }

            HandleWiringInput();
            RefreshWireVisuals();
            UpdatePreviewLine();
        }

        public void ConfigureReferences(
            BuildManager manager,
            Camera cam,
            AudioSource audioSource,
            AudioClip connectClip,
            AudioClip removeClip,
            Material lineMat)
        {
            buildManager = manager;
            buildCamera = cam;
            sfxSource = audioSource;
            wireConnectSfx = connectClip;
            wireRemoveSfx = removeClip;
            wireLineMaterial = lineMat;
        }

        public void ToggleWiringMode()
        {
            SetWiringMode(!isWiringMode);
        }

        public void SetWiringMode(bool enabled)
        {
            if (buildManager != null && buildManager.CurrentMode != WorkshopMode.Build)
            {
                enabled = false;
            }

            if (isWiringMode == enabled)
            {
                return;
            }

            isWiringMode = enabled;
            if (!isWiringMode)
            {
                selectedSourcePart = null;
                SetPreviewLineVisible(false);
                SetAllWireVisualsVisible(false);
            }
            else
            {
                RefreshWireVisuals();
            }

            EventBus.Publish(new WiringModeChangedEvent(isWiringMode));
            PublishSelectionState();
            bool useThaiPhysicsPrompt = buildManager != null && buildManager.IsPhysicsCarryBuildMode;
            string modeMsg = useThaiPhysicsPrompt
                ? (isWiringMode ? "โหมดเดินสาย: คลิกเบาะคนขับ/สวิตช์ แล้วคลิกอุปกรณ์เป้าหมาย" : "กลับสู่โหมดประกอบรถ")
                : (isWiringMode ? "WIRING MODE: Click Driver Seat/Switch, then Actuator" : "BUILD MODE: Placement Active");
            EventBus.Publish(new WorkshopNotificationEvent(modeMsg));
        }

        public void SetActiveBinding(string bindingName)
        {
            for (int i = 0; i < InputBindings.All.Length; i++)
            {
                if (string.Equals(InputBindings.All[i], bindingName, StringComparison.OrdinalIgnoreCase))
                {
                    activeBindingIndex = i;
                    PublishSelectionState();
                    return;
                }
            }
        }

        public void CycleBinding(int step)
        {
            if (step == 0 || InputBindings.All.Length == 0)
            {
                return;
            }

            activeBindingIndex = (activeBindingIndex + step) % InputBindings.All.Length;
            if (activeBindingIndex < 0)
            {
                activeBindingIndex += InputBindings.All.Length;
            }

            PublishSelectionState();
        }

        public void ClearSelection()
        {
            selectedSourcePart = null;
            SetPreviewLineVisible(false);
            PublishSelectionState();
        }

        public static bool IsControlSource(ContraptionPart part)
        {
            if (part == null)
            {
                return false;
            }

            return part.GetComponent<IControlSource>() != null
                || (part.PartData != null && part.PartData.IsControlSource);
        }

        public static bool IsActuatorTarget(ContraptionPart part)
        {
            if (part == null)
            {
                return false;
            }

            return part.GetComponent<IActuator>() != null
                || (part.PartData != null && part.PartData.IsActuator);
        }

        public bool HandleClickOnPart(ContraptionPart aimedPart)
        {
            if (aimedPart == null)
            {
                ClearSelection();
                return false;
            }

            if (selectedSourcePart == null)
            {
                if (!IsControlSource(aimedPart))
                {
                    EventBus.Publish(new WorkshopNotificationEvent(
                        $"{aimedPart.PartData?.DisplayName ?? aimedPart.InstanceId} is not a Control Source (select Driver Seat or Switch first)",
                        isWarning: true));
                    return false;
                }

                selectedSourcePart = aimedPart;
                if (aimedPart.PartData != null && !string.IsNullOrWhiteSpace(aimedPart.PartData.DefaultBindingName))
                {
                    SetActiveBinding(aimedPart.PartData.DefaultBindingName);
                }
                else
                {
                    PublishSelectionState();
                }

                EventBus.Publish(new WorkshopNotificationEvent(
                    $"Wiring Source: {aimedPart.PartData?.DisplayName ?? aimedPart.InstanceId} (now click an Actuator)"));
                return true;
            }

            if (aimedPart == selectedSourcePart)
            {
                ClearSelection();
                EventBus.Publish(new WorkshopNotificationEvent("Wiring source deselected"));
                return true;
            }

            if (IsActuatorTarget(aimedPart))
            {
                return TryConnectWire(selectedSourcePart.InstanceId, aimedPart.InstanceId, ActiveBindingName);
            }

            if (IsControlSource(aimedPart))
            {
                selectedSourcePart = aimedPart;
                PublishSelectionState();
                EventBus.Publish(new WorkshopNotificationEvent(
                    $"Switched Wiring Source: {aimedPart.PartData?.DisplayName ?? aimedPart.InstanceId}"));
                return true;
            }

            EventBus.Publish(new WorkshopNotificationEvent(
                $"{aimedPart.PartData?.DisplayName ?? aimedPart.InstanceId} cannot receive wires",
                isWarning: true));
            return false;
        }

        public bool TryConnectWire(string sourcePartId, string targetPartId, string bindingName)
        {
            if (buildManager == null || buildManager.CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(sourcePartId) ||
                string.IsNullOrWhiteSpace(targetPartId) ||
                sourcePartId == targetPartId)
            {
                return false;
            }

            ContraptionPart sourcePart = buildManager.GetPartById(sourcePartId);
            ContraptionPart targetPart = buildManager.GetPartById(targetPartId);
            if (!IsControlSource(sourcePart) || !IsActuatorTarget(targetPart))
            {
                return false;
            }

            string normalizedBinding = string.IsNullOrWhiteSpace(bindingName)
                ? (targetPart.PartData != null ? targetPart.PartData.DefaultBindingName : InputBindings.Throttle)
                : bindingName;

            if (buildManager.HasWire(sourcePartId, targetPartId, normalizedBinding))
            {
                EventBus.Publish(new WorkshopNotificationEvent(
                    $"Already wired [{normalizedBinding}]",
                    isWarning: true));
                return false;
            }

            BlueprintWireData wire = new BlueprintWireData
            {
                sourcePartId = sourcePartId,
                targetPartId = targetPartId,
                bindingName = normalizedBinding
            };

            AddWireCommand cmd = new AddWireCommand(buildManager, wire);
            buildManager.UndoRedo.ExecuteCommand(cmd);
            PlaySfx(wireConnectSfx);

            string srcName = sourcePart.PartData != null ? sourcePart.PartData.DisplayName : sourcePartId;
            string dstName = targetPart.PartData != null ? targetPart.PartData.DisplayName : targetPartId;
            EventBus.Publish(new WorkshopNotificationEvent($"Wired: {srcName} [{normalizedBinding}] -> {dstName}"));
            return true;
        }

        public bool TryRemoveWire(string sourcePartId, string targetPartId, string bindingName)
        {
            if (buildManager == null || buildManager.CurrentMode != WorkshopMode.Build)
            {
                return false;
            }

            if (!buildManager.HasWire(sourcePartId, targetPartId, bindingName))
            {
                return false;
            }

            BlueprintWireData wire = new BlueprintWireData
            {
                sourcePartId = sourcePartId,
                targetPartId = targetPartId,
                bindingName = bindingName
            };

            RemoveWiresCommand cmd = new RemoveWiresCommand(buildManager, new List<BlueprintWireData> { wire });
            buildManager.UndoRedo.ExecuteCommand(cmd);
            PlaySfx(wireRemoveSfx);
            EventBus.Publish(new WorkshopNotificationEvent($"Removed wire [{bindingName}]"));
            return true;
        }

        public bool TryRemoveAllWiresOnPart(string partInstanceId)
        {
            if (buildManager == null || buildManager.CurrentMode != WorkshopMode.Build || string.IsNullOrWhiteSpace(partInstanceId))
            {
                return false;
            }

            List<BlueprintWireData> attached = buildManager.CollectWiresForPart(partInstanceId);
            if (attached.Count == 0)
            {
                return false;
            }

            RemoveWiresCommand cmd = new RemoveWiresCommand(buildManager, attached);
            buildManager.UndoRedo.ExecuteCommand(cmd);
            PlaySfx(wireRemoveSfx);
            EventBus.Publish(new WorkshopNotificationEvent($"Removed {attached.Count} wire(s)"));
            return true;
        }

        public bool HandleSecondaryActionOnPart(ContraptionPart aimedPart)
        {
            if (selectedSourcePart != null)
            {
                ClearSelection();
                EventBus.Publish(new WorkshopNotificationEvent("ยกเลิกการเลือกต้นทางสายไฟแล้ว"));
                return true;
            }

            if (aimedPart != null)
            {
                return TryRemoveAllWiresOnPart(aimedPart.InstanceId);
            }

            return false;
        }

        private void HandleWiringInput()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) CycleBinding(-1);
                if (kb.eKey.wasPressedThisFrame) CycleBinding(1);

                bool ctrlHeld = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                bool shiftHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                if (ctrlHeld && kb.zKey.wasPressedThisFrame)
                {
                    if (shiftHeld) buildManager.Redo();
                    else buildManager.Undo();
                }
                else if (ctrlHeld && kb.yKey.wasPressedThisFrame)
                {
                    buildManager.Redo();
                }
            }

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    CycleBinding(scrollY > 0f ? 1 : -1);
                }

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    ContraptionPart aimed = buildManager.RaycastBuildPart();
                    HandleClickOnPart(aimed);
                }
                else if (mouse.rightButton.wasPressedThisFrame)
                {
                    if (selectedSourcePart != null)
                    {
                        ClearSelection();
                        EventBus.Publish(new WorkshopNotificationEvent("Wiring selection cancelled"));
                    }
                    else
                    {
                        ContraptionPart aimed = buildManager.RaycastBuildPart();
                        if (aimed != null)
                        {
                            TryRemoveAllWiresOnPart(aimed.InstanceId);
                        }
                    }
                }
            }
        }

        private void RefreshWireVisuals()
        {
            if (buildManager == null)
            {
                return;
            }

            IReadOnlyList<BlueprintWireData> wires = buildManager.Wires;
            EnsureVisualRoot();

            while (wireVisualPool.Count < wires.Count)
            {
                wireVisualPool.Add(CreateLineRenderer($"WireLine_{wireVisualPool.Count}", WireActiveColor));
            }

            for (int i = 0; i < wireVisualPool.Count; i++)
            {
                LineRenderer lr = wireVisualPool[i];
                if (i >= wires.Count)
                {
                    lr.enabled = false;
                    continue;
                }

                BlueprintWireData w = wires[i];
                ContraptionPart src = buildManager.GetPartById(w.sourcePartId);
                ContraptionPart dst = buildManager.GetPartById(w.targetPartId);
                if (src == null || dst == null)
                {
                    lr.enabled = false;
                    continue;
                }

                lr.enabled = true;
                SetCurvedWirePositions(lr, src.transform.position, dst.transform.position);
            }
        }

        private void UpdatePreviewLine()
        {
            if (selectedSourcePart == null || buildCamera == null)
            {
                SetPreviewLineVisible(false);
                return;
            }

            EnsureVisualRoot();
            if (previewLine == null)
            {
                previewLine = CreateLineRenderer("WirePreviewLine", WirePreviewColor);
            }

            ContraptionPart aimed = buildManager.RaycastBuildPart();
            Vector3 endPoint = aimed != null
                ? aimed.transform.position
                : buildCamera.transform.position + buildCamera.transform.forward * Mathf.Min(5f, maxAimDistance);

            previewLine.enabled = true;
            SetCurvedWirePositions(previewLine, selectedSourcePart.transform.position, endPoint);
        }

        private void SetCurvedWirePositions(LineRenderer lr, Vector3 start, Vector3 end)
        {
            const int segments = 12;
            lr.positionCount = segments;
            Vector3 mid = (start + end) * 0.5f + Vector3.up * Mathf.Clamp(Vector3.Distance(start, end) * 0.15f, 0.15f, 0.75f);

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                float u = 1f - t;
                Vector3 pt = (u * u * start) + (2f * u * t * mid) + (t * t * end);
                lr.SetPosition(i, pt);
            }
        }

        private void EnsureVisualRoot()
        {
            if (wireVisualsRoot == null)
            {
                GameObject root = new GameObject("WireVisuals");
                root.transform.SetParent(transform, false);
                wireVisualsRoot = root.transform;
            }
        }

        private LineRenderer CreateLineRenderer(string lineName, Color color)
        {
            GameObject go = new GameObject(lineName);
            go.transform.SetParent(wireVisualsRoot, false);
            go.layer = GameLayers.GhostPreview;

            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = wireWidth;
            lr.endWidth = wireWidth;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            if (wireLineMaterial != null)
            {
                lr.sharedMaterial = wireLineMaterial;
            }
            else
            {
                Shader fallback = Shader.Find("Sprites/Default");
                if (fallback != null)
                {
                    lr.sharedMaterial = new Material(fallback);
                }
            }

            return lr;
        }

        private void SetAllWireVisualsVisible(bool visible)
        {
            for (int i = 0; i < wireVisualPool.Count; i++)
            {
                if (wireVisualPool[i] != null)
                {
                    wireVisualPool[i].enabled = visible;
                }
            }
        }

        private void SetPreviewLineVisible(bool visible)
        {
            if (previewLine != null)
            {
                previewLine.enabled = visible;
            }
        }

        private void PublishSelectionState()
        {
            string sourceId = selectedSourcePart != null ? selectedSourcePart.InstanceId : string.Empty;
            string sourceName = selectedSourcePart != null
                ? (selectedSourcePart.PartData != null ? selectedSourcePart.PartData.DisplayName : selectedSourcePart.InstanceId)
                : string.Empty;
            EventBus.Publish(new WireSelectionChangedEvent(sourceId, sourceName, ActiveBindingName));
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, 0.75f);
            }
        }

        private void OnModeChanged(ModeChangedEvent evt)
        {
            if (evt.CurrentMode != WorkshopMode.Build && isWiringMode)
            {
                SetWiringMode(false);
            }
        }

        private void OnWireListChanged(WireAddedEvent evt)
        {
            if (isWiringMode) RefreshWireVisuals();
        }

        private void OnWireListChanged(WireRemovedEvent evt)
        {
            if (isWiringMode) RefreshWireVisuals();
        }

        private void OnBlueprintLoaded(BlueprintLoadedEvent evt)
        {
            ClearSelection();
            if (isWiringMode) RefreshWireVisuals();
        }

        private void OnPartRemoved(PartRemovedEvent evt)
        {
            if (selectedSourcePart != null && selectedSourcePart.InstanceId == evt.InstanceId)
            {
                ClearSelection();
            }
            if (isWiringMode) RefreshWireVisuals();
        }

        private sealed class AddWireCommand : IBuildCommand
        {
            private readonly BuildManager manager;
            private readonly BlueprintWireData wire;
            public string Description => $"Wire {wire.sourcePartId} -> {wire.targetPartId} ({wire.bindingName})";

            public AddWireCommand(BuildManager buildManager, BlueprintWireData wireData)
            {
                manager = buildManager;
                wire = wireData.Clone();
            }

            public void Execute() => manager.AddWireInternal(wire);
            public void Undo() => manager.RemoveWireInternal(wire.sourcePartId, wire.targetPartId, wire.bindingName);
        }

        private sealed class RemoveWiresCommand : IBuildCommand
        {
            private readonly BuildManager manager;
            private readonly List<BlueprintWireData> wires;
            public string Description => $"Remove {wires.Count} wire(s)";

            public RemoveWiresCommand(BuildManager buildManager, List<BlueprintWireData> toRemove)
            {
                manager = buildManager;
                wires = new List<BlueprintWireData>();
                for (int i = 0; i < toRemove.Count; i++)
                {
                    wires.Add(toRemove[i].Clone());
                }
            }

            public void Execute()
            {
                for (int i = 0; i < wires.Count; i++)
                {
                    manager.RemoveWireInternal(wires[i].sourcePartId, wires[i].targetPartId, wires[i].bindingName);
                }
            }

            public void Undo()
            {
                for (int i = 0; i < wires.Count; i++)
                {
                    manager.AddWireInternal(wires[i]);
                }
            }
        }
    }
}
