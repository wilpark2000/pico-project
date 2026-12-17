using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class ProgressTrackerPreviewRenderer
    {
        [MenuItem("BODY 24/UI/Capture progress design previews")]
        public static void Capture()
        {
            if(EditorApplication.isPlaying)return;
            var app=Object.FindAnyObjectByType<Body24App>();var tracker=app.uiLayout.progressTracker;
            var go=new GameObject("Temporary Progress Preview",typeof(Camera));var target=new RenderTexture(1600,1100,24);var previous=RenderTexture.active;
            try
            {
                var camera=go.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=.49f;
                camera.nearClipPlane=.01f;camera.farClipPlane=10;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.055f);
                target.Create();camera.targetTexture=target;Directory.CreateDirectory("Temp/ProgressTrackerPreview");
                foreach(bool mind in new[]{false,true})
                {
                    tracker.showMind=mind;UILayoutSetup.Menu();
                    camera.transform.SetPositionAndRotation(tracker.frontUI.TransformPoint(new Vector3(0,1050,-2300)),tracker.frontUI.rotation);
                    Write(camera,target,mind?"Mind":"Body");
                }
                camera.orthographic=false;camera.fieldOfView=60;camera.transform.position=app.frame.TransformPoint(new Vector3(0,1.7f,-.2f));
                camera.transform.rotation=Quaternion.LookRotation(app.frame.TransformPoint(new Vector3(0,.45f,1.55f))-camera.transform.position,app.frame.up);
                Write(camera,target,"Playzone");
            }
            finally
            {
                RenderTexture.active=previous;Object.DestroyImmediate(go);target.Release();Object.DestroyImmediate(target);
                EditorSceneManager.MarkSceneDirty(app.gameObject.scene);EditorSceneManager.SaveScene(app.gameObject.scene);
                Selection.activeGameObject=tracker.frontUI.gameObject;
            }
        }
        static void Write(Camera camera,RenderTexture target,string name)
        {
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
            var texture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try{texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();File.WriteAllBytes("Temp/ProgressTrackerPreview/"+name+".png",texture.EncodeToPNG());}
            finally{Object.DestroyImmediate(texture);}
        }
    }
}
