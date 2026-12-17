using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Body24.Editor
{
    public static class Body24AudioValidation
    {
        static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        static readonly List<string> checks=new List<string>();
        static Body24App app;static Body24Audio audio;
        static bool hadReach;static float savedReach;
        static void Call(string name,params object[] args)=>typeof(Body24App).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(app,args);
        static void Check(bool pass,string name){if(!pass)throw new Exception(name);checks.Add("PASS: "+name);}
        static IEnumerator Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
        static HandSample Sample(Vector3 p)=>new HandSample{valid=true,palm=p,tip=p};
        public static void StartLive()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Use Play Mode.");
            app=UnityEngine.Object.FindAnyObjectByType<Body24App>();audio=app.audioFeedback;
            hadReach=PlayerPrefs.HasKey(Body24App.OperatorAdjustmentPreference);savedReach=PlayerPrefs.GetFloat(Body24App.OperatorAdjustmentPreference);
            stack.Clear();checks.Clear();stack.Push(Run());EditorApplication.update+=Step;
        }
        static void Step()
        {
            try
            {
                if(!EditorApplication.isPlaying)throw new Exception("Play Mode ended early");
                if(stack.Count==0){Finish(true);return;}
                var item=stack.Peek();if(!item.MoveNext())stack.Pop();else if(item.Current is IEnumerator nested)stack.Push(nested);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch(Exception e){checks.Add("FAIL: "+e);Finish(false);}
        }
        static void Finish(bool success)
        {
            EditorApplication.update-=Step;app.StopAllCoroutines();audio.EndFill();audio.EndAdjustment();app.input.useInjectedInput=false;
            if(hadReach)PlayerPrefs.SetFloat(Body24App.OperatorAdjustmentPreference,savedReach);else PlayerPrefs.DeleteKey(Body24App.OperatorAdjustmentPreference);PlayerPrefs.Save();
            Directory.CreateDirectory("Assets/Body24/Reports");File.WriteAllText("Assets/Body24/Reports/Audio.txt",(success?"PASS":"FAILED")+"\n"+string.Join("\n",checks));
            Debug.Log("BODY24 audio validation "+(success?"PASS":"FAILED"));
        }
        static IEnumerator Run()
        {
            Application.runInBackground=true;app.input.Inject(default,default,true);
            Check(audio && audio.fillEnter && audio.fillProgress && audio.selected && audio.backResetSkip && audio.combine && audio.created24 && audio.calibrationFinished && audio.countdown && audio.adjustPinch && audio.adjustTick,"All ten named SFX are assigned");
            Check(audio.menuMusic.Length==3 && audio.classicMusic.Length==2,"All five music tracks are assigned");
            Call("Enter",AppState.Menu);yield return Wait(.1f);
            Check(!audio.ClassicMusicActive,"Menu uses menu music");
            // Actual contact engine: start a hold, leave early, then restart from zero.
            app.contact.Cancel(false);var p=app.uiLayout.playButton.hitVolume.transform.TransformPoint(app.uiLayout.playButton.hitVolume.center);
            app.input.Inject(Sample(p),default,true);Physics.SyncTransforms();yield return Wait(.12f);
            Check(app.contact.Holding && audio.FillPlaying,"Touching a hold button starts the fill sounds");
            app.input.Inject(default,default,true);yield return Wait(.06f);
            Check(!app.contact.Holding && !audio.FillPlaying,"Leaving before confirmation stops both fill sounds");
            app.input.Inject(Sample(p),default,true);yield return Wait(.12f);
            Check(audio.FillPlaying && app.uiLayout.playButton.progress.fillAmount<.9f,"Re-entering starts fresh fill playback and progress");
            app.input.Inject(default,default,true);yield return Wait(.08f);
            app.reset.PressFeedback();Check(audio.LastSfx==audio.backResetSkip,"Reset selects the shared back/reset/skip SFX");
            app.cards[0].PressFeedback();Check(audio.LastSfx==audio.selected,"Number selection plays the selection SFX");
            Call("Enter",AppState.Settings);yield return Wait(.08f);
            var sliders=app.operatorAdjuster;Vector3 a=sliders.Endpoint(1,false),b=sliders.Endpoint(1,true);
            var hand=Sample((a+b)*.5f);hand.pinching=true;hand.pinchPosition=hand.palm;
            app.input.Inject(hand,default,true);yield return Wait(.08f);Check(sliders.IsDragging,"Width slider pinch is captured");
            int ticks=audio.AdjustmentTicks;hand.pinchPosition+=app.frame.right*.004f;app.input.Inject(hand,default,true);yield return Wait(.06f);
            Check(audio.AdjustmentTicks==ticks,"Less than 5 mm produces no tick");
            hand.pinchPosition+=app.frame.right*.007f;app.input.Inject(hand,default,true);yield return Wait(.06f);
            Check(audio.AdjustmentTicks==ticks+2 && audio.LastSfx==audio.adjustTick,"11 mm of width-slider drag produces two ticks");
            hand.pinching=false;app.input.Inject(hand,default,true);yield return Wait(.08f);
            var basePoint=app.heightAdjuster.HandleBase(0)+Vector3.up*.05f;
            hand=Sample(basePoint);hand.pinching=true;hand.pinchPosition=basePoint;app.input.Inject(hand,default,true);yield return Wait(.08f);
            Check(app.heightAdjuster.IsDragging,"Height slider pinch is captured");
            ticks=audio.AdjustmentTicks;hand.pinchPosition+=Vector3.up*.015f;app.input.Inject(hand,default,true);yield return Wait(.08f);
            Check(audio.AdjustmentTicks==ticks+3,"15 mm of height-slider drag produces three ticks");
            hand.pinching=false;app.input.Inject(hand,default,true);yield return Wait(.08f);
            app.input.head.transform.position=app.frame.TransformPoint(new Vector3(0,.65f,.1f));
            Call("Begin",AppState.Classic);yield return Wait(.1f);
            Check(app.State==AppState.PlankStart && !audio.ClassicMusicActive,"Choosing Classic keeps menu music during hand placement");
            float z=PlayzoneView.LaneCenterDepth(app.StandingHeight);
            app.input.Inject(Sample(app.frame.TransformPoint(new Vector3(-app.LaneHalfWidth,.04f,z))),Sample(app.frame.TransformPoint(new Vector3(app.LaneHalfWidth,.04f,z))),true);
            yield return Wait(1.2f);
            Check(app.State==AppState.PlankStart && !audio.ClassicMusicActive && audio.LastSfx==audio.countdown,"Countdown ticks sound while menu music continues");
            yield return Wait(3f);
            Check(app.State==AppState.Classic && audio.ClassicMusicActive,"Classic music begins only after the countdown ends");
            app.input.Inject(default,default,true);app.Puzzle.Load(new[]{3,5,6,2});Call("ShowPuzzle");Call("Number",0,false);Call("Operator",0,false);Call("Number",1,false);
            Check(audio.LastSfx==audio.combine,"A real number merge plays the combine clip");
            yield return Wait(app.config.mergeSeconds+.1f);Call("Number",2,false);Call("Operator",3,false);Call("Number",3,false);
            yield return Wait(app.config.mergeSeconds*2+.55f);
            Check(app.Puzzle.Solved && audio.LastSfx==audio.created24,"Automatic final merge to 24 plays the creation clip");
            app.StopAllCoroutines();Call("Enter",AppState.Menu);yield return Wait(.1f);app.StartPractice();yield return Wait(.1f);
            Check(app.State==AppState.Practice && !audio.ClassicMusicActive,"24-only mode keeps menu music");
            Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Length==1,"Exactly one active audio listener is present");
        }
    }
}
