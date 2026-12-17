using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class LogoSceneAuthoring
    {
        const string LogoPath="Assets/Body24/Art/Body 24 Logo.png";
        [MenuItem("BODY 24/UI/Use Art logo image")]
        public static void MaterializeBothScenes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            if(!sprite)throw new InvalidOperationException("Import Body 24 Logo.png as a Single sprite first.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(s.isDirty)EditorSceneManager.SaveScene(s);}
            string backup="Backups/BeforeArtLogo/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                if(!File.Exists(path))continue;File.Copy(path,backup+"/"+Path.GetFileName(path));
                var scene=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
                Materialize(app);UILayoutSetup.Menu();EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();var current=UnityEngine.Object.FindAnyObjectByType<Body24App>();Selection.activeGameObject=current.uiLayout.menuLogo.gameObject;
        }
        public static void Materialize(Body24App app)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);if(!sprite)return;
            Undo.RecordObject(app.uiLayout,"Assign Body 24 logo artwork");
            foreach(var text in app.gameObject.scene.GetRootGameObjects())
                foreach(var label in text.GetComponentsInChildren<TMP_Text>(true))
                {
                    string plain="";bool tag=false;
                    foreach(char c in label.text){if(c=='<'){tag=true;continue;}if(c=='>'){tag=false;continue;}if(!tag&&!char.IsWhiteSpace(c))plain+=c;}
                    if(!string.Equals(plain,"BODY24",StringComparison.OrdinalIgnoreCase))continue;
                    var child=label.transform.Find("Logo Image");UnityEngine.UI.Image image;
                    if(child)image=child.GetComponent<UnityEngine.UI.Image>();
                    else
                    {
                        var go=new GameObject("Logo Image",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.Image));go.layer=label.gameObject.layer;
                        go.transform.SetParent(label.transform,false);Undo.RegisterCreatedObjectUndo(go,"Replace brand text with artwork");
                        image=go.GetComponent<UnityEngine.UI.Image>();var rect=image.rectTransform;
                        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                    }
                    Undo.RecordObject(image,"Use supplied logo sprite");image.sprite=sprite;image.color=Color.white;image.preserveAspect=true;image.raycastTarget=false;
                    Undo.RecordObject(label,"Hide text logo");label.enabled=false;
                    if(label==app.title)app.uiLayout.sessionLogo=image;
                    if(label==app.uiLayout.menuTitle)app.uiLayout.menuLogo=image;
                    EditorUtility.SetDirty(label);EditorUtility.SetDirty(image);
                }
            EditorUtility.SetDirty(app.uiLayout);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
    }
}
