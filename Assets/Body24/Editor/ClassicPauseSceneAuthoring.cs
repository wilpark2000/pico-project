using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Body24.Editor
{
    public static class ClassicPauseSceneAuthoring
    {
        [MenuItem("BODY 24/UI/Expose Classic pause for editing")]
        public static void Expose()
        {
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();Materialize(app);
            UILayoutSetup.Paused();EditorSceneManager.SaveScene(app.gameObject.scene);
            Selection.activeGameObject=app.uiLayout.pauseZone.gameObject;
        }
        public static void MaterializeBothScenes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(s.isDirty)EditorSceneManager.SaveScene(s);}
            string backup="Backups/BeforeClassicPauseZone/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                if(!File.Exists(path))continue;File.Copy(path,backup+"/"+Path.GetFileName(path));
                var scene=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
                Materialize(app);UILayoutSetup.Paused();EditorSceneManager.SaveScene(scene);
            }
            var current=UnityEngine.Object.FindAnyObjectByType<Body24App>();AssetDatabase.SaveAssets();
            Selection.activeGameObject=current.uiLayout.pauseZone.gameObject;
        }
        static void Materialize(Body24App app)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            if(app.uiLayout.pauseZone)return;
            Undo.RecordObject(app.uiLayout,"Bind authored Classic pause zone");
            var root=new GameObject("Classic Pause Zone");root.transform.SetParent(app.frame,false);
            Undo.RegisterCreatedObjectUndo(root,"Create editable Classic pause zone");
            var zone=root.AddComponent<ClassicPauseZone>();app.uiLayout.pauseZone=zone;
            var particles=new GameObject("Head Zone Particle Ring",typeof(ParticleSystem));particles.transform.SetParent(root.transform,false);
            particles.transform.localPosition=new Vector3(0,.008f,0);particles.transform.localRotation=Quaternion.Euler(90,0,0);
            zone.ring=particles.GetComponent<ParticleSystem>();zone.ring.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=zone.ring.main;main.playOnAwake=false;main.loop=true;main.duration=2;
            main.startLifetime=1.1f;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.014f,.026f);
            main.startColor=new Color(app.config.mint.r,app.config.mint.g,app.config.mint.b,.7f);
            main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.maxParticles=512;main.useUnscaledTime=true;
            var emission=zone.ring.emission;emission.enabled=true;emission.rateOverTime=220;
            var shape=zone.ring.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=app.HeadSearchRadius;shape.radiusThickness=0;
            var color=zone.ring.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(.6f,.75f),new GradientAlphaKey(0,1)});
            color.color=gradient;
            var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=ParticleMaterial();
            renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            var flat=Canvas(root.transform,"Pause Floor UI",new Vector3(0,.012f,0),Quaternion.Euler(90,0,0));
            zone.timer=Text(app,flat,"Session Ends Countdown","15",new Vector2(0,0),new Vector2(240,160),90);
            zone.timer.color=app.config.mint;
            var message=Canvas(root.transform,"Return Message UI",new Vector3(0,.4f,0),Quaternion.identity);
            zone.returnMessage=Text(app,message,"Return To Playzone","Enter Back Into Playzone to Continue",Vector2.zero,new Vector2(1400,160),42);
            // Duplicate the existing authored OK artwork; calibration keeps its independent original.
            zone.endSessionUI=UnityEngine.Object.Instantiate(app.okPrompt,flat,false);zone.endSessionUI.name="OK To End Session";
            var originalScale=app.okPrompt.transform.lossyScale;var parentScale=flat.lossyScale;
            zone.endSessionUI.transform.localScale=new Vector3(originalScale.x/parentScale.x,originalScale.y/parentScale.y,originalScale.z/parentScale.z);
            zone.endSessionUI.transform.localRotation=Quaternion.identity;
            zone.endSessionUI.transform.localPosition=new Vector3(0,-(app.HeadSearchRadius+.18f)*1000,0);
            zone.endSessionUI.SetActive(true);
            var imagePath=AnimationUtility.CalculateTransformPath(app.okProgress.transform,app.okPrompt.transform);
            zone.okProgress=zone.endSessionUI.transform.Find(imagePath).GetComponent<UnityEngine.UI.Image>();zone.okProgress.fillAmount=0;
            var badgePath=AnimationUtility.CalculateTransformPath(app.uiLayout.endSessionBadge.transform,app.okPrompt.transform);
            zone.endSessionUI.transform.Find(badgePath).gameObject.SetActive(true);
            EditorUtility.SetDirty(app.uiLayout);EditorUtility.SetDirty(zone);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
        static Transform Canvas(Transform parent,string name,Vector3 position,Quaternion rotation)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.Canvas));go.transform.SetParent(parent,false);
            go.GetComponent<UnityEngine.Canvas>().renderMode=RenderMode.WorldSpace;
            go.transform.localPosition=position;go.transform.localRotation=rotation;go.transform.localScale=Vector3.one*.001f;
            go.GetComponent<RectTransform>().sizeDelta=new Vector2(1600,1600);return go.transform;
        }
        static TMP_Text Text(Body24App app,Transform parent,string name,string content,Vector2 position,Vector2 size,float fontSize)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
            var text=go.GetComponent<TextMeshProUGUI>();text.font=app.title.font;text.fontSize=fontSize;text.text=content;
            text.alignment=TextAlignmentOptions.Center;text.color=Color.white;text.raycastTarget=false;
            text.rectTransform.sizeDelta=size;text.rectTransform.anchoredPosition=position;return text;
        }
        static Material ParticleMaterial()
        {
            const string path="Assets/Body24/UIEffects/Pause Ring Particles.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material)return material;
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Pause Ring Soft Dot",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[32*32];for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {float r=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))/16;pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r*r),2));}
            texture.SetPixels(pixels);texture.Apply();AssetDatabase.CreateAsset(texture,"Assets/Body24/UIEffects/Pause Ring Soft Dot.asset");
            material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="Pause Ring Particles"};
            material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_ZWrite",0);
            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=3000;
            AssetDatabase.CreateAsset(material,path);return material;
        }
    }
}
