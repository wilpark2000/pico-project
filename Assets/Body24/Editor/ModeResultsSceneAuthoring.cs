using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class ModeResultsSceneAuthoring
    {
        [MenuItem("BODY 24/UI/Expose game modes for editing")]
        public static void Modes()
        {
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
            Materialize(app);UILayoutSetup.Modes();SaveAndSelect(app,app.uiLayout.gameModeUI);
        }
        [MenuItem("BODY 24/UI/Expose session results for editing")]
        public static void Results()
        {
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
            Materialize(app);UILayoutSetup.Results();SaveAndSelect(app,app.uiLayout.resultsUI.gameObject);
        }
        public static void MaterializeBothScenes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(s.isDirty)EditorSceneManager.SaveScene(s);}
            string backup="Backups/BeforeEditableModesResults/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                if(!File.Exists(path))continue;File.Copy(path,backup+"/"+Path.GetFileName(path));
                var scene=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
                Materialize(app);UILayoutSetup.Results();EditorSceneManager.SaveScene(scene);
            }
            var current=UnityEngine.Object.FindAnyObjectByType<Body24App>();
            SaveAndSelect(current,current.uiLayout.resultsUI.gameObject);AssetDatabase.SaveAssets();
        }
        static void SaveAndSelect(Body24App app,GameObject root)
        {EditorSceneManager.SaveScene(app.gameObject.scene);Selection.activeGameObject=root;}
        static void Materialize(Body24App app)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            var ui=app.uiLayout;
            if(!ui.resultsUI || !ui.resultsMenuButton)throw new InvalidOperationException("Expected existing authored Session Results UI.");
            Undo.RecordObject(ui,"Bind editable modes and results");Undo.RecordObject(app.contact,"Register mode buttons");
            if(!ui.gameModeUI)
            {
                ui.gameModeUI=new GameObject("Game Mode UI",typeof(RectTransform));
                ui.gameModeUI.transform.SetParent(app.cards[0].transform.parent,false);
                Undo.RegisterCreatedObjectUndo(ui.gameModeUI,"Create editable mode menu");
            }
            var root=ui.gameModeUI.transform;
            if(!ui.modeTitle){ui.modeTitle=CopyText(app.title,root,"Mode Title");ui.modeTitle.text="CHOOSE A MODE";}
            if(!ui.modeSubtitle)
            {
                if(app.instructionBackground)
                {
                    var background=UnityEngine.Object.Instantiate(app.instructionBackground,root,false);
                    background.name="Mode Subtitle Background";MatchPose(app.instructionBackground.transform,background.transform);
                    background.enabled=true;background.gameObject.SetActive(true);background.transform.SetAsFirstSibling();
                    Undo.RegisterCreatedObjectUndo(background.gameObject,"Create mode subtitle background");
                }
                ui.modeSubtitle=CopyText(app.instruction,root,"Mode Subtitle");ui.modeSubtitle.text="CHOOSE YOUR PACE";
            }
            if(!ui.classicButton)ui.classicButton=CopyButton(app,root,"Classic Button","CLASSIC",85,false);
            if(!ui.practiceButton)ui.practiceButton=CopyButton(app,root,"24 Only Button","24 PRACTICE",-70,false);
            if(!ui.modeBackButton)
            {
                ui.modeBackButton=CopyButton(app,root,"Back Button","BACK",330,true);
                ui.modeBackButton.SetSize(new Vector2(180,70));ui.modeBackButton.surface.anchoredPosition=new Vector2(-450,330);
                ui.modeBackButton.SetFaceColor(new Color(.27f,.045f,.065f,.97f));
                if(ui.modeBackButton.jelly)ui.modeBackButton.jelly.Accent=new Color(1,.23f,.28f,1);
            }
            var targets=new List<HoldTarget>(app.contact.targets);
            foreach(var button in new[]{ui.classicButton,ui.practiceButton,ui.modeBackButton})if(!targets.Contains(button))targets.Add(button);
            app.contact.targets=targets.ToArray();
            ResultsTextAuthoring.Materialize(app);
            EditorUtility.SetDirty(ui);EditorUtility.SetDirty(app.contact);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
        static TMP_Text CopyText(TMP_Text source,Transform root,string name)
        {
            var copy=UnityEngine.Object.Instantiate(source,root,false);copy.name=name;MatchPose(source.transform,copy.transform);
            var inheritedLogo=copy.transform.Find("Logo Image");if(inheritedLogo)UnityEngine.Object.DestroyImmediate(inheritedLogo.gameObject);
            copy.enabled=true;copy.gameObject.SetActive(true);Undo.RegisterCreatedObjectUndo(copy.gameObject,"Create mode text");return copy;
        }
        static void MatchPose(Transform source,Transform copy)
        {
            var a=source.lossyScale;var b=copy.parent.lossyScale;copy.localScale=new Vector3(a.x/b.x,a.y/b.y,a.z/b.z);
            copy.SetPositionAndRotation(source.position,source.rotation);
        }
        static HoldTarget CopyButton(Body24App app,Transform root,string name,string text,float y,bool instant)
        {
            var button=UnityEngine.Object.Instantiate(app.uiLayout.playButton,root,false);button.name=name;
            button.transform.localRotation=Quaternion.identity;button.transform.localScale=Vector3.one;
            button.surface.anchorMin=button.surface.anchorMax=button.surface.pivot=new Vector2(.5f,.5f);
            button.SetSize(new Vector2(570,120));button.surface.anchoredPosition=new Vector2(0,y);button.SetLabel(text);
            button.activateOnPress=instant;button.gameplay=false;button.Fill(0);button.gameObject.SetActive(true);
            Undo.RegisterCreatedObjectUndo(button.gameObject,"Create mode button");return button;
        }
    }
}
