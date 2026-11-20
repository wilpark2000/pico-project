using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class UILayoutPreviewRenderer
    {
        public static void Render()
        {
            var app=Object.FindAnyObjectByType<Body24App>();
            var go=new GameObject("UI Layout Preview Camera",typeof(Camera));
            RenderTexture target=null;Texture2D texture=null;var previous=RenderTexture.active;
            try
            {
                var camera=go.GetComponent<Camera>();camera.enabled=false;camera.orthographic=false;
                camera.nearClipPlane=.01f;camera.farClipPlane=5;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.025f,.03f,1);
                target=new RenderTexture(1400,1000,24);target.Create();camera.targetTexture=target;
                foreach(var state in new[]{AppState.Settings,AppState.Menu,AppState.Calibration,AppState.Classic})
                {
                    UILayoutSetup.Show(app,state);
                    bool session=state==AppState.Classic;
                    camera.fieldOfView=session ? 95 : state==AppState.Calibration ? 70 : 80;
                    camera.transform.position=state==AppState.Calibration ? app.input.head.transform.position : app.frame.TransformPoint(new Vector3(0,session ? .65f : 1.7f,session ? .1f : 0));
                    camera.transform.rotation=app.frame.rotation*Quaternion.Euler(state==AppState.Calibration ? 0 : session ? 30 : 35,0,0);
                    Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                    texture=new Texture2D(1400,1000,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,1400,1000),0,0);texture.Apply();
                    File.WriteAllBytes("Assets/Body24/UIEffects/"+state+"LayoutPreview.png",texture.EncodeToPNG());Object.DestroyImmediate(texture);texture=null;
                }
            }
            finally
            {
                RenderTexture.active=previous;Object.DestroyImmediate(go);if(target) {target.Release();Object.DestroyImmediate(target);}if(texture) Object.DestroyImmediate(texture);
                UILayoutSetup.Show(app,AppState.Classic);EditorSceneManager.SaveScene(app.gameObject.scene);
            }
            AssetDatabase.Refresh();
        }
    }
}
