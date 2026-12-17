using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Body24
{
    public enum AppState { Calibration, Placement, TutorialOffer, Menu, Settings, Modes, PlankStart, Tutorial1, Tutorial2, Classic, Paused, Results, Practice }
    [DefaultExecutionOrder(50)]
    public class Body24App : MonoBehaviour
    {
        // The floor-frame origin is the playzone's base, below the calibrated player.
        public const float GameplayCardScale = .8f;
        public const float PlayzoneFloorLift = .03f;
        const float OperatorOutwardOffset = 0;
        public Body24Config config;
        public TrackedHands input;
        public HandContactController contact;
        public Transform frame;
        public PlayzoneView guides;
        public HoldTarget[] cards, operators, actions;
        public HoldTarget reset;
        public HoldTarget skip;
        public ScoreFeedback scoreFeedback;
        public PlayzoneHeightAdjuster heightAdjuster;
        public OperatorOffsetAdjuster operatorAdjuster;
        public Body24UILayout uiLayout;
        public Body24Audio audioFeedback;
        public TutorialButtonGuidance tutorialGuidance;
        public bool preserveAuthoredSessionLayout = true;
        public Vector3 authoredGameplayCentre;
        public AppState PresentationState => !Application.isPlaying && uiLayout && uiLayout.previewEnabled ? uiLayout.previewState : State;
        public bool ShowHandPlacements => PresentationState==AppState.PlankStart;
        public bool ClassicPause => PresentationState==AppState.Paused && (!Application.isPlaying || resumeState==AppState.Classic);
        public float PauseSecondsRemaining => Application.isPlaying ? Mathf.Max(0,pauseLeft) : 15;
        public float HeadSearchRadius => config.headRadius;
        public Vector3 HeadSearchGroundCenter => frame.TransformPoint(Application.isPlaying
            ? new Vector3(plankHead.x,0,plankHead.z)
            : new Vector3(0,0,StandingHeight-.55f));
        public float PlayzoneVerticalOffset { get; private set; }
        public TMP_Text title, instruction, timerLabel, scoreLabel, tapLabel, footer, countdown, resultsLabel, reward;
        public UnityEngine.UI.Image instructionBackground;
        public GameObject instructionPanel;
        public TMP_Text floatingInstruction;
        public TMP_Text floatingCalibrationProgress;
        public UnityEngine.UI.Image okProgress;
        public GameObject okPrompt;
        public AppState State { get; private set; }
        public PuzzleModel Puzzle { get; } = new PuzzleModel();
        public int MaximumNumber { get; private set; } = 10;
        public int TotalScore { get; private set; }
        public int SolvedCount { get; private set; }
        public float SessionSeconds { get; private set; }
        public float PuzzleSeconds { get; private set; }
        public float CalibrationConfidence { get; private set; }
        public float StandingHeight { get; private set; } = 1.7f;
        public float ForwardReach { get; private set; } = .55f;
        public float LaneHalfWidth { get; private set; } = .20f;
        public float OperatorReach { get; private set; } = .30f;
        public float OperatorHalfWidth => operators[0].surface.rect.width*GameplayCardScale*cards[0].transform.parent.lossyScale.x*.5f;
        [SerializeField] float numberGridHalfWidth=.154f;
        public float NumberGridHalfWidth=>numberGridHalfWidth;
        public float MinimumOperatorReach => numberGridHalfWidth+.08f+OperatorHalfWidth;
        public float MaximumOperatorReach => LaneHalfWidth+Mathf.Max(guides.LaneHalfThickness(0),guides.LaneHalfThickness(1))+.10f+OperatorHalfWidth;
        public float DefaultOperatorReach => LaneHalfWidth+Mathf.Max(guides.LaneHalfThickness(0),guides.LaneHalfThickness(1))+config.operatorLaneGap+OperatorHalfWidth;
        public const string OperatorAdjustmentPreference="BODY24.OperatorLaneAdjustment";
        public float PlayzoneHalfWidth => Mathf.Max(MaximumOperatorReach+OperatorHalfWidth+.08f,.57f);
        readonly System.Random random = new System.Random();
        readonly AlternatingTaps taps = new AlternatingTaps();
        readonly ContinuousHold okHold = new ContinuousHold();
        readonly HoldTimeRewards holdTimeRewards = new HoldTimeRewards();
        readonly Vector3[] cardLocations = new Vector3[4];
        readonly bool[] expectedIntermediate = new bool[4];
        readonly bool[] pausedCards = new bool[4];
        bool pausedReward;
        int displayedScore, pendingPoints;
        AppState resumeState, requestedPlay;
        bool busy, startAnnounced;
        float stateTime, stableSeconds, sampleHeight, sampleReach, sampleWidth, outsideSeconds, pauseLeft, solvedSeconds;
        Vector3 lastLeft, lastRight, plankHead;
        Vector3 gameplayCentre;
        int sampleCount, tutorialStep;
        readonly int[] tutorialActions = { 0, 4, 1, 2, 7, 3, 0, 6, 2 };
        public bool Playing => State == AppState.Classic || State == AppState.Tutorial1 || State == AppState.Tutorial2;
        bool Tutorial => State == AppState.Tutorial1 || State == AppState.Tutorial2;
        public HoldTarget TutorialTarget
        {
            get
            {
                if(State!=AppState.Tutorial1 || busy || tutorialStep>=tutorialActions.Length) return null;
                int code=tutorialActions[tutorialStep];return code<4 ? cards[code] : operators[code-4];
            }
        }
        void Start()
        {
            MaximumNumber = Mathf.Clamp(PlayerPrefs.GetInt("BODY24.Max", 10), 10, 13);
            LaneHalfWidth=Mathf.Clamp(.20f,config.minimumLaneHalfWidth,config.maximumLaneHalfWidth);
            float savedReach = DefaultOperatorReach+PlayerPrefs.GetFloat(OperatorAdjustmentPreference,0);
            OperatorReach = Mathf.Clamp(savedReach,MinimumOperatorReach,MaximumOperatorReach);
            LayoutGameplay();
            for (int i = 0; i < 4; i++) { int slot = i; cards[i].action = earned => Number(slot, earned); cards[i].gameplay = true; cardLocations[i] = cards[i].transform.localPosition; }
            for (int i = 0; i < 4; i++) { int op = i; operators[i].action = earned => Operator(op, earned); operators[i].gameplay = true; }
            reset.activateOnPress = true;
            reset.action = _ => ResetPuzzle();
            PreparePresentation();
            Enter(AppState.Calibration);
        }
        public void PreparePresentation()
        {
            InitializeButtonEffects();
            if(!scoreFeedback) scoreFeedback=gameObject.AddComponent<ScoreFeedback>();
            scoreFeedback.app=this;
            if(!heightAdjuster) heightAdjuster=gameObject.AddComponent<PlayzoneHeightAdjuster>();
            heightAdjuster.Initialize(this);
            if(!operatorAdjuster) operatorAdjuster=gameObject.AddComponent<OperatorOffsetAdjuster>();
            operatorAdjuster.Initialize(this);
            if(!uiLayout) uiLayout=gameObject.AddComponent<Body24UILayout>();
            uiLayout.Initialize(this);
        }
        void InitializeButtonEffects()
        {
            foreach(var target in contact.targets) if(target && (!uiLayout || (!uiLayout.IsSettingsTarget(target) && !uiLayout.IsMainMenuTarget(target) && !uiLayout.IsModeTarget(target) && target!=uiLayout.resultsMenuButton && (!uiLayout.progressTracker || !uiLayout.progressTracker.Owns(target))))) {target.highlightedFill=config.selectedFill;target.ApplyJellyStyle(config.ink,config.mint);}
            if(!skip)
            {
                skip=Instantiate(reset,reset.transform.parent); skip.name="SkipButton";
                var list=new System.Collections.Generic.List<HoldTarget>(contact.targets); list.Add(skip); contact.targets=list.ToArray();
            }
            skip.activateOnPress=true; skip.gameplay=false; skip.action=_=>SkipPuzzle();
            skip.SetLabel("SKIP  −50","−50 POINTS"); skip.SetSize(reset.surface.sizeDelta);
            skip.ApplyJellyStyle(new Color(.27f,.045f,.065f,.97f),new Color(1,.23f,.28f,1));
            LayoutSessionButtons();
        }
        void LayoutSessionButtons()
        {
            if(!skip) return;
            if(Application.isPlaying && preserveAuthoredSessionLayout) return;
            float spacing=reset.surface.rect.width*.5f+20;
            reset.transform.localPosition=gameplayCentre+new Vector3(-spacing,290,0);
            skip.transform.localPosition=gameplayCentre+new Vector3(spacing,290,0);
        }
        public void SetPlayzoneVerticalOffset(float offset)
        {
            float delta=offset-PlayzoneVerticalOffset; PlayzoneVerticalOffset=offset;
            frame.position+=Vector3.up*delta;
            // Moving the UI does not mean the player's real head has left the plank.
            if(Playing || State==AppState.Paused) plankHead.y-=delta/frame.lossyScale.y;
        }
        public void SetOperatorReach(float value,bool save=false)
        {
            OperatorReach=Mathf.Clamp(value,MinimumOperatorReach,MaximumOperatorReach);
            LayoutOperators();
            if(save) {PlayerPrefs.SetFloat(OperatorAdjustmentPreference,OperatorReach-DefaultOperatorReach);PlayerPrefs.Save();}
        }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; stateTime += dt;
            if (input.ExitPressed)
            {
                StopAllCoroutines(); busy = false;
                if (State == AppState.Classic || (State == AppState.Paused && resumeState == AppState.Classic)) Enter(AppState.Results);
                else Enter(AppState.Menu);
                return;
            }
            if (State == AppState.Calibration) Calibrate(dt);
            else if (State == AppState.Placement)
            {
                UpdatePlacement();
                TickOK(dt, ConfirmPlacement);
            }
            else if (State == AppState.PlankStart) StartPlank(dt);
            else if (Playing)
            {
                bool present = Presence(false);
                outsideSeconds = present ? 0 : outsideSeconds + dt;
                if (outsideSeconds >= config.presenceGrace) { resumeState = State; pauseLeft = Tutorial ? 3 : 15; Enter(AppState.Paused); return; }
                // Grace avoids transient tracking loss, but lost tracking never advances input or timers.
                contact.suspended = busy || !input.HeadValid;
                if (input.HeadValid) { if (!Puzzle.Solved) PuzzleSeconds += dt; if (State == AppState.Classic) SessionSeconds += dt; }
                int timeRewards=holdTimeRewards.Tick(State==AppState.Classic && present && input.HeadValid,dt);
                if(State==AppState.Classic && present && input.HeadValid)TrainingHistory.AddHold(dt);
                for(int i=0;i<timeRewards;i++) AwardHoldTimePoints();
                UpdateHUD();
                if (!busy && !Tutorial && Puzzle.Combinations == 0 && !contact.Holding) UpdateTaps();
            }
            else if (State == AppState.Paused)
            {
                if (Presence(true)) { Resume(); return; }
                pauseLeft -= dt; countdown.text = "";
                TickOK(dt, EndPaused);
                if (pauseLeft <= 0) EndPaused();
            }
        }
        bool HandInLane(int index)
        {
            var hand = input.Hands[index];
            float height = hand.palm.y - frame.position.y;
            return input.HeadValid && hand.valid && height >= -.06f && height < config.supportHeight &&
                guides.ContainsPalm(index, hand.palm, config.probeRadius);
        }
        void LateUpdate()
        {
            LayoutPresentation();
            // Indicators are placement guidance, not a request to keep hands still during play.
            guides.UpdateLaneHighlights(HandInLane(0), HandInLane(1), ShowHandPlacements);
        }
        void Enter(AppState state)
        {
            if(Application.isPlaying && (state==AppState.Menu || state==AppState.Results || state==AppState.Paused))TrainingHistory.Save();
            if(Application.isPlaying && state==AppState.Menu)TrainingHistory.MarkUsage();
            if (State == AppState.Practice && state != AppState.Practice)
                GetComponent<Practice24Mode>()?.End();
            if (state == AppState.Paused)
            { for (int i = 0; i < 4; i++) pausedCards[i] = cards[i].gameObject.activeSelf; pausedReward = reward.gameObject.activeSelf; }
            if(audioFeedback) audioFeedback.EndFill();
            State = state; stateTime = 0; okHold.Clear(); outsideSeconds = 0;
            contact.Cancel(); contact.suspended = true;
            foreach (var card in cards) card.gameObject.SetActive(false);
            foreach (var op in operators) op.gameObject.SetActive(false);
            foreach (var button in actions) { button.gameObject.SetActive(false); button.action = null; }
            reset.gameObject.SetActive(false); timerLabel.text = scoreLabel.text = tapLabel.text = countdown.text = "";
            if(skip) skip.gameObject.SetActive(false);
            reward.gameObject.SetActive(false);
            okPrompt.SetActive(state == AppState.Placement || (state == AppState.Paused && !ClassicPause));
            okProgress.fillAmount = 0;
            instructionPanel.SetActive(state == AppState.Paused && !ClassicPause);
            footer.text = ""; footer.gameObject.SetActive(false);
            guides.ShowLanes(ShowHandPlacements);
            title.text = "BODY <color=#64FFC0>24</color>";
            switch (state)
            {
                case AppState.Calibration:
                    input.placed = false;
                    CalibrationConfidence = 0;
                    sampleCount = 0; stableSeconds = sampleHeight = sampleReach = sampleWidth = 0;
                    guides.gameObject.SetActive(false);
                    instruction.text = "01  /  FIND YOUR REACH";
                    floatingInstruction.text = "Stand tall\nReach both arms forward\nKeep your hands near eye height";
                    floatingCalibrationProgress.text = "CALIBRATING 0%";
                    break;
                case AppState.Placement:
                    guides.gameObject.SetActive(true); guides.ShowLanes(false);
                    instruction.text = "02  /  MAKE ROOM";
                    floatingInstruction.text = "Look down for clear floor\nHold an OK sign for " + config.holdSeconds.ToString("0.#") + " seconds";
                    floatingCalibrationProgress.text = "CALIBRATING 100%";
                    break;
                case AppState.TutorialOffer:
                    instruction.text = "A little maths. A stronger core.\nTry a guided round first?";
                    Button(0, "START TUTORIAL", "Learn the rhythm", () => Begin(AppState.Tutorial1));
                    Button(1, "SKIP", "Straight to the menu", () => { SeenTutorial(); Enter(AppState.Menu); });
                    break;
                case AppState.Menu:
                    uiLayout.playButton.action=_=>Enter(AppState.Modes);
                    uiLayout.tutorialButton.action=_=>Begin(AppState.Tutorial1);
                    uiLayout.menuSettingsButton.action=_=>Enter(AppState.Settings);
                    break;
                case AppState.Modes:
                    uiLayout.classicButton.action=_=>Begin(AppState.Classic);
                    uiLayout.practiceButton.action=_=>StartPractice();
                    uiLayout.modeBackButton.action=_=>Enter(AppState.Menu);
                    break;
                case AppState.Practice:
                    contact.suspended = true;
                    guides.gameObject.SetActive(false);
                    break;
                case AppState.Settings:
                    instruction.text = "";
                    BindSettings();
                    break;
                case AppState.PlankStart:
                    stableSeconds = 0; startAnnounced = false;
                    instruction.text = "";
                    Button(7, "CANCEL", "", () => Enter(AppState.Menu));
                    break;
                case AppState.Tutorial1:
                    tutorialStep = 0; Load(new[] { 3, 5, 6, 2 }); break;
                case AppState.Tutorial2:
                    Load(new[] { 3, 5, 8, 4 }); break;
                case AppState.Classic:
                    displayedScore = TotalScore = SolvedCount = 0; solvedSeconds = SessionSeconds = 0;
                    holdTimeRewards.Reset(); if(scoreFeedback) scoreFeedback.ResetSession();
                    Load(Solver24.Generate(random, MaximumNumber)); break;
                case AppState.Paused:
                    instruction.text = resumeState == AppState.Classic ? "PAUSED\nReturn to resume · Hold OK to end" : "TUTORIAL PAUSED\nReturn to continue · Hold OK to exit";
                    break;
                case AppState.Results:
                    instruction.text = "SESSION COMPLETE";
                    if(Application.isPlaying)
                    {
                        var average=SolvedCount==0 ? "—" : (solvedSeconds/SolvedCount).ToString("0.0")+" s";
                        if(uiLayout.HasSeparateResultValues)
                            uiLayout.SetResultValues(Clock(SessionSeconds),TotalScore.ToString(),SolvedCount.ToString(),average);
                        else resultsLabel.text="Time: "+Clock(SessionSeconds)+"\n\nScore: "+TotalScore+"\n\nPuzzles: "+SolvedCount+"\n\nAverage solve: "+average;
                    }
                    if(uiLayout.resultsMenuButton)
                    {
                        uiLayout.resultsMenuButton.activateOnPress=true;
                        uiLayout.resultsMenuButton.Fill(0);
                        uiLayout.resultsMenuButton.action=_=>Enter(AppState.Menu);
                    }
                    break;
            }
            if(uiLayout) uiLayout.ApplyState(state);
            LayoutPresentation();
            contact.suspended = state == AppState.Calibration || state == AppState.Placement || state == AppState.Practice;
        }
        public void StartPractice()
        {
            var mode = GetComponent<Practice24Mode>();
            if(!mode || !mode.panel) {Debug.LogError("Assign the authored 24-only UI on Practice24Mode.");return;}
            Enter(AppState.Practice);
            mode.Begin(this);
        }
        public void ExitPractice() { Enter(AppState.Menu); guides.gameObject.SetActive(true); }
        void AnchorUnderHead()
        {
            Vector3 forward = Vector3.ProjectOnPlane(input.head.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.ProjectOnPlane(input.head.transform.up, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = frame.forward;
            frame.SetPositionAndRotation(new Vector3(input.head.transform.position.x, config.floorHeight + PlayzoneFloorLift + PlayzoneVerticalOffset, input.head.transform.position.z), Quaternion.LookRotation(forward));
        }
        void ConfirmPlacement()
        {
            AnchorUnderHead();
            input.LockPlayFrame();
            guides.ShowLanes(false);
            PlayerPrefs.Save();
            Enter(PlayerPrefs.GetInt("BODY24.TutorialSeen", 0) == 0 ? AppState.TutorialOffer : AppState.Menu);
        }
        void Button(int index, string text, string sub, Action action)
        {
            var button = actions[index]; button.gameObject.SetActive(true); button.SetLabel(text, text=="RECALIBRATE" ? sub : ""); button.action = _ => action();
            button.activateOnPress=text=="BACK" || text=="BACK TO MENU" || text=="MENU" || text=="CANCEL";
            button.Fill(0);
            button.SetFaceColor(config.ink); button.SetCombined(false); button.Highlight(false,config.mint);
            // Menus use the playzone centre, independently of the in-plank game position.
            Vector3 p;
            if (State == AppState.Menu) p = new Vector3(0, 120 - index * 155, 0);
            else if (State == AppState.TutorialOffer || State == AppState.Modes) p = new Vector3(0, 85 - index * 155, 0);
            else p = Vector3.zero;
            button.transform.localPosition = p;
            button.SetSize(new Vector2(570,120));
            if(text=="CANCEL")
            {
                button.SetSize(new Vector2(320,100));
                button.transform.position=frame.TransformPoint(new Vector3(0,.002f,StandingHeight-.18f));
                button.label.textWrappingMode=TextWrappingModes.NoWrap;button.label.enableAutoSizing=true;
                button.label.fontSizeMin=24;button.label.fontSizeMax=40;button.label.fontSize=40;
                button.SetFaceColor(new Color(.27f,.045f,.065f,.97f));if(button.jelly)button.jelly.Accent=new Color(1,.23f,.28f,1);
            }
            else if(text=="BACK" || text=="BACK TO MENU")
            {
                button.transform.localPosition=new Vector3(-450,330,0);button.SetSize(new Vector2(180,70));
                button.SetFaceColor(new Color(.27f,.045f,.065f,.97f)); if(button.jelly) button.jelly.Accent=new Color(1,.23f,.28f,1);
            }
        }
        void BindSettings()
        {
            for(int i=0;i<4;i++)
            {
                int n=i+10;var button=uiLayout.maximumNumberButtons[i];
                if(!button){Debug.LogError("Assign all four scene-owned maximum-number buttons.",this);return;}
                button.action=_=>{MaximumNumber=n;PlayerPrefs.SetInt("BODY24.Max",n);PlayerPrefs.Save();Enter(AppState.Settings);};
                button.Fill(0);button.Highlight(n==MaximumNumber,button.jelly ? button.jelly.Accent : config.mint);
            }
            uiLayout.recalibrateButton.action=_=>Enter(AppState.Calibration);
            uiLayout.settingsBackButton.action=_=>Enter(AppState.Menu);
        }
        void AdjustReach(float delta)
        {
            OperatorReach = Mathf.Clamp(OperatorReach + delta, MinimumOperatorReach, MaximumOperatorReach);
            PlayerPrefs.SetFloat(OperatorAdjustmentPreference,OperatorReach-DefaultOperatorReach); PlayerPrefs.Save(); LayoutOperators(); Enter(AppState.Settings);
        }
        void Calibrate(float dt)
        {
            // Setup is a live preview until the player confirms its pose with OK.
            if (!input.placed && input.HeadValid) AnchorUnderHead();
            var l = input.Hands[0]; var r = input.Hands[1];
            float eyeHeight = input.head.transform.position.y;
            bool stable = input.HeadValid && l.valid && r.valid &&
                AtCalibrationHeight(l.palm.y, eyeHeight) && AtCalibrationHeight(r.palm.y, eyeHeight) &&
                (sampleCount == 0 || (Vector3.Distance(l.palm, lastLeft) < config.maximumSampleMotion && Vector3.Distance(r.palm, lastRight) < config.maximumSampleMotion));
            lastLeft = l.palm; lastRight = r.palm;
            if (!stable)
            {
                stableSeconds = sampleHeight = sampleReach = sampleWidth = 0; sampleCount = 0;
                CalibrationConfidence = 0;
                floatingCalibrationProgress.text = "CALIBRATING 0%";
                return;
            }
            float h = input.head.transform.position.y - config.floorHeight;
            if (h < config.minimumHeight || h > config.maximumHeight) { floatingCalibrationProgress.text = "CALIBRATING 0%"; return; }
            stableSeconds += Mathf.Min(dt, .1f); sampleCount++;
            sampleHeight += h; sampleWidth += Vector3.Distance(l.palm, r.palm);
            var forward = Vector3.ProjectOnPlane(input.head.transform.forward, Vector3.up).normalized;
            sampleReach += Vector3.Dot((l.palm + r.palm) * .5f - input.head.transform.position, forward);
            CalibrationConfidence = Mathf.Clamp01(stableSeconds / config.sampleSeconds);
            floatingCalibrationProgress.text = "CALIBRATING " + Mathf.RoundToInt(CalibrationConfidence * 100) + "%";
            if (stableSeconds < config.sampleSeconds || sampleCount < config.minimumSampleCount) return;
            StandingHeight = sampleHeight / sampleCount; ForwardReach = Mathf.Clamp(sampleReach / sampleCount, .3f, .85f);
            LaneHalfWidth = Mathf.Clamp(sampleWidth / sampleCount * .5f, config.minimumLaneHalfWidth, config.maximumLaneHalfWidth);
            OperatorReach = Mathf.Clamp(DefaultOperatorReach+PlayerPrefs.GetFloat(OperatorAdjustmentPreference,0), MinimumOperatorReach, MaximumOperatorReach);
            input.laneWidth = LaneHalfWidth;
            input.playzoneDepth = StandingHeight;
            CentreMenuCanvas();
            if(audioFeedback) audioFeedback.Play(audioFeedback.calibrationFinished);
            LayoutOperators(); Enter(AppState.Placement);
        }
        static bool AtCalibrationHeight(float palmHeight, float eyeHeight)
        {
            return palmHeight >= eyeHeight - .2f && palmHeight <= eyeHeight + .05f;
        }
        void UpdatePlacement()
        {
            if (!input.placed && input.HeadValid) AnchorUnderHead();
            guides.transform.localPosition = Vector3.zero;
            guides.Layout(StandingHeight, PlayzoneHalfWidth, LaneHalfWidth);
        }
        public void LayoutGameplay()
        {
            LaneHalfWidth=Mathf.Clamp(LaneHalfWidth,config.minimumLaneHalfWidth,config.maximumLaneHalfWidth);
            var canvas = (RectTransform)cards[0].transform.parent;
            canvas.pivot = new Vector2(.5f, .5f);
            var framePosition = frame.position; framePosition.y = config.floorHeight + PlayzoneFloorLift + PlayzoneVerticalOffset; frame.position = framePosition;
            CentreMenuCanvas();
            gameplayCentre = authoredGameplayCentre;
            // Use a true central canvas origin; eliminate the old 650-pixel offset.
            for (int i = 0; i < canvas.childCount; i++)
                if (canvas.GetChild(i) is RectTransform rect)
                {
                    if(uiLayout && uiLayout.settingsHeadings && rect==uiLayout.settingsHeadings.transform)continue;
                    if(uiLayout && uiLayout.mainMenuUI && rect==uiLayout.mainMenuUI.transform)continue;
                    if(uiLayout && uiLayout.gameModeUI && rect==uiLayout.gameModeUI.transform)continue;
                    if(uiLayout && uiLayout.resultsUI && rect==uiLayout.resultsUI)continue;
                    if(uiLayout && uiLayout.progressTracker && rect==uiLayout.progressTracker.transform)continue;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                }
            guides.transform.localPosition = Vector3.zero;
            guides.Layout(StandingHeight, PlayzoneHalfWidth, LaneHalfWidth);
            for (int i = 0; i < cards.Length; i++)
            {
                cardLocations[i] = preserveAuthoredSessionLayout && uiLayout ? cards[i].transform.localPosition : gameplayCentre+new Vector3(i % 2 == 0 ? -82 : 82, i < 2 ? 85 : -85, 0);
                cards[i].transform.localPosition = cardLocations[i];
                cards[i].transform.localScale = Vector3.one * GameplayCardScale;
                cards[i].SetSize(cards[i].surface.sizeDelta);
            }
            numberGridHalfWidth=0;
            for(int i=0;i<cards.Length;i++)
                numberGridHalfWidth=Mathf.Max(numberGridHalfWidth,(Mathf.Abs(cardLocations[i].x-gameplayCentre.x)+cards[i].surface.rect.width*GameplayCardScale*.5f)*canvas.lossyScale.x);
            OperatorReach=Mathf.Clamp(OperatorReach,MinimumOperatorReach,MaximumOperatorReach);
            foreach (var op in operators) { op.transform.localScale = Vector3.one * GameplayCardScale; op.SetSize(op.surface.sizeDelta); }
            foreach (var probe in input.probeVisuals) if (probe) probe.localScale = Vector3.one * (config.probeRadius * 2);
            input.ConfigureProbeColliders();
            if(!preserveAuthoredSessionLayout) reset.transform.localPosition = new Vector3(0, 290, 0);
            okPrompt.transform.localPosition = Vector3.zero;
            if(!preserveAuthoredSessionLayout) countdown.rectTransform.localPosition = new Vector3(0, -StandingHeight * .5f * 1000, 0);
            LayoutOperators();
            if(!preserveAuthoredSessionLayout) StyleInstructions();
            LayoutPresentation();
        }
        void LayoutOperators()
        {
            for (int i = 0; i < operators.Length; i++) operators[i].transform.localPosition = gameplayCentre + new Vector3((i < 2 ? -1 : 1) * (OperatorReach + OperatorOutwardOffset) * 1000, i % 2 == 0 ? 85 : -85, 0);
        }
        void CentreMenuCanvas()
        {
            cards[0].transform.parent.localPosition = new Vector3(0, 0, PlayzoneView.LaneCenterDepth(StandingHeight));
        }
        void PlaceGameplayUnderHead()
        {
            // This pose comes only from the completed hands-on-lines countdown.
            // The initial standing calibration and OK sign do not position the game.
            var canvas = cards[0].transform.parent;
            var position = canvas.InverseTransformPoint(new Vector3(input.head.transform.position.x,
                frame.position.y, input.head.transform.position.z));
            var centre = new Vector3(position.x, position.y, 0);
            var delta = centre - gameplayCentre;
            gameplayCentre = centre;
            for (int i = 0; i < cards.Length; i++)
            {
                cardLocations[i] += delta;
                cards[i].transform.localPosition = cardLocations[i];
            }
            LayoutOperators();
            if(preserveAuthoredSessionLayout) {reset.transform.localPosition+=delta; if(skip) skip.transform.localPosition+=delta;}
            else reset.transform.localPosition = gameplayCentre + new Vector3(0, 290, 0);
            LayoutSessionButtons();
        }
        void StyleInstructions()
        {
            instruction.fontSize = 54;
            instruction.fontStyle = FontStyles.Bold;
            instruction.color = new Color(.88f, 1, .96f);
            instruction.rectTransform.sizeDelta = new Vector2(1050, 220);
            instruction.margin = new Vector4(16, 12, 16, 12);
            if (!instructionBackground)
            {
                var existing = instruction.transform.parent.Find("InstructionHighlight");
                if (existing) instructionBackground = existing.GetComponent<UnityEngine.UI.Image>();
                else
                {
                    var panel = new GameObject("InstructionHighlight", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    panel.transform.SetParent(instruction.transform.parent, false);
                    instructionBackground = panel.GetComponent<UnityEngine.UI.Image>();
                }
            }
            instructionBackground.raycastTarget = false;
            instructionBackground.color = new Color(.035f, .22f, .18f, .96f);
            var backgroundRect = instructionBackground.rectTransform;
            backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(.5f, .5f);
            backgroundRect.sizeDelta = new Vector2(1086, 248);
            instructionBackground.transform.SetSiblingIndex(instruction.transform.GetSiblingIndex());
            instruction.transform.SetSiblingIndex(instructionBackground.transform.GetSiblingIndex() + 1);
            // Pause and calibration children always retain their authored formatting.
            scoreLabel.rectTransform.sizeDelta = timerLabel.rectTransform.sizeDelta = new Vector2(500, 65);
        }
        void LayoutPresentation()
        {
            // Child RectTransforms are authored in the scene. Only move the group anchor.
            if(uiLayout) uiLayout.AnchorGroups();
            if(uiLayout && uiLayout.pauseZone) uiLayout.pauseZone.Refresh(this);
            if (instructionBackground)
            {
                instructionBackground.enabled = instruction.gameObject.activeInHierarchy && !string.IsNullOrEmpty(instruction.text);
            }
            if (State == AppState.PlankStart)
                countdown.rectTransform.position = new Vector3(input.head.transform.position.x, frame.position.y, input.head.transform.position.z);
        }
        void TickOK(float dt, Action action)
        {
            bool valid = input.HeadValid && ((input.Hands[0].valid && input.Hands[0].ok) || (input.Hands[1].valid && input.Hands[1].ok));
            bool done = okHold.Tick(valid, dt, config.holdSeconds); okProgress.fillAmount = okHold.Elapsed / config.holdSeconds;
            if(audioFeedback)
            {
                if(valid && !done && okHold.Elapsed>0) audioFeedback.BeginFill(this);
                else audioFeedback.EndFill(this);
            }
            if (done) action();
        }
        void Begin(AppState mode) { requestedPlay = mode; if (mode == AppState.Tutorial1) SeenTutorial(); Enter(AppState.PlankStart); }
        void StartPlank(float dt)
        {
            bool valid = input.HeadValid;
            for (int i = 0; i < 2; i++)
                valid &= HandInLane(i);
            if (!valid) { stableSeconds = 0; startAnnounced = false; countdown.text = ""; return; }
            if (stableSeconds == 0) plankHead = frame.InverseTransformPoint(input.head.transform.position);
            stableSeconds += dt;
            if (stableSeconds < 3)
            {
                string number=Mathf.CeilToInt(3-stableSeconds).ToString();
                if(countdown.text!=number && audioFeedback) audioFeedback.Play(audioFeedback.countdown);
                countdown.text=number;
            }
            else { countdown.text = "START"; startAnnounced = true; }
            if (startAnnounced && stableSeconds >= 4)
            {
                PlaceGameplayUnderHead();
                Enter(requestedPlay);
                plankHead = frame.InverseTransformPoint(input.head.transform.position);
            }
        }
        bool Presence(bool returning)
        {
            if (!input.HeadValid) return false;
            Vector3 p = frame.InverseTransformPoint(input.head.transform.position) - plankHead;
            float margin = returning ? -config.presenceHysteresis : 0;
            float radius=Mathf.Max(0,config.headRadius+margin);
            return p.y < config.headRiseLimit + margin && p.y > -config.headDropLimit - margin &&
                p.x*p.x+p.z*p.z < radius*radius;
        }
        void Resume()
        {
            // Restore presentation without re-entering the state, which would reset the puzzle.
            foreach (var button in actions) { button.gameObject.SetActive(false); button.action = null; }
            State = resumeState; countdown.text = ""; okPrompt.SetActive(false); okHold.Clear();
            outsideSeconds = 0; contact.Cancel();
            if (busy)
            {
                for (int i = 0; i < 4; i++) { cards[i].gameObject.SetActive(pausedCards[i]); operators[i].gameObject.SetActive(true); }
                reward.gameObject.SetActive(pausedReward); reset.gameObject.SetActive(true); if(skip) skip.gameObject.SetActive(false); contact.suspended = true; UpdateHints();
            }
            else ShowPuzzle();
            if(uiLayout)uiLayout.ApplyState(State);
        }
        void EndPaused() { StopAllCoroutines(); busy = false; Enter(resumeState == AppState.Classic ? AppState.Results : AppState.Menu); }
        void SeenTutorial() { PlayerPrefs.SetInt("BODY24.TutorialSeen", 1); PlayerPrefs.Save(); }
        void Load(int[] values) { Puzzle.Load(values); PuzzleSeconds = 0; tutorialStep = 0; taps.Reset(); busy = false; ShowPuzzle(); }
        void ShowPuzzle()
        {
            reset.gameObject.SetActive(true); reset.SetLabel("RESET", "Restore these four numbers");
            if(skip) skip.gameObject.SetActive(State==AppState.Classic);
            RefreshCards(); UpdateHints(); contact.suspended = busy;
        }
        void RefreshCards()
        {
            for (int i = 0; i < 4; i++)
            {
                cards[i].transform.localPosition = cardLocations[i]; cards[i].transform.localScale = Vector3.one * GameplayCardScale;
                cards[i].gameObject.SetActive(Puzzle.Cards[i].HasValue);
                if (!Puzzle.Cards[i].HasValue) continue;
                cards[i].SetLabel(Puzzle.Cards[i].Value.ToString(), Puzzle.Intermediate[i] ? "COMBINED" : "NUMBER");
                cards[i].SetFaceColor(Puzzle.Solved ? config.gold : Puzzle.Intermediate[i] ? config.combinedFill : config.ink);
                cards[i].SetCombined(Puzzle.Intermediate[i]);
                cards[i].label.color = Puzzle.Solved ? config.ink : Color.white;
                cards[i].Highlight(!Puzzle.Solved && Puzzle.First == i, Puzzle.Solved ? config.gold : config.mint);
                if(cards[i].jelly) cards[i].jelly.SetVictory(Puzzle.Solved);
                cards[i].Fill(0);
            }
            for (int i = 0; i < 4; i++) { operators[i].gameObject.SetActive(true); operators[i].Highlight(Puzzle.Operator == (Operation)i, config.mint); operators[i].Fill(0); }
        }
        bool Allowed(int code) => State != AppState.Tutorial1 || (tutorialStep < tutorialActions.Length && tutorialActions[tutorialStep] == code);
        void Number(int slot, bool earned)
        {
            if (!Playing || busy || !Allowed(slot)) return;
            string movingText = cards[slot].label.text;
            if (!Puzzle.SelectNumber(slot, out int destination)) { instruction.text = "Choose a different card · division by zero is unavailable"; return; }
            if (earned) {Puzzle.Bonuses++;if(scoreFeedback)scoreFeedback.ShowMultiplier(cards[slot],Math.Pow(1.2,Puzzle.Bonuses));}
            RecordSolve();
            if (State == AppState.Tutorial1) tutorialStep++;
            if (destination >= 0) StartCoroutine(Merge(slot, destination, movingText));
            else { RefreshCards(); UpdateHints(); }
        }
        void Operator(int index, bool earned)
        {
            if (!Playing || busy || !Allowed(index + 4)) return;
            if (!Puzzle.SelectOperator((Operation)index)) { instruction.text = "Choose a number first"; return; }
            if (earned) {Puzzle.Bonuses++;if(scoreFeedback)scoreFeedback.ShowMultiplier(operators[index],Math.Pow(1.2,Puzzle.Bonuses));}
            if (State == AppState.Tutorial1) tutorialStep++;
            RefreshCards(); UpdateHints();
        }
        IEnumerator Merge(int source, int destination, string text)
        {
            busy = true; contact.suspended = true; contact.Cancel();
            if(skip) skip.gameObject.SetActive(false);
            yield return AnimateMerge(source, destination, text);
            if (!Puzzle.Solved && Puzzle.TryGetFinalCombination(out int first, out Operation operation, out int second))
            {
                instruction.text = "FINAL PAIR  →  24";
                yield return ActiveWait(.35f);
                string finalText = cards[second].label.text;
                Puzzle.SelectNumber(first, out _);
                Puzzle.SelectOperator(operation);
                Puzzle.SelectNumber(second, out int finalDestination);
                if (State == AppState.Tutorial1) tutorialStep = tutorialActions.Length;
                RecordSolve();
                yield return AnimateMerge(second, finalDestination, finalText);
            }
            if (Puzzle.Solved) { yield return CompletePuzzle(); }
            busy = false;
            // Completion can enter the menu, which already configured its input.
            if (!Playing) yield break;
            if(skip) skip.gameObject.SetActive(State==AppState.Classic);
            contact.Cancel(); contact.suspended = false; UpdateHints();
        }
        void RecordSolve()
        {
            if (!Puzzle.Solved || State != AppState.Classic) return;
            pendingPoints = Solver24.Score(Puzzle.Bonuses, PuzzleSeconds);
            TotalScore += pendingPoints; SolvedCount++; solvedSeconds += PuzzleSeconds;
            if(Application.isPlaying)TrainingHistory.AddSolve(PuzzleSeconds);
        }
        void OnApplicationPause(bool paused){if(paused)TrainingHistory.Save();}
        void OnApplicationQuit(){TrainingHistory.Save();}
        IEnumerator AnimateMerge(int source, int destination, string text)
        {
            if(audioFeedback) audioFeedback.Play(audioFeedback.combine);
            cards[source].gameObject.SetActive(true); cards[source].SetLabel(text);
            Vector3 start = cardLocations[source], end = cardLocations[destination];
            float time = 0;
            while (time < config.mergeSeconds || State == AppState.Paused) { if (State == AppState.Paused) { yield return null; continue; } time += Time.unscaledDeltaTime; float t = Mathf.SmoothStep(0, 1, time / config.mergeSeconds); cards[source].transform.localPosition = Vector3.Lerp(start, end, t); cards[source].transform.localScale = Vector3.one * GameplayCardScale * Mathf.Lerp(1, .7f, t); yield return null; }
            RefreshCards();
            if(Puzzle.Solved && audioFeedback) audioFeedback.Play(audioFeedback.created24);
        }
        IEnumerator CompletePuzzle()
        {
            yield return ActiveWait(.5f);
            if (State == AppState.Tutorial1) { Enter(AppState.Tutorial2); yield break; }
            if (State == AppState.Tutorial2) { SeenTutorial(); Enter(AppState.Menu); yield break; }
            foreach (var card in cards) if (card.gameObject.activeSelf) scoreFeedback.Show(pendingPoints,card.transform.position);
            yield return ActiveWait(1.65f);
            Load(Solver24.Generate(random, MaximumNumber));
        }
        void SkipPuzzle()
        {
            if(State!=AppState.Classic || busy || Puzzle.Solved) return;
            Vector3 origin=skip.transform.position;
            TotalScore-=50; scoreFeedback.Show(-50,origin);
            var previous=Puzzle.Original;
            int[] next=Solver24.Generate(random,MaximumNumber);
            for(int attempt=0;attempt<16 && System.Linq.Enumerable.SequenceEqual(previous,next);attempt++) next=Solver24.Generate(random,MaximumNumber);
            if(System.Linq.Enumerable.SequenceEqual(previous,next))
                next=System.Linq.Enumerable.SequenceEqual(previous,new[]{1,3,3,3}) ? new[]{3,5,6,2} : new[]{1,3,3,3};
            Load(next); contact.Cancel();
        }
        void AwardHoldTimePoints()
        {
            TotalScore+=30;
            float cardsTop=float.NegativeInfinity;
            for(int i=0;i<cards.Length;i++) cardsTop=Mathf.Max(cardsTop,cardLocations[i].y+cards[i].surface.rect.height*GameplayCardScale*.5f);
            float resetBottom=reset.transform.localPosition.y-reset.surface.rect.height*.5f;
            Vector3 local=new Vector3(gameplayCentre.x,(cardsTop+resetBottom)*.5f,0);
            scoreFeedback.Show(30,cards[0].transform.parent.TransformPoint(local),"hold time points",2.5f);
        }
        IEnumerator ActiveWait(float duration) { float t = 0; while (t < duration || State == AppState.Paused) { if (State != AppState.Paused) t += Time.unscaledDeltaTime; yield return null; } }
        void ResetPuzzle()
        {
            if (!Playing || busy) return;
            Puzzle.Reset(); tutorialStep = 0; taps.Reset(); contact.Cancel(); RefreshCards(); UpdateHints();
        }
        void UpdateTaps()
        {
            for (int i = 0; i < 2; i++)
            {
                var h = input.Hands[i];
                if (taps.Tick(i, h.valid && input.HeadValid, Vector3.Distance(h.palm, input.head.transform.position) < config.shoulderDistance, Time.unscaledTime, config.shoulderCooldown))
                { StartCoroutine(Reroll()); break; }
            }
            tapLabel.text = "";
        }
        IEnumerator Reroll()
        {
            int slot, replacement;
            if (!Solver24.Reroll(Puzzle.Original, MaximumNumber, random, out slot, out replacement))
            { instruction.text = "No solvable replacement · RESET and try again"; Debug.LogWarning("BODY24: no valid reroll candidate."); taps.Reset(); yield break; }
            busy = true; contact.suspended = true; contact.Cancel();
            for (float t = 0; t < .22f; t += Time.unscaledDeltaTime) { if (State == AppState.Paused) { yield return null; continue; } cards[slot].label.alpha = 1 - t / .22f; yield return null; }
            Puzzle.Replace(slot, replacement); RefreshCards();
            for (float t = 0; t < .22f; t += Time.unscaledDeltaTime) { if (State == AppState.Paused) { yield return null; continue; } cards[slot].label.alpha = t / .22f; yield return null; }
            cards[slot].label.alpha = 1; taps.Reset(); busy = false; contact.Cancel(); contact.suspended = !Playing; UpdateHints();
        }
        void UpdateHints()
        {
            if (!Playing) return;
            if (State == AppState.Tutorial1)
            {
                string[] hints = { "Place hand on 3", "Choose +", "Choose 5 · watch it move into 3", "Choose 6 · optional: lift your OTHER hand within 0.5 s and hold it up", "Choose ÷", "Choose 2", "Choose the combined 8", "Choose ×", "Choose the combined 3" };
                instruction.text = tutorialStep < hints.Length ? hints[tutorialStep] : "24 · beautifully done";
            }
            else if (State == AppState.Tutorial2) instruction.text = "Now make 24 · combine pairs in any order";
            else instruction.text = Puzzle.First < 0 ? "NUMBER  →  OPERATOR  →  NUMBER" : !Puzzle.Operator.HasValue ? "CHOOSE AN OPERATOR" : "CHOOSE THE SECOND NUMBER";
            tapLabel.text = "";
        }
        void UpdateHUD()
        {
            if(scoreFeedback) displayedScore=scoreFeedback.DisplayedScore;
            timerLabel.text = "ACTIVE  " + Clock(State == AppState.Classic ? SessionSeconds : PuzzleSeconds);
            scoreLabel.text = "Score: " + displayedScore;
        }
        static string Clock(float seconds) => ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00");
    }
}
