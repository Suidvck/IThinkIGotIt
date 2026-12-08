using System.Collections.Generic;
using ITGI.Core;
using ITGI.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    public enum MobileControlContext
    {
        Hidden = 0,
        BuildEmpty = 1,
        BuildCarrying = 2,
        BuildWiring = 3,
        SimulateSeated = 4,
        SimulateOnFoot = 5
    }

    /// <summary>
    /// Context-sensitive Mobile Touch Controls HUD using CleanUITheme (Dark Frosted Glass + Warm Amber)
    /// and Prompt Thai font. Supports all 6 gameplay contexts, multi-touch via isolated pointerIds,
    /// automatic SafeArea fitting, and instant hide + input reset when any modal or Pause menu opens.
    /// </summary>
    public class MobileControlsUI : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private PauseMenuUI pauseMenu;
        [SerializeField] private WorkshopComputerTerminalUI computerTerminal;

        [Header("Root & Core Touch Surfaces")]
        [SerializeField] private GameObject controlsRoot;
        [SerializeField] private MobileSafeAreaFitter safeAreaFitter;
        [SerializeField] private MobileTouchLookPad touchLookPad;
        [SerializeField] private GameObject joystickRoot;
        [SerializeField] private MobileVirtualJoystick virtualJoystick;

        [Header("Top-Right Utility Bar")]
        [SerializeField] private GameObject topUtilityBar;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button modeToggleButton;
        [SerializeField] private CleanRoundedSurface modeToggleSurface;
        [SerializeField] private Text modeToggleLabel;
        [SerializeField] private Button wiringToggleButton;
        [SerializeField] private CleanRoundedSurface wiringToggleSurface;
        [SerializeField] private Text wiringToggleLabel;
        [SerializeField] private Image wiringToggleIcon;
        [SerializeField] private Button undoButton;
        [SerializeField] private Button redoButton;

        [Header("Group 1: Build Empty")]
        [SerializeField] private GameObject buildEmptyGroup;
        [SerializeField] private Button buildJumpButton;
        [SerializeField] private Button buildPrimaryActionButton;
        [SerializeField] private Text buildPrimaryActionLabel;
        [SerializeField] private Image buildPrimaryActionIcon;
        [SerializeField] private Button buildSecondaryActionButton;
        [SerializeField] private Text buildSecondaryActionLabel;
        [SerializeField] private Button classicRotateButton;

        [Header("Group 2: Build Carrying")]
        [SerializeField] private GameObject buildCarryingGroup;
        [SerializeField] private Button weldButton;
        [SerializeField] private Text weldButtonLabel;
        [SerializeField] private CanvasGroup weldButtonCanvasGroup;
        [SerializeField] private Button dropButton;
        [SerializeField] private Button returnToStockButton;
        [SerializeField] private MobileHoldButton rotateYawHold;
        [SerializeField] private MobileHoldButton rotatePitchHold;
        [SerializeField] private MobileHoldButton freeRotateHold;
        [SerializeField] private Button distCloserButton;
        [SerializeField] private Button distFartherButton;

        [Header("Group 3: Build Wiring")]
        [SerializeField] private GameObject buildWiringGroup;
        [SerializeField] private Button wireConnectButton;
        [SerializeField] private Text wireConnectLabel;
        [SerializeField] private Button wireCancelButton;
        [SerializeField] private Text wireCancelLabel;
        [SerializeField] private Button wirePrevBindingButton;
        [SerializeField] private Button wireNextBindingButton;
        [SerializeField] private Text wireActiveBindingLabel;

        [Header("Group 4: Simulate Seated")]
        [SerializeField] private GameObject simulateSeatedGroup;
        [SerializeField] private MobileHoldButton steerLeftHold;
        [SerializeField] private MobileHoldButton steerRightHold;
        [SerializeField] private MobileHoldButton gasHold;
        [SerializeField] private MobileHoldButton reverseHold;
        [SerializeField] private MobileHoldButton brakeHold;
        [SerializeField] private Button cameraToggleButton;
        [SerializeField] private Button exitSeatButton;
        [SerializeField] private Button towSeatedButton;
        [SerializeField] private MobileHoldButton hornHold;
        [SerializeField] private MobileHoldButton lightsHold;
        [SerializeField] private MobileHoldButton action1Hold;
        [SerializeField] private MobileHoldButton action2Hold;
        [SerializeField] private MobileHoldButton winchInHold;
        [SerializeField] private MobileHoldButton winchOutHold;

        [Header("Group 5: Simulate On Foot")]
        [SerializeField] private GameObject simulateOnFootGroup;
        [SerializeField] private Button footJumpButton;
        [SerializeField] private Button footBoardOrSwitchButton;
        [SerializeField] private Button footTowButton;

        [Header("Tuning")]
        [SerializeField] private float distanceAdjustStep = 0.35f;

        private readonly List<MobileHoldButton> allHoldButtons = new List<MobileHoldButton>();
        private MobileControlContext currentContext = MobileControlContext.Hidden;
        private bool wasControlsVisible;
        private bool buttonsBound;

        // Cached UI state to avoid per-frame Canvas dirtying and GC allocations on mobile
        private int cachedTopBarIsBuild = -1;
        private int cachedTopBarWiringOn = -1;
        private int cachedTopBarHasPause = -1;
        private int cachedTopBarCanUndo = -1;
        private int cachedTopBarCanRedo = -1;
        private float cachedWeldAlpha = -1f;

        public MobileControlContext CurrentContext => currentContext;
        public bool IsControlsRootVisible => controlsRoot != null && controlsRoot.activeSelf;
        public GameObject ControlsRoot => controlsRoot;
        public MobileSafeAreaFitter SafeAreaFitter => safeAreaFitter;
        public MobileTouchLookPad TouchLookPad => touchLookPad;
        public MobileVirtualJoystick VirtualJoystick => virtualJoystick;
        public GameObject TopUtilityBar => topUtilityBar;
        public GameObject BuildEmptyGroup => buildEmptyGroup;
        public GameObject BuildCarryingGroup => buildCarryingGroup;
        public GameObject BuildWiringGroup => buildWiringGroup;
        public GameObject SimulateSeatedGroup => simulateSeatedGroup;
        public GameObject SimulateOnFootGroup => simulateOnFootGroup;

        public Button PauseButton => pauseButton;
        public Button ModeToggleButton => modeToggleButton;
        public Button WiringToggleButton => wiringToggleButton;
        public Button UndoButton => undoButton;
        public Button RedoButton => redoButton;
        public Button BuildJumpButton => buildJumpButton;
        public Button BuildPrimaryActionButton => buildPrimaryActionButton;
        public Text BuildPrimaryActionLabel => buildPrimaryActionLabel;
        public Button BuildSecondaryActionButton => buildSecondaryActionButton;
        public Text BuildSecondaryActionLabel => buildSecondaryActionLabel;
        public Button WeldButton => weldButton;
        public Text WeldButtonLabel => weldButtonLabel;
        public Button DropButton => dropButton;
        public Button ReturnToStockButton => returnToStockButton;
        public MobileHoldButton RotateYawHold => rotateYawHold;
        public MobileHoldButton RotatePitchHold => rotatePitchHold;
        public MobileHoldButton FreeRotateHold => freeRotateHold;
        public Button DistCloserButton => distCloserButton;
        public Button DistFartherButton => distFartherButton;
        public Button WireConnectButton => wireConnectButton;
        public Button WireCancelButton => wireCancelButton;
        public MobileHoldButton SteerLeftHold => steerLeftHold;
        public MobileHoldButton SteerRightHold => steerRightHold;
        public MobileHoldButton GasHold => gasHold;
        public MobileHoldButton ReverseHold => reverseHold;
        public MobileHoldButton BrakeHold => brakeHold;
        public Button CameraToggleButton => cameraToggleButton;
        public Button ExitSeatButton => exitSeatButton;
        public Button TowSeatedButton => towSeatedButton;
        public Button FootJumpButton => footJumpButton;
        public Button FootBoardOrSwitchButton => footBoardOrSwitchButton;
        public Button FootTowButton => footTowButton;

        public void ConfigureCoreReferences(
            WorkshopController controller,
            PauseMenuUI pause,
            WorkshopComputerTerminalUI terminal,
            GameObject root,
            MobileSafeAreaFitter safeArea,
            MobileTouchLookPad lookPad,
            GameObject joyRoot,
            MobileVirtualJoystick joy)
        {
            workshopController = controller;
            pauseMenu = pause;
            computerTerminal = terminal;
            controlsRoot = root;
            safeAreaFitter = safeArea;
            touchLookPad = lookPad;
            joystickRoot = joyRoot;
            virtualJoystick = joy;
        }

        public void ConfigureTopBar(
            GameObject barRoot,
            Button pauseBtn,
            Button modeBtn,
            CleanRoundedSurface modeSurface,
            Text modeLbl,
            Button wireBtn,
            CleanRoundedSurface wireSurface,
            Text wireLbl,
            Image wireIcon,
            Button undoBtn,
            Button redoBtn)
        {
            topUtilityBar = barRoot;
            pauseButton = pauseBtn;
            modeToggleButton = modeBtn;
            modeToggleSurface = modeSurface;
            modeToggleLabel = modeLbl;
            wiringToggleButton = wireBtn;
            wiringToggleSurface = wireSurface;
            wiringToggleLabel = wireLbl;
            wiringToggleIcon = wireIcon;
            undoButton = undoBtn;
            redoButton = redoBtn;
        }

        public void ConfigureBuildEmptyGroup(
            GameObject groupRoot,
            Button jumpBtn,
            Button primaryBtn,
            Text primaryLbl,
            Image primaryIcon,
            Button secondaryBtn,
            Text secondaryLbl,
            Button classicRotateBtn)
        {
            buildEmptyGroup = groupRoot;
            buildJumpButton = jumpBtn;
            buildPrimaryActionButton = primaryBtn;
            buildPrimaryActionLabel = primaryLbl;
            buildPrimaryActionIcon = primaryIcon;
            buildSecondaryActionButton = secondaryBtn;
            buildSecondaryActionLabel = secondaryLbl;
            classicRotateButton = classicRotateBtn;
        }

        public void ConfigureBuildCarryingGroup(
            GameObject groupRoot,
            Button weldBtn,
            Text weldLbl,
            CanvasGroup weldCg,
            Button dropBtn,
            Button returnBtn,
            MobileHoldButton yawHold,
            MobileHoldButton pitchHold,
            MobileHoldButton freeRotHold,
            Button closerBtn,
            Button fartherBtn)
        {
            buildCarryingGroup = groupRoot;
            weldButton = weldBtn;
            weldButtonLabel = weldLbl;
            weldButtonCanvasGroup = weldCg;
            dropButton = dropBtn;
            returnToStockButton = returnBtn;
            rotateYawHold = yawHold;
            rotatePitchHold = pitchHold;
            freeRotateHold = freeRotHold;
            distCloserButton = closerBtn;
            distFartherButton = fartherBtn;
        }

        public void ConfigureBuildWiringGroup(
            GameObject groupRoot,
            Button connectBtn,
            Text connectLbl,
            Button cancelBtn,
            Text cancelLbl,
            Button prevBtn,
            Button nextBtn,
            Text activeBindingLbl)
        {
            buildWiringGroup = groupRoot;
            wireConnectButton = connectBtn;
            wireConnectLabel = connectLbl;
            wireCancelButton = cancelBtn;
            wireCancelLabel = cancelLbl;
            wirePrevBindingButton = prevBtn;
            wireNextBindingButton = nextBtn;
            wireActiveBindingLabel = activeBindingLbl;
        }

        public void ConfigureSimulateSeatedGroup(
            GameObject groupRoot,
            MobileHoldButton leftHold,
            MobileHoldButton rightHold,
            MobileHoldButton gasBtn,
            MobileHoldButton revBtn,
            MobileHoldButton brakeBtn,
            Button camBtn,
            Button exitBtn,
            Button towBtn,
            MobileHoldButton hornBtn,
            MobileHoldButton lightsBtn,
            MobileHoldButton act1Btn,
            MobileHoldButton act2Btn,
            MobileHoldButton winchInBtn,
            MobileHoldButton winchOutBtn)
        {
            simulateSeatedGroup = groupRoot;
            steerLeftHold = leftHold;
            steerRightHold = rightHold;
            gasHold = gasBtn;
            reverseHold = revBtn;
            brakeHold = brakeBtn;
            cameraToggleButton = camBtn;
            exitSeatButton = exitBtn;
            towSeatedButton = towBtn;
            hornHold = hornBtn;
            lightsHold = lightsBtn;
            action1Hold = act1Btn;
            action2Hold = act2Btn;
            winchInHold = winchInBtn;
            winchOutHold = winchOutBtn;
        }

        public void ConfigureSimulateOnFootGroup(
            GameObject groupRoot,
            Button jumpBtn,
            Button boardBtn,
            Button towBtn)
        {
            simulateOnFootGroup = groupRoot;
            footJumpButton = jumpBtn;
            footBoardOrSwitchButton = boardBtn;
            footTowButton = towBtn;
        }

        private void Awake()
        {
            ResolveSceneReferences();
            CollectHoldButtons();
        }

        private void OnEnable()
        {
            cachedTopBarIsBuild = -1;
            cachedTopBarWiringOn = -1;
            cachedTopBarHasPause = -1;
            cachedTopBarCanUndo = -1;
            cachedTopBarCanRedo = -1;
            cachedWeldAlpha = -1f;

            ResolveSceneReferences();
            CollectHoldButtons();
            BindAllButtons();

            EventBus.Subscribe<MobileControlsModeChangedEvent>(OnMobileModeChanged);
            EventBus.Subscribe<ModeChangedEvent>(OnGameModeChanged);
            EventBus.Subscribe<WiringModeChangedEvent>(OnWiringModeChanged);
            EventBus.Subscribe<CarriedPartChangedEvent>(OnCarriedPartChanged);
            EventBus.Subscribe<SeatOccupancyChangedEvent>(OnSeatChanged);
            EventBus.Subscribe<WireSelectionChangedEvent>(OnWireSelectionChanged);
            EventBus.Subscribe<UndoRedoStateChangedEvent>(OnUndoRedoChanged);

            RefreshAllState();
        }

        private void Start()
        {
            RefreshAllState();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MobileControlsModeChangedEvent>(OnMobileModeChanged);
            EventBus.Unsubscribe<ModeChangedEvent>(OnGameModeChanged);
            EventBus.Unsubscribe<WiringModeChangedEvent>(OnWiringModeChanged);
            EventBus.Unsubscribe<CarriedPartChangedEvent>(OnCarriedPartChanged);
            EventBus.Unsubscribe<SeatOccupancyChangedEvent>(OnSeatChanged);
            EventBus.Unsubscribe<WireSelectionChangedEvent>(OnWireSelectionChanged);
            EventBus.Unsubscribe<UndoRedoStateChangedEvent>(OnUndoRedoChanged);

            ResetAllTouchControls();
        }

        private void Update()
        {
            RefreshAllState();

            if (!IsControlsRootVisible)
            {
                return;
            }

            PushContinuousInputsToBridge();
        }

        public void RefreshAllState()
        {
            ResolveSceneReferences();

            bool mobileEnabled = MobileInputBridge.IsMobileControlsActive;
            bool modalBlocking = IsAnyBlockingModalOpen();
            bool shouldShowRoot = mobileEnabled && !modalBlocking;

            if (controlsRoot != null && controlsRoot.activeSelf != shouldShowRoot)
            {
                controlsRoot.SetActive(shouldShowRoot);
            }

            if (!shouldShowRoot)
            {
                if (wasControlsVisible || currentContext != MobileControlContext.Hidden)
                {
                    ResetAllTouchControls();
                }

                wasControlsVisible = false;
                currentContext = MobileControlContext.Hidden;
                return;
            }

            if (!wasControlsVisible)
            {
                wasControlsVisible = true;
                safeAreaFitter?.ApplySafeArea(force: true);
            }

            MobileControlContext nextContext = ResolveContext();
            if (nextContext != currentContext)
            {
                ResetAllTouchControls();
                currentContext = nextContext;
                ApplyGroupVisibility(nextContext);
            }

            RefreshTopBarState();
            RefreshDynamicContextWidgets(nextContext);
        }

        public void ResetAllTouchControls()
        {
            virtualJoystick?.ResetJoystick();
            touchLookPad?.ResetLookPad();

            for (int i = 0; i < allHoldButtons.Count; i++)
            {
                if (allHoldButtons[i] != null)
                {
                    allHoldButtons[i].ForceRelease();
                }
            }

            MobileInputBridge.ResetAllInputs();
        }

        private void ResolveSceneReferences()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            if (pauseMenu == null) pauseMenu = FindFirstObjectByType<PauseMenuUI>();
            if (computerTerminal == null) computerTerminal = FindFirstObjectByType<WorkshopComputerTerminalUI>();
        }

        private void CollectHoldButtons()
        {
            allHoldButtons.Clear();
            AddHold(rotateYawHold);
            AddHold(rotatePitchHold);
            AddHold(freeRotateHold);
            AddHold(steerLeftHold);
            AddHold(steerRightHold);
            AddHold(gasHold);
            AddHold(reverseHold);
            AddHold(brakeHold);
            AddHold(hornHold);
            AddHold(lightsHold);
            AddHold(action1Hold);
            AddHold(action2Hold);
            AddHold(winchInHold);
            AddHold(winchOutHold);
        }

        private void AddHold(MobileHoldButton hold)
        {
            if (hold != null && !allHoldButtons.Contains(hold))
            {
                allHoldButtons.Add(hold);
            }
        }

        private bool IsAnyBlockingModalOpen()
        {
            if (workshopController != null && workshopController.IsAnyModalOpen)
            {
                return true;
            }

            if (pauseMenu != null && pauseMenu.IsOpen)
            {
                return true;
            }

            if (computerTerminal != null && computerTerminal.IsOpen)
            {
                return true;
            }

            return false;
        }

        private MobileControlContext ResolveContext()
        {
            if (workshopController == null)
            {
                return MobileControlContext.BuildEmpty;
            }

            if (workshopController.CurrentMode == WorkshopMode.Simulate)
            {
                return workshopController.IsSeated
                    ? MobileControlContext.SimulateSeated
                    : MobileControlContext.SimulateOnFoot;
            }

            if (workshopController.IsWiringMode)
            {
                return MobileControlContext.BuildWiring;
            }

            if (workshopController.IsCarryingPhysicsPart)
            {
                return MobileControlContext.BuildCarrying;
            }

            return MobileControlContext.BuildEmpty;
        }

        private void ApplyGroupVisibility(MobileControlContext context)
        {
            bool showJoystick = context != MobileControlContext.SimulateSeated && context != MobileControlContext.Hidden;
            SetActiveSafe(joystickRoot, showJoystick);
            SetActiveSafe(topUtilityBar, context != MobileControlContext.Hidden);

            SetActiveSafe(buildEmptyGroup, context == MobileControlContext.BuildEmpty);
            SetActiveSafe(buildCarryingGroup, context == MobileControlContext.BuildCarrying);
            SetActiveSafe(buildWiringGroup, context == MobileControlContext.BuildWiring);
            SetActiveSafe(simulateSeatedGroup, context == MobileControlContext.SimulateSeated);
            SetActiveSafe(simulateOnFootGroup, context == MobileControlContext.SimulateOnFoot);
        }

        private void RefreshTopBarState()
        {
            if (workshopController == null)
            {
                return;
            }

            bool isBuild = workshopController.CurrentMode == WorkshopMode.Build;
            int isBuildInt = isBuild ? 1 : 0;
            bool hasPause = pauseMenu != null;
            int hasPauseInt = hasPause ? 1 : 0;

            if (pauseButton != null && cachedTopBarHasPause != hasPauseInt)
            {
                cachedTopBarHasPause = hasPauseInt;
                SetActiveSafe(pauseButton.gameObject, hasPause);
            }

            if (cachedTopBarIsBuild != isBuildInt)
            {
                cachedTopBarIsBuild = isBuildInt;

                if (modeToggleSurface != null)
                {
                    modeToggleSurface.SetStyle(isBuild ? CleanSurfaceKind.ButtonPrimary : CleanSurfaceKind.ButtonSecondary);
                }

                if (modeToggleLabel != null)
                {
                    SetTextIfChanged(modeToggleLabel, isBuild ? "ขับทดสอบ" : "ประกอบรถ");
                    SetColorIfChanged(modeToggleLabel, isBuild ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary);
                }

                if (wiringToggleButton != null)
                {
                    SetActiveSafe(wiringToggleButton.gameObject, isBuild);
                }

                if (undoButton != null)
                {
                    SetActiveSafe(undoButton.gameObject, isBuild);
                }

                if (redoButton != null)
                {
                    SetActiveSafe(redoButton.gameObject, isBuild);
                }
            }

            if (wiringToggleButton != null && isBuild)
            {
                bool wiringOn = workshopController.IsWiringMode;
                int wiringOnInt = wiringOn ? 1 : 0;
                if (cachedTopBarWiringOn != wiringOnInt)
                {
                    cachedTopBarWiringOn = wiringOnInt;
                    if (wiringToggleSurface != null)
                    {
                        wiringToggleSurface.SetStyle(wiringOn ? CleanSurfaceKind.ButtonPrimary : CleanSurfaceKind.ButtonSecondary);
                    }

                    Color fg = wiringOn ? CleanUITheme.TextOnAmber : CleanUITheme.TextPrimary;
                    SetColorIfChanged(wiringToggleLabel, fg);
                    SetColorIfChanged(wiringToggleIcon, fg);
                }
            }

            if (undoButton != null && isBuild)
            {
                int canUndoInt = workshopController.CanUndo ? 1 : 0;
                if (cachedTopBarCanUndo != canUndoInt)
                {
                    cachedTopBarCanUndo = canUndoInt;
                    undoButton.interactable = canUndoInt == 1;
                }
            }

            if (redoButton != null && isBuild)
            {
                int canRedoInt = workshopController.CanRedo ? 1 : 0;
                if (cachedTopBarCanRedo != canRedoInt)
                {
                    cachedTopBarCanRedo = canRedoInt;
                    redoButton.interactable = canRedoInt == 1;
                }
            }
        }

        private void RefreshDynamicContextWidgets(MobileControlContext context)
        {
            if (workshopController == null)
            {
                return;
            }

            switch (context)
            {
                case MobileControlContext.BuildEmpty:
                    RefreshBuildEmptyButtons();
                    break;
                case MobileControlContext.BuildCarrying:
                    RefreshBuildCarryingButtons();
                    break;
                case MobileControlContext.BuildWiring:
                    RefreshBuildWiringButtons();
                    break;
                case MobileControlContext.SimulateSeated:
                    RefreshSimulateSeatedGadgets();
                    break;
            }
        }

        private void RefreshBuildEmptyButtons()
        {
            WorkshopInteractor interactor = workshopController.Interactor;
            string primaryText = string.Empty;
            bool hasInteractAction = interactor != null && interactor.TryGetMobilePrimaryAction(out primaryText, out _);
            bool hasClassicSelected = !workshopController.IsPhysicsCarryMode && workshopController.SelectedPart != null;

            if (buildPrimaryActionButton != null)
            {
                if (hasInteractAction)
                {
                    SetActiveSafe(buildPrimaryActionButton.gameObject, true);
                    if (!buildPrimaryActionButton.interactable) buildPrimaryActionButton.interactable = true;
                    SetTextIfChanged(buildPrimaryActionLabel, primaryText);
                }
                else if (hasClassicSelected)
                {
                    SetActiveSafe(buildPrimaryActionButton.gameObject, true);
                    if (!buildPrimaryActionButton.interactable) buildPrimaryActionButton.interactable = true;
                    SetTextIfChanged(buildPrimaryActionLabel, "วาง");
                }
                else
                {
                    SetActiveSafe(buildPrimaryActionButton.gameObject, false);
                }
            }

            string weldedLabel = string.Empty;
            bool hasWeldedAction = interactor != null && interactor.TryGetMobileWeldedPartAction(out weldedLabel, out _);
            if (buildSecondaryActionButton != null)
            {
                if (hasWeldedAction)
                {
                    SetActiveSafe(buildSecondaryActionButton.gameObject, true);
                    SetTextIfChanged(buildSecondaryActionLabel, weldedLabel);
                }
                else if (hasClassicSelected)
                {
                    SetActiveSafe(buildSecondaryActionButton.gameObject, true);
                    SetTextIfChanged(buildSecondaryActionLabel, "ลบ");
                }
                else
                {
                    SetActiveSafe(buildSecondaryActionButton.gameObject, false);
                }
            }

            if (classicRotateButton != null)
            {
                SetActiveSafe(classicRotateButton.gameObject, hasClassicSelected);
            }
        }

        private void RefreshBuildCarryingButtons()
        {
            PhysicsPartCarrier carrier = workshopController.PhysicsCarrier;
            if (carrier == null)
            {
                return;
            }

            bool isSticker = carrier.IsCarryingSticker;
            bool canWeld = carrier.CanWeldNow;

            SetTextIfChanged(weldButtonLabel, isSticker ? "แปะสติ๊กเกอร์" : "เชื่อมติด");

            if (weldButtonCanvasGroup != null)
            {
                float targetAlpha = canWeld ? 1f : 0.48f;
                if (Mathf.Abs(cachedWeldAlpha - targetAlpha) > 0.001f)
                {
                    cachedWeldAlpha = targetAlpha;
                    weldButtonCanvasGroup.alpha = targetAlpha;
                }
            }
        }

        private void RefreshBuildWiringButtons()
        {
            bool hasSource = !string.IsNullOrEmpty(workshopController.SelectedWireSourceId);
            SetTextIfChanged(wireConnectLabel, hasSource ? "ต่อสาย" : "เลือกต้นทาง");
            SetTextIfChanged(wireCancelLabel, hasSource ? "ยกเลิก" : "ถอดสาย");
            SetTextIfChanged(wireActiveBindingLabel, CleanUITheme.LocalizeBindingName(workshopController.ActiveWireBinding));
        }

        private void RefreshSimulateSeatedGadgets()
        {
            bool hasAction1 = workshopController.HasWireForBinding(InputBindings.Action1);
            bool hasAction2 = workshopController.HasWireForBinding(InputBindings.Action2);
            bool hasWinch = workshopController.HasWireForBinding(InputBindings.Winch);

            if (action1Hold != null) SetActiveSafe(action1Hold.gameObject, hasAction1);
            if (action2Hold != null) SetActiveSafe(action2Hold.gameObject, hasAction2);
            if (winchInHold != null) SetActiveSafe(winchInHold.gameObject, hasWinch);
            if (winchOutHold != null) SetActiveSafe(winchOutHold.gameObject, hasWinch);
        }

        private void PushContinuousInputsToBridge()
        {
            bool useJoystick = currentContext != MobileControlContext.SimulateSeated && joystickRoot != null && joystickRoot.activeSelf;
            MobileInputBridge.MoveAxis = useJoystick && virtualJoystick != null
                ? virtualJoystick.Value
                : Vector2.zero;

            if (currentContext == MobileControlContext.BuildCarrying)
            {
                MobileInputBridge.RotateYawHeld = rotateYawHold != null && rotateYawHold.IsHeld;
                MobileInputBridge.RotatePitchHeld = rotatePitchHold != null && rotatePitchHold.IsHeld;
                MobileInputBridge.FreeRotateHeld = freeRotateHold != null && freeRotateHold.IsHeld;
            }
            else
            {
                MobileInputBridge.RotateYawHeld = false;
                MobileInputBridge.RotatePitchHeld = false;
                MobileInputBridge.FreeRotateHeld = false;
            }

            if (currentContext == MobileControlContext.SimulateSeated)
            {
                float steerRight = steerRightHold != null && steerRightHold.IsHeld ? 1f : 0f;
                float steerLeft = steerLeftHold != null && steerLeftHold.IsHeld ? 1f : 0f;
                MobileInputBridge.SteerAxis = steerRight - steerLeft;

                float gas = gasHold != null && gasHold.IsHeld ? 1f : 0f;
                float rev = reverseHold != null && reverseHold.IsHeld ? 1f : 0f;
                MobileInputBridge.ThrottleAxis = gas - rev;

                MobileInputBridge.BrakePressed = brakeHold != null && brakeHold.IsHeld;
                MobileInputBridge.HornPressed = hornHold != null && hornHold.IsHeld;
                MobileInputBridge.LightsPressed = lightsHold != null && lightsHold.IsHeld;
                MobileInputBridge.Action1Axis = action1Hold != null && action1Hold.IsHeld ? 1f : 0f;
                MobileInputBridge.Action2Axis = action2Hold != null && action2Hold.IsHeld ? 1f : 0f;

                float wIn = winchInHold != null && winchInHold.IsHeld ? 1f : 0f;
                float wOut = winchOutHold != null && winchOutHold.IsHeld ? 1f : 0f;
                MobileInputBridge.WinchAxis = wIn - wOut;
            }
            else
            {
                MobileInputBridge.SteerAxis = 0f;
                MobileInputBridge.ThrottleAxis = 0f;
                MobileInputBridge.BrakePressed = false;
                MobileInputBridge.HornPressed = false;
                MobileInputBridge.LightsPressed = false;
                MobileInputBridge.Action1Axis = 0f;
                MobileInputBridge.Action2Axis = 0f;
                MobileInputBridge.WinchAxis = 0f;
            }
        }

        private void BindAllButtons()
        {
            if (buttonsBound)
            {
                return;
            }

            buttonsBound = true;

            BindClick(pauseButton, () =>
            {
                if (pauseMenu == null) return;
                if (pauseMenu.IsOpen) pauseMenu.ClosePause();
                else pauseMenu.OpenPause();
            });

            BindClick(modeToggleButton, () => workshopController?.ToggleBuildSimulate());
            BindClick(wiringToggleButton, () => workshopController?.ToggleWiringMode());
            BindClick(undoButton, () => workshopController?.Undo());
            BindClick(redoButton, () => workshopController?.Redo());

            BindClick(buildJumpButton, MobileInputBridge.TriggerJump);
            BindClick(buildPrimaryActionButton, OnBuildPrimaryActionClicked);
            BindClick(buildSecondaryActionButton, OnBuildSecondaryActionClicked);
            BindClick(classicRotateButton, () => workshopController?.RotateSelectedPartStep(1));

            BindClick(weldButton, () => workshopController?.PhysicsCarrier?.TryWeldCarriedPart());
            BindClick(dropButton, () => workshopController?.PhysicsCarrier?.DropCarriedPart(true));
            BindClick(returnToStockButton, () => workshopController?.PhysicsCarrier?.ReturnCarriedPartToStock());
            BindClick(distCloserButton, () => workshopController?.PhysicsCarrier?.AdjustHoldDistance(-distanceAdjustStep));
            BindClick(distFartherButton, () => workshopController?.PhysicsCarrier?.AdjustHoldDistance(distanceAdjustStep));

            BindClick(wireConnectButton, () => workshopController?.HandleWiringClickAtCrosshair());
            BindClick(wireCancelButton, () => workshopController?.HandleWiringCancelOrRemoveAtCrosshair());
            BindClick(wirePrevBindingButton, () => workshopController?.CycleWireBinding(-1));
            BindClick(wireNextBindingButton, () => workshopController?.CycleWireBinding(1));

            BindClick(cameraToggleButton, () => workshopController?.ToggleCameraMode());
            BindClick(exitSeatButton, () => workshopController?.TryInteractOrToggleSeat());
            BindClick(towSeatedButton, () => workshopController?.TowBackToWorkshop());

            BindClick(footJumpButton, MobileInputBridge.TriggerJump);
            BindClick(footBoardOrSwitchButton, () => workshopController?.TryInteractOrToggleSeat());
            BindClick(footTowButton, () => workshopController?.TowBackToWorkshop());
        }

        private void OnBuildPrimaryActionClicked()
        {
            if (workshopController == null)
            {
                return;
            }

            WorkshopInteractor interactor = workshopController.Interactor;
            if (interactor != null && interactor.TryTriggerMobilePrimaryAction())
            {
                RefreshAllState();
                return;
            }

            if (!workshopController.IsPhysicsCarryMode && workshopController.SelectedPart != null)
            {
                workshopController.TryPlaceSelectedPart();
            }
        }

        private void OnBuildSecondaryActionClicked()
        {
            if (workshopController == null)
            {
                return;
            }

            WorkshopInteractor interactor = workshopController.Interactor;
            if (interactor != null && interactor.TryTriggerMobileWeldedPartAction())
            {
                RefreshAllState();
                return;
            }

            if (!workshopController.IsPhysicsCarryMode)
            {
                workshopController.TryRemoveAimedPart();
            }
        }

        private static void BindClick(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }

        private static void SetTextIfChanged(Text label, string value)
        {
            if (label != null && !string.Equals(label.text, value, System.StringComparison.Ordinal))
            {
                label.text = value;
            }
        }

        private static void SetColorIfChanged(Graphic graphic, Color color)
        {
            if (graphic != null && graphic.color != color)
            {
                graphic.color = color;
            }
        }

        private void OnMobileModeChanged(MobileControlsModeChangedEvent evt) => RefreshAllState();
        private void OnGameModeChanged(ModeChangedEvent evt) => RefreshAllState();
        private void OnWiringModeChanged(WiringModeChangedEvent evt) => RefreshAllState();
        private void OnCarriedPartChanged(CarriedPartChangedEvent evt) => RefreshAllState();
        private void OnSeatChanged(SeatOccupancyChangedEvent evt) => RefreshAllState();
        private void OnWireSelectionChanged(WireSelectionChangedEvent evt) => RefreshAllState();
        private void OnUndoRedoChanged(UndoRedoStateChangedEvent evt) => RefreshTopBarState();
    }
}
