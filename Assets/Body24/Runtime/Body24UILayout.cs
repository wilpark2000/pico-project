using TMPro;
using UnityEngine;

namespace Body24
{
    /// <summary>Scene-owned UI, with explicit state previews and no per-frame child layout rewriting.</summary>
    public sealed class Body24UILayout : MonoBehaviour
    {
        public Body24App app;
        public bool previewEnabled = true;
        public AppState previewState = AppState.Classic;
        public bool previewReward;
        public GameObject calibrationUI, settingsHeadings;
        public TMP_Text pauseMessage, maximumTitle, operatorTitle;
        public GameObject endSessionBadge;
        public ClassicPauseZone pauseZone;
        public ProgressTracker progressTracker;
        public RectTransform resultsUI;
        public HoldTarget resultsMenuButton;
        public TMP_Text resultTimeValue, resultScoreValue, resultPuzzlesValue, resultAverageValue;
        public bool HasSeparateResultValues=>resultTimeValue && resultScoreValue && resultPuzzlesValue && resultAverageValue;
        public void SetResultValues(string time,string score,string puzzles,string average)
        {
            resultTimeValue.text=time;resultScoreValue.text=score;
            resultPuzzlesValue.text=puzzles;resultAverageValue.text=average;
        }
        public HoldTarget[] maximumNumberButtons=new HoldTarget[4];
        public HoldTarget recalibrateButton, settingsBackButton;
        public TMP_Text settingsTitle;
        public GameObject mainMenuUI;
        public TMP_Text menuTitle, menuSubtitle;
        public UnityEngine.UI.Image menuLogo, sessionLogo;
        public HoldTarget playButton, tutorialButton, menuSettingsButton;
        public GameObject gameModeUI;
        public TMP_Text modeTitle, modeSubtitle;
        public HoldTarget classicButton, practiceButton, modeBackButton;
        public bool IsModeTarget(HoldTarget target)=>target==classicButton || target==practiceButton || target==modeBackButton;
        public bool IsMainMenuTarget(HoldTarget target)=>target==playButton || target==tutorialButton || target==menuSettingsButton;
        public bool IsSettingsTarget(HoldTarget target)
        {
            if(target==recalibrateButton || target==settingsBackButton)return true;
            foreach(var button in maximumNumberButtons)if(button==target)return true;
            return false;
        }
        Transform sessionPivot;
        Quaternion sessionRotationInPlayzone;
        public void Initialize(Body24App owner)
        {
            app=owner;
            // Capture the designer's tilt once, before following the calibrated playzone.
            sessionPivot=null;
            if(!calibrationUI)
            {
                // Separate floating calibration and pause panels, retaining their original behavior.
                pauseMessage=app.floatingInstruction;
                calibrationUI=Instantiate(app.instructionPanel); calibrationUI.name="Calibration UI";
                var follower=calibrationUI.GetComponent<SnapInstructionPanel>(); if(follower) {follower.head=app.input.head.transform;follower.config=app.config;follower.enabled=true;}
                app.floatingInstruction=calibrationUI.transform.Find(pauseMessage.name).GetComponent<TMP_Text>();
                app.floatingCalibrationProgress=calibrationUI.transform.Find("CalibrationProgress").GetComponent<TMP_Text>();
                foreach(var name in new[]{"LeftHandOutline","RightHandOutline"})
                { var icon=calibrationUI.transform.Find(name);if(icon) icon.gameObject.SetActive(false); }
                pauseMessage.text="OUTSIDE PLAYZONE\nReturn to resume";
                var header=app.instructionPanel.transform.Find("Prompt (1)"); if(header) header.GetComponent<TMP_Text>().text="PAUSED";
                foreach(var name in new[]{"LeftHandOutline","RightHandOutline","CalibrationProgress"})
                {var child=app.instructionPanel.transform.Find(name);if(child) child.gameObject.SetActive(false);}
            }
            if(!settingsHeadings) Debug.LogError("Assign the scene-owned Settings UI before starting BODY24.",this);
            if(!endSessionBadge)
            {
                endSessionBadge=new GameObject("End Session Label",typeof(RectTransform),typeof(CanvasRenderer),typeof(Body24.UIEffects.JellyButtonGraphic));
                endSessionBadge.transform.SetParent(app.okPrompt.transform,false);
                var face=endSessionBadge.GetComponent<Body24.UIEffects.JellyButtonGraphic>();face.color=new Color(.06f,.09f,.12f,.94f);face.Accent=new Color(.7f,.75f,.8f,0);face.raycastTarget=false;
                face.rectTransform.sizeDelta=new Vector2(300,70);face.rectTransform.anchoredPosition=new Vector2(0,-125);
                var label=new GameObject("End Session Text",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(endSessionBadge.transform,false);
                var text=label.GetComponent<TextMeshProUGUI>();text.text="End session";text.font=app.title.font;text.fontSize=28;text.alignment=TextAlignmentOptions.Center;text.color=Color.white;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.NoWrap;
                text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;
            }
            endSessionBadge.SetActive(false);
            AnchorGroups();
        }
        public void AnchorGroups()
        {
            if(!app || !app.frame || !app.title) return;
            var pivot=app.title.transform.parent;
            if(!pivot) return;
            if(sessionPivot!=pivot || !Application.isPlaying)
            {
                sessionPivot=pivot;
                sessionRotationInPlayzone=Quaternion.Inverse(app.frame.rotation)*pivot.rotation;
            }
            // Only the group's pose follows the top edge. Authored children and scale stay untouched.
            pivot.SetPositionAndRotation(
                app.frame.TransformPoint(new Vector3(0,0,app.StandingHeight)),
                app.frame.rotation*sessionRotationInPlayzone);
            // Results inherit the playzone through Ground Canvas; retain their authored local pose.
            if(progressTracker)progressTracker.FollowPlayzone();
        }
        public void ApplyState(AppState state)
        {
            bool setup=state==AppState.Calibration || state==AppState.Placement;
            bool session=state==AppState.Classic || state==AppState.Tutorial1 || state==AppState.Tutorial2;
            bool floor=!setup && state!=AppState.Practice;
            // A saved inactive canvas or a previous practice session must not hide floor gameplay.
            app.cards[0].transform.parent.gameObject.SetActive(state!=AppState.Calibration && state!=AppState.Practice);
            app.title.transform.parent.gameObject.SetActive(floor);
            if(resultsUI) resultsUI.gameObject.SetActive(state==AppState.Results);
            if(endSessionBadge) endSessionBadge.SetActive(state==AppState.Paused);
            calibrationUI.SetActive(setup); app.instructionPanel.SetActive(state==AppState.Paused && !app.ClassicPause);
            if(pauseZone)pauseZone.Refresh(app);
            settingsHeadings.SetActive(state==AppState.Settings);
            if(mainMenuUI) mainMenuUI.SetActive(state==AppState.Menu);
            if(gameModeUI) gameModeUI.SetActive(state==AppState.Modes);
            if(progressTracker)progressTracker.ApplyState(state);
            app.title.gameObject.SetActive(floor && !app.ClassicPause && state!=AppState.PlankStart && state!=AppState.Results && state!=AppState.Settings && state!=AppState.Menu && state!=AppState.Modes);
            app.title.text=state==AppState.Settings ? "SETTINGS" : state==AppState.Modes ? "CHOOSE A MODE" : "BODY <color=#64FFC0>24</color>";
            // Keep the original TMP references for fonts and pivots; scene-owned images render the branding.
            if(sessionLogo)app.title.enabled=false;
            if(menuLogo)menuTitle.enabled=false;
            app.instruction.gameObject.SetActive(floor && !app.ClassicPause && state!=AppState.Settings && state!=AppState.PlankStart && state!=AppState.Results && state!=AppState.Menu && state!=AppState.Modes);
            app.scoreLabel.gameObject.SetActive(session || state==AppState.Paused);
            app.timerLabel.gameObject.SetActive(session || state==AppState.Paused);
            app.tapLabel.gameObject.SetActive(false);
            app.resultsLabel.gameObject.SetActive(state==AppState.Results);
            if(HasSeparateResultValues) app.resultsLabel.enabled=false;
            app.countdown.gameObject.SetActive(state==AppState.PlankStart);
            app.footer.gameObject.SetActive(false);
            if(Application.isPlaying && app.scoreFeedback && app.scoreFeedback.holdCaptionTemplate) app.scoreFeedback.holdCaptionTemplate.gameObject.SetActive(false);
            var eyebrow=app.title.transform.parent.Find("Eyebrow"); if(eyebrow) eyebrow.gameObject.SetActive(session);
            app.guides.ShowLanes(app.ShowHandPlacements);
            if(app.operatorAdjuster) app.operatorAdjuster.Layout();
            AnchorGroups();
        }
    }
}
