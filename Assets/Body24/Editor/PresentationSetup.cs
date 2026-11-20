using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Body24.UIEffects;

namespace Body24.Editor
{
    public static class PresentationSetup
    {
        [MenuItem("BODY 24/Apply reusable button design and height handles")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Apply in Edit Mode.");
            var app=Object.FindAnyObjectByType<Body24App>();
            if(!app) throw new System.InvalidOperationException("Open the BODY24 scene.");
            foreach(var name in new[]{"NumberCard","OperatorButton","GroundActionButton","ResetButton"})
            {
                string path="Assets/Body24/Prefabs/"+name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try { root.GetComponent<HoldTarget>().ApplyJellyStyle(app.config.ink,app.config.mint); PrefabUtility.SaveAsPrefabAsset(root,path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var before=new HashSet<int>();
            foreach(var root in app.gameObject.scene.GetRootGameObjects())
            {
                Undo.RegisterFullObjectHierarchyUndo(root,"Apply BODY24 button design");
                foreach(var component in root.GetComponentsInChildren<Component>(true)) if(component) before.Add(component.GetInstanceID());
                foreach(var t in root.GetComponentsInChildren<Transform>(true)) before.Add(t.gameObject.GetInstanceID());
            }
            app.PreparePresentation();
            foreach(var root in app.gameObject.scene.GetRootGameObjects())
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if(!before.Contains(t.gameObject.GetInstanceID())) Undo.RegisterCreatedObjectUndo(t.gameObject,"Create reusable UI effects");
                    else foreach(var c in t.GetComponents<Component>())
                        if(c && !before.Contains(c.GetInstanceID())) Undo.RegisterCreatedObjectUndo(c,"Add BODY24 presentation component");
                }
            foreach(var target in app.contact.targets) if(target) EditorUtility.SetDirty(target);
            EditorUtility.SetDirty(app); EditorUtility.SetDirty(app.heightAdjuster); EditorUtility.SetDirty(app.scoreFeedback);
            EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
            if(!EditorSceneManager.SaveScene(app.gameObject.scene)) throw new System.Exception("Scene save failed.");
            AssetDatabase.SaveAssets();
            Debug.Log("Applied shared Jelly Button Graphic to scene and four reusable button prefabs; scene saved.");
        }

        [MenuItem("BODY 24/Render jelly button preview")]
        public static void RenderPreview()
        {
            var app=Object.FindAnyObjectByType<Body24App>();
            var scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("Jelly preview"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
            RenderTexture rt=null; Texture2D image=null;
            var previous=RenderTexture.active; var previousTime=Shader.GetGlobalVector("_Time");
            try
            {
                var cameraObject=new GameObject("Camera",typeof(Camera)); cameraObject.transform.SetParent(root.transform);
                var camera=cameraObject.GetComponent<Camera>(); camera.scene=scene; camera.enabled=false; camera.orthographic=true; camera.orthographicSize=320;
                camera.transform.position=new Vector3(0,0,-1000); camera.farClipPlane=2000; camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.012f,.02f,.03f,1);
                rt=new RenderTexture(1024,640,24); rt.Create(); camera.targetTexture=rt;
                var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas)); canvasObject.transform.SetParent(root.transform);
                var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=camera;
                var labels=new[]{"CLASSIC","MENU BUTTON","8  ·  COMBINED","HOLDING  ·  65%","24 ONLY  ·  TAP","SKIP  −50"};
                for(int i=0;i<6;i++)
                {
                    var go=new GameObject(labels[i],typeof(RectTransform),typeof(CanvasRenderer),typeof(JellyButtonGraphic)); go.transform.SetParent(canvas.transform,false);
                    var graphic=go.GetComponent<JellyButtonGraphic>(); graphic.color=i==5 ? new Color(.27f,.045f,.065f,.97f) : app.config.ink;
                    graphic.Accent=i==5 ? new Color(1,.23f,.28f) : app.config.mint;
                    graphic.rectTransform.sizeDelta=new Vector2(360,110); graphic.rectTransform.anchoredPosition=new Vector2(i%2==0 ? -245 : 245,180-(i/2)*180);
                    if(i==2) graphic.SetCombined(true);
                    if(i==3) graphic.SetHold(.65f);
                    if(i==4) graphic.Pulse();
                    var label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI)); label.transform.SetParent(go.transform,false);
                    var text=label.GetComponent<TextMeshProUGUI>(); text.font=app.cards[0].label.font; text.fontSize=28; text.text=labels[i]; text.alignment=TextAlignmentOptions.Center;
                    text.rectTransform.sizeDelta=new Vector2(340,80); text.raycastTarget=false;
                }
                Canvas.ForceUpdateCanvases(); Shader.SetGlobalVector("_Time",new Vector4(0,Time.time+.055f,0,0)); camera.Render();
                RenderTexture.active=rt; image=new Texture2D(1024,640,TextureFormat.RGBA32,false);
                image.ReadPixels(new Rect(0,0,1024,640),0,0); image.Apply();
                File.WriteAllBytes("Assets/Body24/UIEffects/JellyButtonPreview.png",image.EncodeToPNG());
            }
            finally
            {
                Shader.SetGlobalVector("_Time",previousTime); RenderTexture.active=previous;
                Object.DestroyImmediate(root); if(rt) {rt.Release();Object.DestroyImmediate(rt);} if(image) Object.DestroyImmediate(image);
                EditorSceneManager.ClosePreviewScene(scene);
            }
            AssetDatabase.Refresh();
        }
    }
}
