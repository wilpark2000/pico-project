using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace Body24.Editor
{
    public static class PresentationValidation
    {
        static readonly List<string> checks=new List<string>();
        static readonly Stack<IEnumerator> routines=new Stack<IEnumerator>();
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        const string Report="Assets/Body24/Reports/Presentation.txt";
        static Body24App app;
        static bool running;
        static void Check(bool ok,string message) { if(!ok) throw new Exception("FAIL: "+message); checks.Add("PASS: "+message); }
        static void Call(object owner,string method,params object[] args) => owner.GetType().GetMethod(method,Private).Invoke(owner,args);
        static HandSample Sample(Vector3 p) => new HandSample {valid=true,palm=p,tip=p};
        static Vector3 Lane(int i) => app.frame.TransformPoint(new Vector3(i==0 ? -app.LaneHalfWidth : app.LaneHalfWidth,.04f,PlayzoneView.LaneCenterDepth(app.StandingHeight)));
        static void Support() => app.input.Inject(Sample(Lane(0)),Sample(Lane(1)),true);
        static IEnumerator Wait(float seconds) { double end=EditorApplication.timeSinceStartup+seconds; while(EditorApplication.timeSinceStartup<end) yield return null; }
        public static void RunRules()
        {
            var clock=new HoldTimeRewards();
            if(clock.Tick(true,29.5f)!=0 || clock.Tick(false,10)!=0 || clock.Tick(true,.5f)!=1 || clock.Tick(true,60)!=2)
                throw new Exception("Hold reward thresholds or inactive-time exclusion failed.");
            clock.Reset(); if(clock.Seconds!=0) throw new Exception("Hold clock reset failed.");
            var drag=new PinchHeightDrag(); drag.Begin(.08f,.02f);
            if(Math.Abs(drag.OffsetAt(.17f)-.05f)>.00001f || Math.Abs(drag.OffsetAt(-.01f)+.01f)>.00001f)
                throw new Exception("Pinch height must move the playzone exactly one third in both directions.");
            foreach(string path in new[]{"UIJellyButton","WorldHeightDots"})
            {
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Body24/UIEffects/"+path+".shader");
                if(!shader || ShaderUtil.ShaderHasError(shader) || !shader.isSupported) throw new Exception("Shader error: "+path);
            }
            Debug.Log("Hold reward thresholds, inactive-time exclusion, signed 3:1 pinch movement and shaders passed.");
        }
        [MenuItem("BODY 24/Validate jelly, scores and height handles (Play Mode)")]
        public static void StartLive()
        {
            if(!EditorApplication.isPlaying || running) throw new InvalidOperationException("Enter Play Mode and run once.");
            app=UnityEngine.Object.FindAnyObjectByType<Body24App>(); checks.Clear(); routines.Clear(); routines.Push(Run()); running=true;
            if(File.Exists(Report)) File.Delete(Report);
            EditorApplication.update+=Step;
        }
        static void Step()
        {
            try
            {
                if(!EditorApplication.isPlaying) throw new Exception("Play Mode ended early.");
                if(routines.Count==0) { Finish(true); return; }
                var current=routines.Peek();
                if(!current.MoveNext()) routines.Pop(); else if(current.Current is IEnumerator child) routines.Push(child);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch(Exception e) { checks.Add(e.ToString()); Finish(false); }
        }
        static void Finish(bool ok)
        {
            EditorApplication.update-=Step; running=false; routines.Clear();
            if(app) { app.StopAllCoroutines(); app.input.useInjectedInput=false; }
            File.WriteAllText(Report,(ok ? "PASS" : "FAILED")+" — "+checks.Count+" checks\n"+string.Join("\n",checks));
            Debug.Log("Presentation live validation: "+(ok ? "PASS" : "FAILED"));
        }
        static IEnumerator Run()
        {
            Application.runInBackground=true;
            app.guides.gameObject.SetActive(true);
            app.input.head.transform.SetPositionAndRotation(app.frame.TransformPoint(new Vector3(0,.65f,.1f)),app.frame.rotation*Quaternion.Euler(62,0,0));
            Call(app,"Enter",AppState.Menu);
            Check(app.uiLayout.playButton.jelly && app.uiLayout.playButton.jelly.color==app.config.ink,"Menus use the same jelly face color as Classic");
            Check(app.contact.targets.All(t=>t.jelly),"Every interactable in the floor game has the reusable jelly surface");
            Check(app.skip.surface.sizeDelta==app.reset.surface.sizeDelta && app.skip.activateOnPress && app.reset.activateOnPress,"Skip matches Reset size and both activate instantly");
            Check(app.skip.jelly.color.r>app.skip.jelly.color.g*2,"Skip uses its red style");
            Call(app,"Begin",AppState.Classic); Support(); yield return Wait(4.3f);
            Check(app.State==AppState.Classic && app.skip.gameObject.activeInHierarchy,"Skip is visible in Classic");
            Canvas.ForceUpdateCanvases();
            Check(app.cards[0].jelly.canvasRenderer.GetMesh().vertexCount==4,"Each jelly surface uses only four vertices");
            var hitSize=app.cards[0].hitVolume.size; app.cards[0].Fill(.7f);
            Check(app.cards[0].jelly.Hold==.7f && app.cards[0].hitVolume.size==hitSize,"Hold glow state changes without deforming the hit collider");
            app.cards[0].Fill(0);
            var before=(int[])app.Puzzle.Original.Clone();
            app.input.Inject(Sample(app.skip.transform.position+Vector3.up*.01f),Sample(Lane(1)),true);
            yield return Wait(.12f);
            Check(app.TotalScore==-50 && app.SolvedCount==0 && !before.SequenceEqual(app.Puzzle.Original),"One instant Skip deals a new set and deducts the full 50 points");
            yield return Wait(.2f); Check(app.TotalScore==-50,"Holding contact on Skip cannot charge twice");
            Support();
            var clock=(HoldTimeRewards)typeof(Body24App).GetField("holdTimeRewards",Private).GetValue(app);
            clock.Reset(); clock.Tick(true,29.8f); yield return Wait(.28f);
            Check(app.TotalScore==-20,"Thirty active seconds awards exactly 30 points without a solve");
            var popup=FindText("Hold Time Points"); var caption=FindText("Hold Time Caption");
            Check(popup && popup.text=="+30 pts" && caption && caption.text=="hold time points","Hold reward shows the requested number and caption");
            Vector3 captionStart=caption.transform.localPosition; Vector3 numberStart=popup.transform.localPosition;
            yield return Wait(2.15f);
            Check(popup && Vector3.Distance(popup.transform.localPosition,numberStart)<.1f && caption.alpha>.99f,"Hold reward remains in place before 2.5 seconds");
            yield return Wait(.4f);
            Check(popup && Vector3.Distance(popup.transform.localPosition,numberStart)>1 && caption.alpha<.99f && Vector3.Distance(caption.transform.localPosition,captionStart)<.1f,"After 2.5 seconds the number flies while the stationary caption fades");
            yield return Wait(1.1f);
            Check(!popup && !caption && app.scoreFeedback.DisplayedScore==app.TotalScore,"Independent popup flights settle to the authoritative total");

            var adjuster=app.heightAdjuster; adjuster.Layout();
            Vector3 leftBase=adjuster.HandleBase(0), rightBase=adjuster.HandleBase(1);
            Check(Mathf.Abs(Vector3.Distance(adjuster.lines[0].GetPosition(0),adjuster.lines[0].GetPosition(1))-.12f)<.00001f,"Each vertical handle is exactly 0.12 m high");
            Check(Mathf.Abs(app.frame.InverseTransformPoint(leftBase).z-app.StandingHeight*.75f)<.00001f && Mathf.Abs(app.frame.InverseTransformPoint(leftBase).x+.57f)<.0001f,"Handles sit on the playzone edges one quarter down from the top");
            var hand=Sample(leftBase+Vector3.up*.06f); hand.pinching=true; hand.pinchPosition=hand.palm;
            app.input.Inject(hand,Sample(Lane(1)),true); yield return Wait(.12f);
            Check(adjuster.IsDragging && adjuster.CapturedHand==0 && adjuster.marker.gameObject.activeSelf,"Pinching the middle of a handle captures the hand and shows the marker");
            float initialOffset=app.PlayzoneVerticalOffset;
            hand.pinchPosition+=new Vector3(.15f,.09f,.08f); app.input.Inject(hand,Sample(Lane(1)),true); yield return Wait(.12f);
            Check(adjuster.IsDragging && Mathf.Abs(app.PlayzoneVerticalOffset-initialOffset-.03f)<.0001f,"Leaving the line while pinching keeps capture and applies 1/3 upward movement");
            Check(Mathf.Abs(adjuster.marker.position.x-leftBase.x)<.0001f && Mathf.Abs(adjuster.marker.position.z-leftBase.z)<.0001f && Mathf.Abs(adjuster.marker.position.y-hand.pinchPosition.y)<.0001f,"Pinch marker follows vertical motion while remaining on the line axis");
            Check(Mathf.Abs(adjuster.lines[1].GetPosition(0).y-rightBase.y-.03f)<.0001f && Mathf.Abs(adjuster.marker.lossyScale.x*.5f-.006f)<.0001f,"Both handle bases follow the zone and the marker reaches 0.006 m radius");
            hand.pinching=false; app.input.Inject(hand,Sample(Lane(1)),true); yield return Wait(.1f);
            Check(!adjuster.IsDragging && !adjuster.marker.gameObject.activeSelf,"Releasing the pinch releases and hides the marker");
            var right=Sample(adjuster.HandleBase(1)+Vector3.up*.12f); right.pinching=true; right.pinchPosition=right.palm;
            app.input.Inject(Sample(Lane(0)),right,true); yield return Wait(.12f);
            Check(adjuster.IsDragging && adjuster.CapturedHand==1,"The top end of the right handle is pinchable too");
            right.pinchPosition-=Vector3.up*.09f; app.input.Inject(Sample(Lane(0)),right,true); yield return Wait(.12f);
            Check(Mathf.Abs(app.PlayzoneVerticalOffset-initialOffset)<.0001f && app.State==AppState.Classic,"Downward motion has the same 3:1 ratio and height changes do not falsely pause the game");
            right.pinching=false; app.input.Inject(Sample(Lane(0)),right,true); yield return Wait(.1f);

            app.input.Inject(default,default,true); app.StartPractice(); yield return Wait(.1f);
            Check(!app.skip.gameObject.activeInHierarchy && !adjuster.lines[0].gameObject.activeInHierarchy,"Classic controls and height handles are hidden in 24-only mode");
            var practice=app.GetComponent<Practice24Mode>();
            var cards=(HoldTarget[])typeof(Practice24Mode).GetField("cards",Private).GetValue(practice);
            Vector3 target=cards[0].transform.position;
            app.input.Inject(Sample(target),default,true); yield return Wait(.1f);
            float pulse=cards[0].jelly.PulseTime;
            Check(pulse>0 && cards[0].jelly.Hold==0,"First 24-only contact triggers the quick jiggle without a hold");
            yield return Wait(.2f); Check(cards[0].jelly.PulseTime==pulse,"Remaining on a 24-only button does not retrigger its jiggle");
            app.input.Inject(default,default,true); yield return Wait(.1f);
            app.input.Inject(Sample(cards[0].transform.position),default,true); yield return Wait(.1f);
            Check(cards[0].jelly.PulseTime>pulse,"A new 24-only contact retriggers the jiggle");
            app.ExitPractice();
        }
        static TMP_Text FindText(string name)
            => UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).FirstOrDefault(t=>t.name==name);
    }
}
