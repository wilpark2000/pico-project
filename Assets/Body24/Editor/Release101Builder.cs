using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class Release101Builder
    {
        public const string ApkPath="Builds/Pico/Body24 1.0.1.apk";
        [MenuItem("BODY 24/PICO/Prepare 1.0.1 release")]
        public static void Prepare()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)throw new InvalidOperationException("Use Edit Mode with no build in progress.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {var scene=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(scene.isDirty)EditorSceneManager.SaveScene(scene);}
            string backup="Backups/BeforeRelease101/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            Material("Body24HeightGrip",new Color(.94f,.98f,1));Material("Body24HeightGripAccent",new Color(.35f,1,.73f));
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                File.Copy(path,Path.Combine(backup,Path.GetFileName(path)));
                var scene=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
                Undo.RecordObject(app.heightAdjuster,"Add visible height grips");app.heightAdjuster.Initialize(app);
                EditorUtility.SetDirty(app.heightAdjuster);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            Body24PicoSetup.Configure();
            PlayerSettings.bundleVersion="1.0.1";PlayerSettings.Android.bundleVersionCode=Mathf.Max(2,PlayerSettings.Android.bundleVersionCode);
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(PicoLayeredIconBuild.ResourcesPath+"/mipmap-xxxhdpi/ic_spatial_launcher.png");
            if(!icon)throw new BuildFailedException("Import the CLI-generated launcher icon first.");
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
            EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            Directory.CreateDirectory("Builds/Pico");EditorUserBuildSettings.SetBuildLocation(BuildTarget.Android,ApkPath);
            AssetDatabase.SaveAssets();
        }
        [MenuItem("BODY 24/PICO/Build 1.0.1 APK")]
        public static void Build()
        {
            if(PlayerSettings.bundleVersion!="1.0.1")throw new BuildFailedException("Prepare the 1.0.1 release first.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length!=1 || scenes[0]!=Body24Builder.ScenePath)throw new BuildFailedException("The native PICO scene must be the only enabled build scene.");
            EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=BuildTarget.Android,locationPathName=Path.GetFullPath(ApkPath),options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Body24 1.0.1 build failed: "+report.summary.result);
            File.WriteAllText("Builds/Pico/Body24 1.0.1-build.txt","Result: "+report.summary.result+"\nVersion: "+PlayerSettings.bundleVersion+"\nVersion code: "+PlayerSettings.Android.bundleVersionCode+"\nUnity build GUID: "+report.summary.guid+"\nSize: "+report.summary.totalSize+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\n");
        }
        static void Material(string name,Color color)
        {
            string path="Assets/Body24/Resources/"+name+".mat";if(AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path))return;
            var material=new UnityEngine.Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};material.SetColor("_BaseColor",color);AssetDatabase.CreateAsset(material,path);
        }
    }
}
