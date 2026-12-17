using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Body24.Editor
{
    public static class UILayoutSetup
    {
        static Body24App App()=>Object.FindAnyObjectByType<Body24App>();
        [MenuItem("BODY 24/UI/Expose current session UI for editing")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Use Edit Mode.");
            var app=App();
            Show(app,AppState.Classic);
            EditorUtility.SetDirty(app.uiLayout);
            EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
            EditorSceneManager.SaveScene(app.gameObject.scene);
            Selection.activeGameObject=app.title.transform.parent.gameObject;
        }
        public static void Show(Body24App app,AppState state)
        {
            if(EditorApplication.isPlaying) return;
            app.LayoutGameplay();app.SetOperatorReach(Mathf.Clamp(app.OperatorReach,app.MinimumOperatorReach,app.MaximumOperatorReach));
            app.uiLayout.previewEnabled=true;app.uiLayout.previewState=state;
            app.guides.gameObject.SetActive(state!=AppState.Calibration && state!=AppState.Practice);
            typeof(Body24App).GetMethod("Enter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,new object[]{state});
            var practice=app.GetComponent<Practice24Mode>();
            if(practice && practice.panel) practice.panel.SetActive(state==AppState.Practice);
            if(state==AppState.Classic)
            {
                app.Puzzle.Load(new[]{3,5,6,2});app.Puzzle.Cards[1]=new Rational(8);app.Puzzle.Intermediate[1]=true;app.Puzzle.SelectNumber(0,out _);
                typeof(Body24App).GetMethod("RefreshCards",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,null);
                app.instruction.text="CHOOSE AN OPERATOR";app.scoreLabel.text="Score: 0";app.timerLabel.text="ACTIVE  00:00";app.tapLabel.text="";
            }
            app.reward.text="+30 pts";app.reward.gameObject.SetActive(state==AppState.Classic && app.uiLayout.previewReward);
            if(app.scoreFeedback.holdCaptionTemplate) app.scoreFeedback.holdCaptionTemplate.gameObject.SetActive(state==AppState.Classic && app.uiLayout.previewReward);
            app.uiLayout.ApplyState(state);app.heightAdjuster.Layout();app.operatorAdjuster.Layout();
            if(state==AppState.Paused && app.uiLayout.pauseZone)
            {
                var ring=app.uiLayout.pauseZone.ring;
                ring.Simulate(1,true,true,true);ring.Pause(true);
            }
            if(state==AppState.Calibration || state==AppState.Placement)
            {
                var forward=Vector3.ProjectOnPlane(app.input.head.transform.forward,Vector3.up).normalized;
                if(forward.sqrMagnitude>.01f) app.uiLayout.calibrationUI.transform.SetPositionAndRotation(app.input.head.transform.position+forward*app.config.followDistance,Quaternion.LookRotation(forward));
            }
            EditorUtility.SetDirty(app.uiLayout);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
        [MenuItem("BODY 24/UI/Preview Session")] public static void Session()=>Show(App(),AppState.Classic);
        [MenuItem("BODY 24/UI/Preview Settings")] public static void Settings()=>Show(App(),AppState.Settings);
        [MenuItem("BODY 24/UI/Preview Menu")] public static void Menu()=>Show(App(),AppState.Menu);
        [MenuItem("BODY 24/UI/Preview Game Modes")] public static void Modes()=>Show(App(),AppState.Modes);
        [MenuItem("BODY 24/UI/Preview Calibration")] public static void Calibration()=>Show(App(),AppState.Calibration);
        [MenuItem("BODY 24/UI/Preview Paused")] public static void Paused()=>Show(App(),AppState.Paused);
        [MenuItem("BODY 24/UI/Preview Results")] public static void Results()=>Show(App(),AppState.Results);
        [MenuItem("BODY 24/UI/Preview 24 Only")] public static void Practice()=>Show(App(),AppState.Practice);
    }
    [CustomEditor(typeof(Body24UILayout))]
    public sealed class Body24UILayoutInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();var layout=(Body24UILayout)target;
            EditorGUILayout.HelpBox("Session UI children keep their authored RectTransforms during play. Preview each state, then edit its scene objects. The existing upper-edge pivot and authored slant are retained. Enable Preview Reward only when editing popup templates.",MessageType.Info);
            if(GUILayout.Button("Show selected preview")) UILayoutSetup.Show(layout.app,layout.previewState);
        }
    }
}
