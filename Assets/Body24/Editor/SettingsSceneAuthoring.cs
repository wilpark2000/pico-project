using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class SettingsSceneAuthoring
    {
        [MenuItem("BODY 24/UI/Expose settings for editing")]
        public static void Expose()
        {
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
            Materialize(app);UILayoutSetup.Settings();EditorSceneManager.SaveScene(app.gameObject.scene);
            Selection.activeGameObject=app.uiLayout.settingsHeadings;
        }
        public static void MaterializeBothScenes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {
                var scene=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            }
            string backup="Backups/BeforeSceneOwnedSettings/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                if(!File.Exists(path))continue;
                File.Copy(path,backup+"/"+Path.GetFileName(path));
                var scene=EditorSceneManager.OpenScene(path);
                var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();Materialize(app);EditorSceneManager.SaveScene(scene);
            }
            UILayoutSetup.Settings();var current=UnityEngine.Object.FindAnyObjectByType<Body24App>();
            EditorSceneManager.SaveScene(current.gameObject.scene);AssetDatabase.SaveAssets();Selection.activeGameObject=current.uiLayout.settingsHeadings;
        }
        static void Materialize(Body24App app)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            var layout=app.uiLayout;
            if(!layout.settingsHeadings || !layout.maximumTitle || !layout.operatorTitle)
                throw new InvalidOperationException("Expected the existing authored settings headings.");
            Undo.RecordObject(layout,"Bind scene-owned settings");Undo.RecordObject(app.contact,"Register settings controls");
            if(layout.maximumNumberButtons==null || layout.maximumNumberButtons.Length!=4)Array.Resize(ref layout.maximumNumberButtons,4);
            layout.settingsHeadings.name="Settings UI";
            if(!layout.settingsTitle)
            {
                var title=UnityEngine.Object.Instantiate(app.title,layout.settingsHeadings.transform,false);
                title.name="Settings Title";title.text="SETTINGS";title.enabled=true;title.gameObject.SetActive(true);
                var inheritedLogo=title.transform.Find("Logo Image");if(inheritedLogo)UnityEngine.Object.DestroyImmediate(inheritedLogo.gameObject);
                var scale=app.title.transform.lossyScale;var parentScale=layout.settingsHeadings.transform.lossyScale;
                title.transform.localScale=new Vector3(scale.x/parentScale.x,scale.y/parentScale.y,scale.z/parentScale.z);
                title.transform.SetPositionAndRotation(app.title.transform.position,app.title.transform.rotation);
                layout.settingsTitle=title;Undo.RegisterCreatedObjectUndo(title.gameObject,"Create scene-owned settings title");
            }
            for(int i=0;i<4;i++)if(!layout.maximumNumberButtons[i])
                layout.maximumNumberButtons[i]=Copy(app.actions[3],layout.settingsHeadings.transform,"Maximum Number "+(i+10),(i+10).ToString(),"",new Vector2((i-1.5f)*200,105),new Vector2(180,110),false);
            if(!layout.recalibrateButton)
                layout.recalibrateButton=Copy(app.actions[6],layout.settingsHeadings.transform,"Recalibrate Button","RECALIBRATE","Measure a new playzone",new Vector2(0,-330),new Vector2(390,110),false);
            if(!layout.settingsBackButton)
                layout.settingsBackButton=Copy(app.actions[7],layout.settingsHeadings.transform,"Back Button","BACK","",new Vector2(-450,330),new Vector2(180,70),true);
            var targets=new List<HoldTarget>(app.contact.targets);
            foreach(var button in layout.maximumNumberButtons)if(!targets.Contains(button))targets.Add(button);
            foreach(var button in new[]{layout.recalibrateButton,layout.settingsBackButton})if(!targets.Contains(button))targets.Add(button);
            app.contact.targets=targets.ToArray();app.heightAdjuster.Initialize(app);app.operatorAdjuster.Initialize(app);
            layout.ApplyState(layout.previewState);EditorUtility.SetDirty(layout);EditorUtility.SetDirty(app.contact);
            EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
        static HoldTarget Copy(HoldTarget template,Transform parent,string name,string label,string caption,Vector2 position,Vector2 size,bool instant)
        {
            var button=UnityEngine.Object.Instantiate(template,parent,false);button.name=name;
            Undo.RegisterCreatedObjectUndo(button.gameObject,"Create scene-owned settings button");
            button.transform.localRotation=Quaternion.identity;button.transform.localScale=Vector3.one;
            button.surface.anchorMin=button.surface.anchorMax=new Vector2(.5f,.5f);button.surface.pivot=new Vector2(.5f,.5f);
            button.SetSize(size);button.surface.anchoredPosition=position;button.SetLabel(label,caption);
            button.activateOnPress=instant;button.gameplay=false;button.Fill(0);button.SetCombined(false);button.Highlight(false,button.jelly ? button.jelly.Accent : Color.white);
            button.gameObject.SetActive(true);return button;
        }
    }
}
