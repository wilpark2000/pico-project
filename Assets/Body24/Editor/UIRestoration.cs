using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Body24.Editor
{
    /// <summary>One-shot, targeted restoration from the saved pre-layout scene. No gameplay objects are replaced.</summary>
    public static class UIRestoration
    {
        const string Baseline="Backups/BeforeQuestSync/Body24Quest3-20261119-065203.unity";
        const string Reference="Assets/Body24/Editor/UIRestorationReference.unity";
        public static void Apply()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Use Edit Mode.");
            var app=Object.FindAnyObjectByType<Body24App>();
            var scene=app.gameObject.scene;
            foreach(var root in scene.GetRootGameObjects()) Undo.RegisterFullObjectHierarchyUndo(root,"Restore authored UI placement");
            Directory.CreateDirectory("Backups/BeforeUICorrection");
            File.Copy(scene.path,"Backups/BeforeUICorrection/Body24-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity");
            File.Copy(Baseline,Reference,true);AssetDatabase.ImportAsset(Reference,ImportAssetOptions.ForceSynchronousImport);
            Scene reference=default;
            try
            {
                reference=EditorSceneManager.OpenScene(Reference,OpenSceneMode.Additive);
                var old=reference.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Body24App>(true)).Single();
                var hud=(RectTransform)app.title.transform.parent;var oldHud=(RectTransform)old.title.transform.parent;
                CopyRect(hud,oldHud); // Original -70 degree slant and 0.81144 scale.
                RestoreText(app.title,old.title,hud);
                RestoreText(app.instruction,old.instruction,hud);
                RestoreText(app.scoreLabel,old.scoreLabel,hud);
                RestoreText(app.timerLabel,old.timerLabel,hud);
                var eyebrow=hud.Find("Eyebrow");var oldEyebrow=oldHud.Find("Eyebrow");
                if(eyebrow && oldEyebrow) RestoreText(eyebrow.GetComponent<TMP_Text>(),oldEyebrow.GetComponent<TMP_Text>(),hud);
                app.instructionBackground.transform.SetParent(hud,false);CopyRect(app.instructionBackground.rectTransform,old.instructionBackground.rectTransform);
                app.instructionBackground.color=old.instructionBackground.color;
                // Return these labels to the same presentation planes they occupied before the redesign.
                RestoreStatus(app.tapLabel,old.tapLabel,app,old,hud,oldHud);
                RestoreStatus(app.countdown,old.countdown,app,old,hud,oldHud);
                RestoreStatus(app.resultsLabel,old.resultsLabel,app,old,hud,oldHud);
                var calibration=(RectTransform)app.uiLayout.calibrationUI.transform;
                calibration.SetParent(null,false);CopyRect(calibration,(RectTransform)old.instructionPanel.transform);
                RestoreText(app.floatingInstruction,old.floatingInstruction,calibration);
                RestoreText(app.floatingCalibrationProgress,old.floatingCalibrationProgress,calibration);
                var header=calibration.Find("Prompt (1)");var oldHeader=old.instructionPanel.transform.Find("Prompt (1)");
                if(header && oldHeader) RestoreText(header.GetComponent<TMP_Text>(),oldHeader.GetComponent<TMP_Text>(),calibration);
                var panel=calibration.Find("Panel") as RectTransform;var oldPanel=old.instructionPanel.transform.Find("Panel") as RectTransform;
                if(panel && oldPanel) CopyRect(panel,oldPanel);
                var follow=calibration.GetComponent<SnapInstructionPanel>();follow.head=app.input.head.transform;follow.config=app.config;follow.enabled=true;
                app.uiLayout.previewReward=false;
                app.uiLayout.operatorTitle.rectTransform.anchoredPosition=new Vector2(0,-30);
                app.config.operatorReach=.30f;
                app.LayoutGameplay();app.SetOperatorReach(app.config.operatorReach);
                app.uiLayout.AnchorGroups();
                EditorUtility.SetDirty(app.config);EditorUtility.SetDirty(app);EditorUtility.SetDirty(app.uiLayout);
                Debug.Log("Restored original floating calibration, slanted upper-edge session UI, and a 0.30 m default operator offset. Slider range: "+app.MinimumOperatorReach.ToString("F4")+" to "+app.MaximumOperatorReach.ToString("F4")+" m.");
            }
            finally
            {
                if(reference.IsValid()) EditorSceneManager.CloseScene(reference,true);
                AssetDatabase.DeleteAsset(Reference);
            }
            SceneManager.SetActiveScene(scene);
            UILayoutSetup.Session();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Selection.activeGameObject=app.title.transform.parent.gameObject;
        }
        static void RestoreStatus(TMP_Text target,TMP_Text source,Body24App app,Body24App old,Transform hud,Transform oldHud)
        {
            if(source.transform.parent==oldHud) {RestoreText(target,source,hud);return;}
            RestoreText(target,source,app.cards[0].transform.parent);
            target.transform.position=app.frame.TransformPoint(old.frame.InverseTransformPoint(source.transform.position));
        }
        static void RestoreText(TMP_Text target,TMP_Text source,Transform parent)
        {
            target.transform.SetParent(parent,false);CopyRect(target.rectTransform,source.rectTransform);
            target.fontSize=source.fontSize;target.enableAutoSizing=source.enableAutoSizing;
            target.fontSizeMin=source.fontSizeMin;target.fontSizeMax=source.fontSizeMax;
            target.fontStyle=source.fontStyle;target.alignment=source.alignment;target.margin=source.margin;
        }
        static void CopyRect(RectTransform target,RectTransform source)
        {
            target.anchorMin=source.anchorMin;target.anchorMax=source.anchorMax;target.pivot=source.pivot;
            target.sizeDelta=source.sizeDelta;target.anchoredPosition3D=source.anchoredPosition3D;
            target.localRotation=source.localRotation;target.localScale=source.localScale;
        }
    }
}
