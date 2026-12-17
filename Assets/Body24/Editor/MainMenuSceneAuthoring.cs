using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class MainMenuSceneAuthoring
    {
        [MenuItem("BODY 24/UI/Expose main menu for editing")]
        public static void Expose()
        {
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();Materialize(app);UILayoutSetup.Menu();
            EditorSceneManager.SaveScene(app.gameObject.scene);Selection.activeGameObject=app.uiLayout.mainMenuUI;
        }
        public static void MaterializeBothScenes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(s.isDirty)EditorSceneManager.SaveScene(s);}
            string backup="Backups/BeforeSceneOwnedMainMenu/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                if(!File.Exists(path))continue;File.Copy(path,backup+"/"+Path.GetFileName(path));
                var scene=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
                Materialize(app);EditorSceneManager.SaveScene(scene);
            }
            UILayoutSetup.Menu();var current=UnityEngine.Object.FindAnyObjectByType<Body24App>();
            EditorSceneManager.SaveScene(current.gameObject.scene);AssetDatabase.SaveAssets();Selection.activeGameObject=current.uiLayout.mainMenuUI;
        }
        static void Materialize(Body24App app)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            var ui=app.uiLayout;Undo.RecordObject(ui,"Bind scene-owned main menu");Undo.RecordObject(app.contact,"Register main menu controls");
            if(!ui.mainMenuUI)
            {
                ui.mainMenuUI=new GameObject("Main Menu UI",typeof(RectTransform));ui.mainMenuUI.transform.SetParent(app.cards[0].transform.parent,false);
                Undo.RegisterCreatedObjectUndo(ui.mainMenuUI,"Create editable main menu group");
            }
            var root=ui.mainMenuUI.transform;
            if(!ui.menuTitle){ui.menuTitle=CopyGraphic(app.title,root,"Menu Title");ui.menuTitle.text="BODY <color=#64FFC0>24</color>";}
            if(!ui.menuSubtitle)
            {
                if(app.instructionBackground){var background=CopyGraphic(app.instructionBackground,root,"Menu Subtitle Background");background.enabled=true;background.transform.SetAsFirstSibling();}
                ui.menuSubtitle=CopyGraphic(app.instruction,root,"Menu Subtitle");ui.menuSubtitle.text="MIND IN FOCUS. BODY IN BALANCE.";
            }
            if(!ui.playButton)ui.playButton=CopyButton(app,app.actions[0],root,"Play Button","PLAY",120);
            if(!ui.tutorialButton)ui.tutorialButton=CopyButton(app,app.actions[1],root,"Tutorial Button","TUTORIAL",-35);
            if(!ui.menuSettingsButton)ui.menuSettingsButton=CopyButton(app,app.actions[2],root,"Settings Button","SETTINGS",-190);
            var targets=new List<HoldTarget>(app.contact.targets);foreach(var button in new[]{ui.playButton,ui.tutorialButton,ui.menuSettingsButton})if(!targets.Contains(button))targets.Add(button);
            app.contact.targets=targets.ToArray();LogoSceneAuthoring.Materialize(app);ui.ApplyState(ui.previewState);
            EditorUtility.SetDirty(ui);EditorUtility.SetDirty(app.contact);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
        static T CopyGraphic<T>(T source,Transform parent,string name) where T:Component
        {
            var copy=UnityEngine.Object.Instantiate(source,parent,false);copy.name=name;copy.gameObject.SetActive(true);
            var scale=source.transform.lossyScale;var parentScale=parent.lossyScale;
            copy.transform.localScale=new Vector3(scale.x/parentScale.x,scale.y/parentScale.y,scale.z/parentScale.z);
            copy.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
            Undo.RegisterCreatedObjectUndo(copy.gameObject,"Create main menu artwork");return copy;
        }
        static HoldTarget CopyButton(Body24App app,HoldTarget source,Transform parent,string name,string label,float y)
        {
            var button=UnityEngine.Object.Instantiate(source,parent,false);button.name=name;
            button.transform.localRotation=Quaternion.identity;button.transform.localScale=Vector3.one;
            button.surface.anchorMin=button.surface.anchorMax=new Vector2(.5f,.5f);button.surface.pivot=new Vector2(.5f,.5f);
            button.SetSize(new Vector2(570,120));button.surface.anchoredPosition=new Vector2(0,y);button.SetLabel(label);
            button.activateOnPress=false;button.gameplay=false;button.Fill(0);button.SetCombined(false);
            button.SetFaceColor(app.config.ink);button.highlightedFill=app.config.selectedFill;button.Highlight(false,app.config.mint);
            button.gameObject.SetActive(true);Undo.RegisterCreatedObjectUndo(button.gameObject,"Create main menu button");return button;
        }
    }
}
