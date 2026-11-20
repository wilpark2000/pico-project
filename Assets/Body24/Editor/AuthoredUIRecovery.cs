using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Body24.Editor
{
    public static class AuthoredUIRecovery
    {
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();var scene=app.gameObject.scene;
            var mode=app.GetComponent<Practice24Mode>();if(!mode)mode=Undo.AddComponent<Practice24Mode>(app.gameObject);
            if(!mode.panel)
            {
                const string path="Assets/Body24/Editor/PracticeUIReference.unity";
                File.Copy("Backups/BeforeSetupCorrection/Body24-20261120-035936.unity",path,true);
                AssetDatabase.ImportAsset(path);
                var reference=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                try
                {
                    var original=reference.GetRootGameObjects().Single(g=>g.name=="24 Practice");
                    var copy=UnityEngine.Object.Instantiate(original);copy.name=original.name;
                    SceneManager.MoveGameObjectToScene(copy,scene);copy.hideFlags=HideFlags.None;copy.SetActive(false);
                    Undo.RegisterCreatedObjectUndo(copy,"Restore authored 24-only UI");mode.panel=copy;
                }
                finally {EditorSceneManager.CloseScene(reference,true);EditorSceneManager.SetActiveScene(scene);AssetDatabase.DeleteAsset(path);}
            }
            Undo.RecordObject(mode,"Bind authored practice controls");mode.app=app;
            var targets=mode.panel.GetComponentsInChildren<HoldTarget>(true);
            mode.cards=targets.Where(t=>t.name.Trim()=="Practice").ToArray();
            if(mode.cards.Length!=4)throw new InvalidOperationException("Expected the four authored number cards.");
            mode.operators=new[]{"+","−","×","÷"}.Select(op=>targets.Single(t=>t.name=="Practice "+op)).ToArray();
            mode.menuButton=targets.Single(t=>t.name=="Practice EXIT");mode.resetButton=targets.Single(t=>t.name=="Practice RESET");mode.skipButton=targets.Single(t=>t.name=="Practice SKIP");
            mode.stats=mode.panel.transform.Find("Session Stats").GetComponent<TMP_Text>();mode.hint=mode.panel.transform.Find("Instruction").GetComponent<TMP_Text>();
            mode.menuButton.label.text="Menu";mode.panel.SetActive(false);
            var layout=app.uiLayout;
            if(!layout.resultsUI)
            {
                var go=new GameObject("Session Results UI",typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,"Create editable session results group");
                var group=go.GetComponent<RectTransform>();group.SetParent(app.cards[0].transform.parent,false);group.pivot=new Vector2(.5f,1);group.sizeDelta=new Vector2(800,600);layout.resultsUI=group;
                var button=UnityEngine.Object.Instantiate(app.actions[7],group);button.name="Results Menu";
                button.SetLabel("Menu");button.SetSize(new Vector2(320,100));button.surface.anchorMin=button.surface.anchorMax=new Vector2(.5f,1);button.surface.anchoredPosition=new Vector2(0,-55);
                button.label.textWrappingMode=TextWrappingModes.NoWrap;button.label.enableAutoSizing=true;button.label.fontSizeMin=24;button.label.fontSizeMax=40;button.label.fontSize=40;
                button.activateOnPress=true;button.gameplay=false;button.SetFaceColor(app.config.ink);button.Highlight(false,app.config.mint);button.gameObject.SetActive(true);layout.resultsMenuButton=button;
                var contactTargets=app.contact.targets.ToList();contactTargets.Add(button);app.contact.targets=contactTargets.ToArray();
                var title=new GameObject("Results Heading",typeof(RectTransform),typeof(TextMeshProUGUI));title.transform.SetParent(group,false);
                var text=title.GetComponent<TextMeshProUGUI>();text.text="SESSION COMPLETE";text.font=app.title.font;text.fontSize=34;text.color=Color.white;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
                text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.5f,1);text.rectTransform.anchoredPosition=new Vector2(0,-160);text.rectTransform.sizeDelta=new Vector2(760,60);
                var stats=app.resultsLabel.rectTransform;stats.SetParent(group,false);stats.anchorMin=stats.anchorMax=new Vector2(.5f,1);stats.pivot=new Vector2(.5f,.5f);stats.anchoredPosition=new Vector2(0,-400);stats.localRotation=Quaternion.identity;stats.localScale=Vector3.one;stats.sizeDelta=new Vector2(760,340);
                app.resultsLabel.fontSize=32;app.resultsLabel.enableAutoSizing=false;app.resultsLabel.alignment=TextAlignmentOptions.Center;app.resultsLabel.margin=new Vector4(16,16,16,16);
            }
            layout.ApplyState(layout.previewState);layout.AnchorGroups();
            EditorUtility.SetDirty(mode);EditorUtility.SetDirty(layout);EditorUtility.SetDirty(app.contact);EditorUtility.SetDirty(app);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Selection.activeObject=mode;
            Debug.Log("Restored authored practice children without layout changes; bound controls; enabled session root and formatted editable results group.");
        }
    }
}
