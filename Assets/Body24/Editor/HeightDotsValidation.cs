using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class HeightDotsValidation
    {
        public static void Run()
        {
            var scene=EditorSceneManager.NewPreviewScene(); var root=new GameObject("Dots preview");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
            RenderTexture target=null; Texture2D first=null,second=null; var previous=RenderTexture.active;
            try
            {
                var cameraObject=new GameObject("Camera",typeof(Camera)); cameraObject.transform.SetParent(root.transform);
                var camera=cameraObject.GetComponent<Camera>(); camera.scene=scene; camera.enabled=false; camera.orthographic=true;
                camera.orthographicSize=.075f; camera.transform.position=new Vector3(0,.06f,-1); camera.farClipPlane=2;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.012f,.02f,.03f,1);
                target=new RenderTexture(256,768,24); target.Create(); camera.targetTexture=target;
                var go=new GameObject("Vertical dotted line",typeof(LineRenderer)); go.transform.SetParent(root.transform);
                var line=go.GetComponent<LineRenderer>(); line.useWorldSpace=true; line.positionCount=2;
                line.startWidth=line.endWidth=.004f; line.alignment=LineAlignment.View;
                line.sharedMaterial=Resources.Load<Material>("Body24HeightDots");
                line.SetPosition(0,Vector3.zero); line.SetPosition(1,Vector3.up*.12f);
                camera.Render(); first=Read(target);
                File.WriteAllBytes("Assets/Body24/UIEffects/HeightHandlePreview.png",first.EncodeToPNG());
                // Move the geometry a third of one dot period. Interior dots should stay put.
                line.SetPosition(0,Vector3.up*.004f); line.SetPosition(1,Vector3.up*.124f);
                camera.Render(); second=Read(target);
                int visible=0, differences=0;
                Color background=first.GetPixel(0,0);
                for(int y=180;y<590;y++)
                {
                    Color a=first.GetPixel(128,y), b=second.GetPixel(128,y);
                    if(Mathf.Abs(a.g-background.g)>.1f) visible++;
                    if(Mathf.Abs(a.g-b.g)>.015f) differences++;
                }
                if(visible<40 || differences>4) throw new Exception("World-space dots are missing or move when the base moves: visible="+visible+", differences="+differences);
                File.WriteAllText("Assets/Body24/Reports/HeightDots.txt","PASS: GPU-rendered dots remain static as the line base moves; "+visible+" lit center pixels, "+differences+" differing interior pixels.");
                Debug.Log("World-space height dots GPU validation passed.");
            }
            finally
            {
                RenderTexture.active=previous; UnityEngine.Object.DestroyImmediate(root);
                if(target) {target.Release();UnityEngine.Object.DestroyImmediate(target);} if(first) UnityEngine.Object.DestroyImmediate(first); if(second) UnityEngine.Object.DestroyImmediate(second);
                EditorSceneManager.ClosePreviewScene(scene);
            }
            AssetDatabase.Refresh();
        }
        static Texture2D Read(RenderTexture target)
        {
            RenderTexture.active=target; var texture=new Texture2D(256,768,TextureFormat.RGBA32,false);
            texture.ReadPixels(new Rect(0,0,256,768),0,0); texture.Apply(); return texture;
        }
    }
}
