using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Body24.Editor
{
    public static class Body24AudioSetup
    {
        const string Root="Assets/Body24/Audio/";
        static AudioClip Clip(string name)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+name);
            if(!clip) throw new System.IO.FileNotFoundException("Missing BODY24 audio: "+name);
            return clip;
        }
        [MenuItem("BODY 24/Audio/Assign named audio clips")]
        public static void Configure()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Use Edit Mode.");
            var app=Object.FindAnyObjectByType<Body24App>();
            if(!app) throw new System.InvalidOperationException("Open the BODY24 scene.");
            Directory.CreateDirectory("Backups/BeforeAudioSetup");
            File.Copy(app.gameObject.scene.path,"Backups/BeforeAudioSetup/"+Path.GetFileNameWithoutExtension(app.gameObject.scene.path)+"-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity");
            Undo.RecordObject(app,"Assign BODY24 audio");
            var audio=app.GetComponent<Body24Audio>();if(!audio) audio=Undo.AddComponent<Body24Audio>(app.gameObject);
            Undo.RecordObject(audio,"Assign named audio clips");app.audioFeedback=audio;audio.app=app;
            audio.fillEnter=Clip("Fill Buttton On Enter Play SFX.mp3");
            audio.fillProgress=Clip("Fill button filling sound play from start SFX.wav");
            audio.selected=Clip("UI Button Selected SFX.mp3");
            audio.backResetSkip=Clip("UI Back Button-NumbersReset-Skip Buttons SFX.mp3");
            audio.combine=Clip("Numbers combine SFX.mp3");audio.created24=Clip("24 Created SFX.mp3");
            audio.calibrationFinished=Clip("Hands Calibration Finished SFX].mp3");
            audio.countdown=Clip("Countdown SFX.wav");audio.adjustPinch=Clip("Height adjuster pinched SFX.mp3");audio.adjustTick=Clip("Height adjuster tick SFX.wav");
            audio.menuMusic=new[]{Clip("Music/Menu Music 1.mp3"),Clip("Music/Menu Music 2.mp3"),Clip("Music/Menu Music 3.mp3")};
            audio.classicMusic=new[]{Clip("Music/Classic Mode Start Music.mp3"),Clip("Music/Classic Mode Start Music 2.mp3")};
            foreach(var clip in audio.menuMusic) Stream(clip);
            foreach(var clip in audio.classicMusic) Stream(clip);
            EditorUtility.SetDirty(app);EditorUtility.SetDirty(audio);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
            EditorSceneManager.SaveScene(app.gameObject.scene);AssetDatabase.SaveAssets();Selection.activeObject=audio;
            Debug.Log("Assigned all 10 SFX and 5 music tracks without changing UI layout.");
        }
        static void Stream(AudioClip clip)
        {
            var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            var settings=importer.defaultSampleSettings;
            if(settings.loadType==AudioClipLoadType.Streaming) return;
            settings.loadType=AudioClipLoadType.Streaming;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
        }
    }
}
