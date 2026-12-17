using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Body24.Editor
{
    public static class TutorialStartValidation
    {
        static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        static readonly List<string> checks=new List<string>();
        static Body24App app;static bool hadSeen;static int savedSeen;
        static void Enter(AppState state)=>typeof(Body24App).GetMethod("Enter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,new object[]{state});
        static void Check(bool pass,string name){if(!pass)throw new Exception(name);checks.Add("PASS: "+name);}
        static IEnumerator Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
        static HandSample Sample(Vector3 p)=>new HandSample{valid=true,palm=p,tip=p};
        public static void StartLive()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play Mode.");
            app=UnityEngine.Object.FindAnyObjectByType<Body24App>();hadSeen=PlayerPrefs.HasKey("BODY24.TutorialSeen");savedSeen=PlayerPrefs.GetInt("BODY24.TutorialSeen");
            stack.Clear();checks.Clear();stack.Push(Run());EditorApplication.update+=Step;
        }
        static void Step()
        {
            try
            {
                if(!EditorApplication.isPlaying)throw new Exception("Play Mode stopped early");
                if(stack.Count==0){Finish(true);return;}
                var item=stack.Peek();if(!item.MoveNext())stack.Pop();else if(item.Current is IEnumerator nested)stack.Push(nested);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch(Exception e){checks.Add("FAIL: "+e);Finish(false);}
        }
        static void Finish(bool success)
        {
            EditorApplication.update-=Step;app.StopAllCoroutines();app.input.useInjectedInput=false;
            if(hadSeen)PlayerPrefs.SetInt("BODY24.TutorialSeen",savedSeen);else PlayerPrefs.DeleteKey("BODY24.TutorialSeen");PlayerPrefs.Save();
            File.WriteAllText("Assets/Body24/Reports/TutorialStart.txt",(success?"PASS":"FAILED")+"\n"+string.Join("\n",checks));Debug.Log("Tutorial startup validation "+(success?"PASS":"FAILED"));
        }
        static IEnumerator Run()
        {
            Application.runInBackground=true;app.input.Inject(default,default,true);
            app.input.head.transform.position=app.frame.TransformPoint(new Vector3(0,.65f,.1f));
            Enter(AppState.Placement);Enter(AppState.Menu);
            app.uiLayout.tutorialButton.action(false);yield return Wait(.08f);
            Check(app.State==AppState.PlankStart && app.ShowHandPlacements && app.guides.leftLane.gameObject.activeInHierarchy && app.guides.rightLane.gameObject.activeInHierarchy,"Menu tutorial shows both placement guides instead of only Cancel");
            app.actions[7].action(false);yield return Wait(.08f);
            Check(app.State==AppState.Menu && !app.guides.leftLane.gameObject.activeSelf && !app.guides.rightLane.gameObject.activeSelf,"Cancel returns to the menu with lanes hidden");
            foreach(var origin in new[]{AppState.TutorialOffer,AppState.Menu})
            {
                app.input.Inject(default,default,true);Enter(origin);(origin==AppState.TutorialOffer ? app.actions[0] : app.uiLayout.tutorialButton).action(false);
                yield return Wait(.08f);
                Check(app.State==AppState.PlankStart && app.guides.leftLane.gameObject.activeInHierarchy && app.guides.rightLane.gameObject.activeInHierarchy,"Visible tutorial hand placement from "+origin);
                float z=PlayzoneView.LaneCenterDepth(app.StandingHeight);
                app.input.Inject(Sample(app.frame.TransformPoint(new Vector3(-app.LaneHalfWidth,.04f,z))),Sample(app.frame.TransformPoint(new Vector3(app.LaneHalfWidth,.04f,z))),true);
                yield return Wait(.3f);
                Check(app.countdown.gameObject.activeInHierarchy && app.countdown.text!="","Tutorial countdown becomes visible on correct placement from "+origin);
                yield return Wait(4f);
                Check(app.State==AppState.Tutorial1,"Countdown enters tutorial gameplay from "+origin);
                int visible=0;foreach(var card in app.cards)if(card.gameObject.activeInHierarchy)visible++;
                Check(visible==4 && app.instruction.gameObject.activeInHierarchy && app.instruction.text.Length>0,"Four number cards and tutorial instruction are visible from "+origin);
                Check(!app.guides.leftLane.gameObject.activeSelf && !app.guides.rightLane.gameObject.activeSelf,"Placement guides hide after tutorial starts from "+origin);
            }
            yield return Guidance();
        }
        static IEnumerator Guidance()
        {
            var cue=app.tutorialGuidance;
            float leftSize=cue.leftHandSource.main.startSize.constantMax,rightSize=cue.rightHandSource.main.startSize.constantMax;
            yield return Wait(.08f);
            Check(cue && cue.CurrentTarget==app.cards[0] && app.cards[0].jelly.TutorialCue && !app.cards[0].jelly.Selected,"Tutorial cues the first 3 without selecting it");
            Check(cue.ActiveSide==0 && cue.ActiveParticle && cue.ActiveParticle.isPlaying && cue.ActiveParticle!=cue.leftHandSource,"Left-side number uses a playing copy of the left lane particles");
            Vector3 centre=app.cards[0].surface.TransformPoint(app.cards[0].surface.rect.center)-app.cards[0].surface.forward*cue.surfaceLift;
            Check(Vector3.Distance(cue.ActiveParticle.transform.position,centre)<.0001f,"Hand cue is centered just above the button face");
            float diameter=cue.ActiveParticle.main.startSize.constantMax*Mathf.Abs(cue.ActiveParticle.transform.lossyScale.x);
            float height=app.cards[0].surface.rect.height*Mathf.Abs(app.cards[0].surface.lossyScale.y);
            Check(Mathf.Abs(diameter-height*cue.frameCoverage)<.001f,"Hand cue scales to fit inside the button frame");
            app.cards[0].action(false);yield return Wait(.08f);
            Check(cue.CurrentTarget==app.operators[0] && cue.ActiveSide==0 && !app.cards[0].jelly.TutorialCue && app.operators[0].jelly.TutorialCue,"Cue advances from 3 to the left-side plus operator and clears the old cue");
            app.operators[0].action(false);yield return Wait(.08f);
            Check(cue.CurrentTarget==app.cards[1] && cue.ActiveSide==1 && cue.ActiveParticle!=cue.rightHandSource && cue.ActiveParticle.isPlaying,"Cue advances to right-side 5 and uses the right lane particle copy");
            app.cards[1].action(false);
            Check(app.TutorialTarget==null,"Guidance has no target during the merge animation");
            yield return Wait(app.config.mergeSeconds+.15f);
            Check(cue.CurrentTarget==app.cards[2] && cue.ActiveSide==0,"After the merge the cue moves to the required left-side 6");
            Enter(AppState.Tutorial2);yield return Wait(.08f);
            Check(!cue.CurrentTarget && !cue.ActiveParticle,"Free-solve tutorial does not force a particular button");
            Enter(AppState.Menu);yield return Wait(.08f);
            Check(!app.cards[2].jelly.TutorialCue && !cue.CurrentTarget,"Leaving the tutorial clears the glow and particle cue");
            Check(cue.leftHandSource.main.startSize.constantMax==leftSize && cue.rightHandSource.main.startSize.constantMax==rightSize,"Original lane particle size is unchanged");
        }
    }
}
