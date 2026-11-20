using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Body24.Editor
{
    // Uses the authored scene and injected hands in Play Mode; no scene edits are saved.
    public static class CombineAndLaneValidation
    {
        static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        static readonly List<string> checks = new List<string>();
        static Body24App app;
        const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        const string Report = "Assets/Body24/Reports/CombineAndLanes.txt";
        static bool running;

        [MenuItem("BODY 24/Validate combines and lane particles (Play Mode)")]
        public static void StartLive()
        {
            if (!EditorApplication.isPlaying || running) throw new InvalidOperationException("Enter Play Mode and run once.");
            app = UnityEngine.Object.FindAnyObjectByType<Body24App>();
            if (!app) throw new InvalidOperationException("Open the BODY24 scene.");
            checks.Clear(); routines.Clear(); routines.Push(Run()); running = true;
            if (File.Exists(Report)) File.Delete(Report);
            EditorApplication.update += Step;
        }
        static void Step()
        {
            try
            {
                if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode ended before validation completed.");
                if (routines.Count == 0) { Finish(true); return; }
                var current = routines.Peek();
                if (!current.MoveNext()) routines.Pop();
                else if (current.Current is IEnumerator child) routines.Push(child);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch (Exception error) { checks.Add(error.ToString()); Finish(false); }
        }
        static void Finish(bool success)
        {
            EditorApplication.update -= Step; routines.Clear(); running = false;
            if (app) { app.StopAllCoroutines(); app.input.useInjectedInput = false; }
            Directory.CreateDirectory("Assets/Body24/Reports");
            File.WriteAllText(Report, (success ? "PASS" : "FAILED") + " — " + checks.Count + " checks\n" + string.Join("\n", checks));
            Debug.Log("Combine and lane validation: " + (success ? "PASS" : "FAILED"));
        }
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("FAIL: " + message);
            checks.Add("PASS: " + message);
        }
        static void Call(object owner, string name, params object[] args) => owner.GetType().GetMethod(name, PrivateInstance).Invoke(owner, args);
        static IEnumerator Wait(float seconds)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < end) yield return null;
        }
        static HandSample Sample(Vector3 p) => new HandSample { valid = true, palm = p, tip = p };
        static Vector3 Lane(int hand) => app.frame.TransformPoint(new Vector3(hand == 0 ? -app.LaneHalfWidth : app.LaneHalfWidth, .04f, PlayzoneView.LaneCenterDepth(app.StandingHeight)));
        static Vector3 Away(int hand) => Lane(hand) + app.frame.right * (hand == 0 ? -.7f : .7f);
        static void Hands(Vector3 left, Vector3 right, bool headValid = true) => app.input.Inject(Sample(left), Sample(right), headValid);
        static ParticleSystem Particles(int hand) => (hand == 0 ? app.guides.leftLane : app.guides.rightLane).GetComponentInChildren<ParticleSystem>(true);
        static UnityEngine.UI.Graphic Outline(int hand)
        {
            foreach (var graphic in (hand == 0 ? app.guides.leftLane : app.guides.rightLane).GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                if (graphic.name == "Hand Outlines") return graphic;
            throw new Exception("Hand Outlines not found");
        }
        static void Combine(int first, Operation operation, int second)
        {
            Call(app, "Number", first, false); Call(app, "Operator", (int)operation, false); Call(app, "Number", second, false);
        }
        static IEnumerator Run()
        {
            Application.runInBackground = true;
            app.guides.gameObject.SetActive(true);
            app.input.head.transform.SetPositionAndRotation(app.frame.TransformPoint(new Vector3(0,.65f,.1f)), app.frame.rotation * Quaternion.Euler(62,0,0));
            Call(app,"Begin",AppState.Classic);
            Hands(Away(0),Away(1)); yield return Wait(.15f);
            Check(Particles(0) && Particles(1), "Authored particles found on both lanes");
            Check(Particles(0).isPlaying && Particles(1).isPlaying, "Both unoccupied lanes play highlight particles");
            Hands(Away(0),Lane(0)); yield return Wait(.1f);
            Check(Particles(0).isPlaying, "Right hand does not dismiss the left-hand lane indicator");
            Hands(Lane(0),Away(1)); yield return Wait(.1f);
            Check(!Particles(0).isPlaying && Particles(0).particleCount == 0 && Particles(1).isPlaying, "Left hand clears only its own lane particles immediately");
            Hands(Away(0),Away(1)); yield return Wait(.1f);
            Check(Particles(0).isPlaying, "Taking the left hand out before start restarts particles");
            Outline(0).enabled = false; yield return Wait(.1f);
            Check(!Particles(0).isPlaying, "Disabling Hand Outlines stops that lane's particles");
            Outline(0).enabled = true; yield return Wait(.1f);
            Check(Particles(0).isPlaying, "Re-enabling Hand Outlines restarts unoccupied lane particles");
            Hands(Lane(0),Lane(1)); yield return Wait(.1f);
            Check(!Particles(0).isPlaying && !Particles(1).isPlaying, "Correctly placed hands clear both indicators");
            Hands(Lane(0),Away(1)); yield return Wait(.1f);
            Check(!Particles(0).isPlaying && Particles(1).isPlaying, "Taking the right hand out restarts only its own indicator");
            Hands(Lane(0),Lane(1)); yield return Wait(4.3f);
            Check(app.State == AppState.Classic, "Correct lane placement still starts the game");
            Hands(Away(0),Away(1)); yield return Wait(.1f);
            Check(!Particles(0).isPlaying && !Particles(1).isPlaying, "Lane particles remain off after gameplay starts");

            Call(app,"Load",new[] {3,5,6,2});
            Combine(0,Operation.Add,1); yield return Wait(app.config.mergeSeconds+.12f);
            Check(app.Puzzle.First == 0 && !app.Puzzle.Operator.HasValue && app.Puzzle.Cards[0].Value.Equals(new Rational(8)), "Completed merge automatically selects its result and clears the operator");
            Call(app,"Number",2,false);
            Check(app.Puzzle.First == 2 && app.Puzzle.Combinations == 1, "Directly selecting another number replaces the merged selection");
            Call(app,"Operator",(int)Operation.Divide,false); Call(app,"Number",3,false);
            yield return Wait(app.config.mergeSeconds+.12f);
            Check(!app.Puzzle.Solved && app.Puzzle.Combinations == 2, "Final pair remains separate during the 0.35-second delay after animation");
            // Pause during the delay: automatic completion must not mutate a paused puzzle.
            typeof(Body24App).GetField("resumeState",PrivateInstance).SetValue(app,AppState.Classic);
            typeof(Body24App).GetField("pauseLeft",PrivateInstance).SetValue(app,15f);
            Hands(Away(0),Away(1),false); Call(app,"Enter",AppState.Paused);
            yield return Wait(.4f);
            Check(app.State == AppState.Paused && !app.Puzzle.Solved, "Pausing freezes the pending automatic combination");
            Hands(Away(0),Away(1)); Call(app,"Resume"); yield return Wait(.4f);
            Check(app.Puzzle.Solved && app.Puzzle.Combinations == 3 && app.SolvedCount == 1, "Automatic final combination makes 24 and scores exactly once");
            yield return Wait(2.8f);
            Check(app.SolvedCount == 1 && app.TotalScore > 0 && app.Puzzle.Combinations == 0, "Automatic completion plays rewards and deals the next puzzle once");

            Call(app,"Load",new[] {1,1,1,1});
            Combine(0,Operation.Add,1); yield return Wait(app.config.mergeSeconds+.1f);
            Combine(2,Operation.Add,3); yield return Wait(app.config.mergeSeconds+.6f);
            Check(!app.Puzzle.Solved && app.Puzzle.Combinations == 2 && app.Puzzle.First == 2, "Unsolvable final pair stays available for manual play or reset");

            app.input.Inject(default,default,true); app.StartPractice();
            var practice=app.GetComponent<Practice24Mode>();
            var puzzle=(PuzzleModel)typeof(Practice24Mode).GetField("puzzle",PrivateInstance).GetValue(practice);
            puzzle.Load(new[] {3,5,6,2}); Call(practice,"Refresh");
            Call(practice,"Number",0); puzzle.SelectOperator(Operation.Add); Call(practice,"Number",1);
            Check(puzzle.First==0 && !puzzle.Operator.HasValue, "Practice mode keeps the combined result selected");
            Call(practice,"Number",2); puzzle.SelectOperator(Operation.Divide); Call(practice,"Number",3);
            yield return Wait(.15f); Check(!puzzle.Solved, "Practice final pair observes the automatic-combine delay");
            yield return Wait(.25f); Check(puzzle.Solved, "Practice final pair automatically makes 24");
            app.ExitPractice();
        }
    }
}
