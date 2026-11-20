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
        public RectTransform resultsUI;
        public HoldTarget resultsMenuButton;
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
            if(!settingsHeadings)
            {
                settingsHeadings=new GameObject("Settings Sections",typeof(RectTransform));
                settingsHeadings.transform.SetParent(app.cards[0].transform.parent,false);
                maximumTitle=Heading("Maximum Number Title","MAXIMUM NUMBER",210);
                operatorTitle=Heading("Operator Offset Title","OPERATOR OFFSET\nADJUSTMENT",-30);
            }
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
        TMP_Text Heading(string name,string text,float y)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)); go.transform.SetParent(settingsHeadings.transform,false);
            var label=go.GetComponent<TextMeshProUGUI>(); label.font=app.title.font; label.fontSize=28;
            label.alignment=TextAlignmentOptions.Center;label.color=new Color(.9f,.96f,.94f,1);label.text=text;label.raycastTarget=false;
            label.rectTransform.sizeDelta=new Vector2(580,80);label.rectTransform.anchoredPosition=new Vector2(0,y);return label;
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
            if(resultsUI) resultsUI.SetPositionAndRotation(app.frame.TransformPoint(new Vector3(0,.002f,app.StandingHeight-.12f)),app.frame.rotation*Quaternion.Euler(90,0,0));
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
            calibrationUI.SetActive(setup); app.instructionPanel.SetActive(state==AppState.Paused);
            settingsHeadings.SetActive(state==AppState.Settings);
            app.title.gameObject.SetActive(floor && state!=AppState.PlankStart && state!=AppState.Results);
            app.title.text=state==AppState.Settings ? "SETTINGS" : state==AppState.Modes ? "CHOOSE A MODE" : "BODY <color=#64FFC0>24</color>";
            app.instruction.gameObject.SetActive(floor && state!=AppState.Settings && state!=AppState.PlankStart && state!=AppState.Results);
            app.scoreLabel.gameObject.SetActive(session || state==AppState.Paused);
            app.timerLabel.gameObject.SetActive(session || state==AppState.Paused);
            app.tapLabel.gameObject.SetActive(false);
            app.resultsLabel.gameObject.SetActive(state==AppState.Results);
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
