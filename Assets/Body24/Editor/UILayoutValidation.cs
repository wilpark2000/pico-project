using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Body24.Editor
{
    public static class UILayoutValidation
    {
        static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        static readonly List<string> checks=new List<string>();
        static Body24App app;static bool running,hadReach;static float savedReach;
        const string Report="Assets/Body24/Reports/UILayout.txt";
        static void Check(bool ok,string message) {if(!ok) throw new Exception("FAIL: "+message);checks.Add("PASS: "+message);}
        static void Call(string name,params object[] args)=>typeof(Body24App).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,args);
        static IEnumerator Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
        static HandSample Sample(Vector3 p)=>new HandSample{valid=true,palm=p,tip=p};
        static void Inject(HandSample left)=>app.input.Inject(left,default,true);
        public static void StartLive()
        {
            if(!EditorApplication.isPlaying || running)throw new InvalidOperationException("Enter Play Mode and run once.");
            app=UnityEngine.Object.FindAnyObjectByType<Body24App>();hadReach=PlayerPrefs.HasKey(Body24App.OperatorAdjustmentPreference);savedReach=PlayerPrefs.GetFloat(Body24App.OperatorAdjustmentPreference);
            checks.Clear();stack.Clear();stack.Push(Run());running=true;if(File.Exists(Report))File.Delete(Report);EditorApplication.update+=Step;
        }
        static void Step()
        {
            try
            {
                if(!EditorApplication.isPlaying)throw new Exception("Play Mode ended early.");
                if(stack.Count==0){Finish(true);return;}var item=stack.Peek();
                if(!item.MoveNext())stack.Pop();else if(item.Current is IEnumerator nested)stack.Push(nested);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch(Exception e){checks.Add(e.ToString());Finish(false);}
        }
        static void Finish(bool ok)
        {
            EditorApplication.update-=Step;running=false;stack.Clear();app.StopAllCoroutines();app.input.useInjectedInput=false;
            if(hadReach)PlayerPrefs.SetFloat(Body24App.OperatorAdjustmentPreference,savedReach);else PlayerPrefs.DeleteKey(Body24App.OperatorAdjustmentPreference);PlayerPrefs.Save();
            File.WriteAllText(Report,(ok?"PASS":"FAILED")+" — "+checks.Count+" checks\n"+string.Join("\n",checks));Debug.Log("UI layout validation "+(ok?"PASS":"FAILED"));
        }
        static IEnumerator Run()
        {
            Application.runInBackground=true;app.input.Inject(default,default,true);
            app.input.head.transform.SetPositionAndRotation(app.frame.TransformPoint(new Vector3(0,.65f,.1f)),app.frame.rotation*Quaternion.Euler(62,0,0));
            Call("Enter",AppState.Calibration);yield return Wait(.8f);
            Check(!app.instructionPanel.activeSelf && app.uiLayout.calibrationUI.activeSelf,"Calibration shows its own panel and hides the out-of-zone pause panel");
            Check(app.uiLayout.calibrationUI.GetComponent<SnapInstructionPanel>().enabled && !app.uiLayout.calibrationUI.transform.parent && Mathf.Abs(app.uiLayout.calibrationUI.transform.position.y-app.input.head.transform.position.y)<.02f,"Calibration remains floating in front of the player at eye height");
            var hud=app.title.transform.parent;
            Check(Mathf.Abs(Mathf.DeltaAngle(hud.localEulerAngles.x,-70))<.01f && Vector3.Distance(hud.localScale,Vector3.one*.81144f)<.0001f,"Original session UI slant and scale are preserved");
            Check(Vector3.Distance(app.frame.InverseTransformPoint(hud.position),new Vector3(0,0,app.StandingHeight))<.001f,"Session UI pivot remains on the upper playzone edge");
            foreach(var root in app.gameObject.scene.GetRootGameObjects())
                Check(root.name!="24 Practice" || !root.activeInHierarchy,"Authored 24-only screen stays hidden at startup");
            Call("Enter",AppState.Placement);yield return Wait(.08f);
            Check(app.okPrompt.activeInHierarchy && !app.uiLayout.endSessionBadge.activeInHierarchy,"Placement shows the OK sign without a pause-only End session label");
            var ok=Sample(app.input.head.transform.position);ok.ok=true;Inject(ok);yield return Wait(app.config.holdSeconds+.15f);
            Check(app.input.placed && (app.State==AppState.Menu || app.State==AppState.TutorialOffer),"Holding OK confirms the playzone and exits placement");
            app.input.Inject(default,default,true);
            Check(app.LaneHalfWidth>=.18f && app.LaneHalfWidth<=.22f,"Hand lane centers stay 36 to 44 cm apart");
            app.guides.gameObject.SetActive(true);
            foreach(var state in new[]{AppState.Menu,AppState.Modes,AppState.Settings})
            {
                Call("Enter",state);
                Check(!app.guides.leftLane.gameObject.activeSelf && !app.guides.rightLane.gameObject.activeSelf,"Hand placement lanes stay off in "+state);
            }
            Check(!app.footer.gameObject.activeSelf && app.footer.text=="","Hold/lift footer stays removed");
            Check(!app.actions[4].gameObject.activeSelf && !app.actions[5].gameObject.activeSelf,"Reach plus/minus buttons are replaced by pinch sliders");
            var back=app.uiLayout.settingsBackButton;
            Check(back.transform.localPosition.x<0 && back.transform.localPosition.y>0 && back.jelly.color.r>back.jelly.color.g*2,"Back is red in the upper-left corner");
            Check(app.uiLayout.maximumTitle.gameObject.activeInHierarchy && app.uiLayout.operatorTitle.gameObject.activeInHierarchy,"Settings has both requested section titles");
            var settingsButtons=new System.Collections.Generic.List<HoldTarget>(app.uiLayout.maximumNumberButtons);
            settingsButtons.Add(app.uiLayout.recalibrateButton);settingsButtons.Add(back);
            foreach(var button in settingsButtons)if(button.gameObject.activeSelf && button.caption)
                Check(button.caption.gameObject.activeSelf==(button==app.uiLayout.recalibrateButton),"Only Recalibrate retains a button caption: "+button.name);
            var sliders=app.operatorAdjuster;
            Check(sliders.previews[0].OutlineOnly && sliders.previews[0].color.a<1 && sliders.previews[1].OutlineOnly,"Both operator previews are translucent empty rounded outlines");
            float inner=app.NumberGridHalfWidth+app.OperatorHalfWidth+.08f;
            float outer=app.LaneHalfWidth+app.guides.LaneHalfThickness(1)+app.OperatorHalfWidth+.1f;
            Check(Mathf.Abs(app.frame.InverseTransformPoint(sliders.Endpoint(1,false)).x-inner)<.0001f && Mathf.Abs(app.frame.InverseTransformPoint(sliders.Endpoint(1,true)).x-outer)<.0001f,"Inner endpoint uses the number-grid edge; outer lane-based endpoint is unchanged");
            Check(app.MaximumOperatorReach-app.MinimumOperatorReach>.08f,"Adjustment lines have a useful span instead of the incorrect 2 cm span");
            app.SetOperatorReach(app.DefaultOperatorReach);
            Check(Mathf.Abs(app.OperatorReach-app.OperatorHalfWidth-app.LaneHalfWidth-app.guides.LaneHalfThickness(1)-.05f)<.0001f,"Default operators have a 5 cm edge gap outside the hand lanes");
            float middle=(app.MinimumOperatorReach+app.MaximumOperatorReach)*.5f;app.SetOperatorReach(middle);
            Vector3 a=sliders.Endpoint(1,false),b=sliders.Endpoint(1,true),zone=app.frame.position;
            var hand=Sample((a+b)*.5f);hand.pinching=true;hand.pinchPosition=hand.palm;Inject(hand);yield return Wait(.12f);
            Check(sliders.IsDragging,"Right horizontal slider captures a pinch along its full line");
            hand.pinchPosition+=app.frame.right*.015f;Inject(hand);yield return Wait(.12f);
            Check(Mathf.Abs(app.OperatorReach-middle-.005f)<.0001f,"Horizontal dragging applies one third of the pinch movement");
            Check(Mathf.Abs(Vector3.Dot(sliders.marker.position-hand.pinchPosition,app.frame.right))<.0001f,"Horizontal pinch marker follows the hand on its fixed axis independently of the 3:1 response");
            Check(app.frame.position==zone && sliders.Endpoint(1,false)==a && sliders.Endpoint(1,true)==b,"Operator adjustment leaves the playzone and slider endpoints fixed");
            hand.pinchPosition+=app.frame.right;Inject(hand);yield return Wait(.1f);
            Check(Mathf.Abs(app.OperatorReach-app.MaximumOperatorReach)<.0001f && sliders.IsDragging,"Dragging beyond the line keeps capture and clamps at its outer endpoint");
            hand.pinching=false;Inject(hand);yield return Wait(.1f);Check(!sliders.IsDragging && !sliders.marker.gameObject.activeSelf,"Releasing pinch hides the slider marker");
            app.SetOperatorReach(middle);a=sliders.Endpoint(0,false);b=sliders.Endpoint(0,true);
            hand=Sample((a+b)*.5f);hand.pinching=true;hand.pinchPosition=hand.palm;Inject(hand);yield return Wait(.1f);
            hand.pinchPosition+=app.frame.right*.015f;Inject(hand);yield return Wait(.1f);
            Check(Mathf.Abs(app.OperatorReach-middle+.005f)<.0001f,"Left slider mirrors the same one-third movement response");
            hand.pinching=false;Inject(hand);yield return Wait(.1f);
            Check(Resources.Load<Material>("Body24HeightDots").GetColor("_Color")==Color.white && app.heightAdjuster.labels[0].text=="Pinch to adjust\nheight","Height lines are white and have the two-line pinch label");
            foreach(var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
                Check(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid)).renderScale>=1.3f,"Render scale is at least 1.3: "+AssetDatabase.GUIDToAssetPath(guid));
            app.title.transform.parent.gameObject.SetActive(false);
            Call("Begin",AppState.Classic);app.input.Inject(default,default,true);yield return Wait(.1f);
            Check(app.guides.leftLane.gameObject.activeSelf && app.instruction.text=="" && app.countdown.text=="","Classic start shows lanes without a Place Your Hands message");
            var cancel=app.actions[7];var cancelPosition=app.frame.InverseTransformPoint(cancel.transform.position);cancel.label.ForceMeshUpdate();
            Check(Mathf.Abs(cancelPosition.x)<.001f && cancelPosition.z>app.StandingHeight-.3f,"Cancel is centered above the upper ends of the hand lanes");
            Check(cancel.surface.rect.width>=320 && cancel.label.textInfo.lineCount==1,"Cancel has a wide frame and its label stays on one line");
            float z=PlayzoneView.LaneCenterDepth(app.StandingHeight);
            app.input.Inject(Sample(app.frame.TransformPoint(new Vector3(-app.LaneHalfWidth,.04f,z))),Sample(app.frame.TransformPoint(new Vector3(app.LaneHalfWidth,.04f,z))),true);
            yield return Wait(4.3f);
            Check(app.State==AppState.Classic && !app.guides.leftLane.gameObject.activeSelf,"Lane guides turn off once the Classic countdown finishes");
            Check(app.title.transform.parent.gameObject.activeInHierarchy,"Gameplay restores a mistakenly disabled Game Session UI parent");
            var old=app.scoreLabel.rectTransform.anchoredPosition;float font=app.scoreLabel.fontSize;
            app.scoreLabel.rectTransform.anchoredPosition+=new Vector2(25,20);app.scoreLabel.fontSize=31;yield return Wait(.2f);
            Check(app.scoreLabel.rectTransform.anchoredPosition==old+new Vector2(25,20) && app.scoreLabel.fontSize==31,"Runtime preserves authored HUD child positions and font size");
            app.scoreLabel.rectTransform.anchoredPosition=old;app.scoreLabel.fontSize=font;
            app.Puzzle.Load(new[]{3,5,6,2});Call("ShowPuzzle");Call("Number",0,false);
            Check(app.cards[0].jelly.color==app.config.selectedFill,"Highlighted numbers have the green combination-style fill");
            Call("Operator",0,false);Call("Number",1,false);yield return Wait(app.config.mergeSeconds+.12f);Call("Number",2,false);
            Check(app.cards[0].jelly.color==app.config.combinedFill && app.cards[2].jelly.color==app.config.selectedFill,"Combined numbers become lavender when another green-highlighted number is selected");
            app.input.head.transform.position+=Vector3.up*.7f;app.input.Inject(default,default,true);yield return Wait(app.config.presenceGrace+.18f);
            Check(app.State==AppState.Paused && app.uiLayout.pauseZone.endSessionUI.activeInHierarchy && !app.instructionPanel.activeSelf,"Classic pause shows the anchored OK gesture and hides the head-following panel");
            Check(!app.actions[7].gameObject.activeSelf && app.actions[7].action==null,"Pause has no overlapping quit button");
            Check(!app.countdown.gameObject.activeInHierarchy && app.countdown.text=="","OK gesture has no visible countdown timer");
            var badge=(RectTransform)app.uiLayout.endSessionBadge.transform;var prompt=(RectTransform)app.okPrompt.transform;
            Check(badge.anchoredPosition.y+badge.rect.height*.5f < -prompt.rect.height*.5f,"Rounded End session label sits below the OK frame without overlap");
            ok=Sample(app.input.head.transform.position);ok.ok=true;Inject(ok);yield return Wait(app.config.holdSeconds+.15f);
            Check(app.State==AppState.Results,"Holding the pause OK gesture ends the session");
            var menu=app.uiLayout.resultsMenuButton;menu.label.ForceMeshUpdate();
            Check(menu.gameObject.activeInHierarchy && menu.label.text=="Menu" && menu.surface.rect.width>=320 && menu.label.textInfo.lineCount==1,"Results has a larger single-line Menu button");
            Check(Mathf.Abs(app.frame.InverseTransformPoint(menu.surface.position).x)<.001f && menu.surface.position.z>app.resultsLabel.transform.position.z,"Results Menu is centered above the session stats");
            var mode=app.GetComponent<Practice24Mode>();var originalPanel=mode.panel;
            var rects=mode.panel.GetComponentsInChildren<RectTransform>(true);var positions=new Vector3[rects.Length];var sizes=new Vector2[rects.Length];var rotations=new Quaternion[rects.Length];
            for(int i=1;i<rects.Length;i++){positions[i]=rects[i].localPosition;sizes[i]=rects[i].sizeDelta;rotations[i]=rects[i].localRotation;}
            app.StartPractice();yield return Wait(.08f);
            Check(mode.panel==originalPanel && mode.panel.activeInHierarchy,"24-only mode uses the authored scene hierarchy");
            bool preserved=true;for(int i=1;i<rects.Length;i++)preserved &= rects[i].localPosition==positions[i] && rects[i].sizeDelta==sizes[i] && rects[i].localRotation==rotations[i];
            Check(preserved,"24-only runtime preserves every authored child position, size and rotation");
            app.ExitPractice();yield return Wait(.08f);
            Check(!mode.panel.activeInHierarchy,"Returning to Menu hides the authored 24-only screen");
        }
    }
}
