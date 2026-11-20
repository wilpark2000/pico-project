using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Body24
{
    // Separate puzzle/input state leaves the floor game's layout and rules intact.
    public sealed class Practice24Mode : MonoBehaviour
    {
        public Body24App app;
        public GameObject panel;
        public TMP_Text stats, hint;
        public HoldTarget menuButton, resetButton, skipButton;
        readonly PuzzleModel puzzle = new PuzzleModel();
        readonly System.Random random = new System.Random();
        readonly List<HoldTarget> targets = new List<HoldTarget>();
        public HoldTarget[] cards = new HoldTarget[4], operators = new HoldTarget[4];
        readonly CapsuleCollider[] fingers = new CapsuleCollider[2];
        readonly HoldTarget[] touching = new HoldTarget[2];
        Vector3 facing;
        int solved;
        float sessionTime, puzzleTime, solvedTime, nextDealAt, autoFinishAt;
        bool active;
        void Awake() { if(panel) panel.SetActive(false); }
        public void Begin(Body24App owner)
        {
            app = owner;
            if(!panel || !stats || !hint) throw new InvalidOperationException("Assign the authored 24-only UI before starting practice.");
            BindUI();
            if(!fingers[0]) BuildFingers();
            solved = 0; sessionTime = puzzleTime = solvedTime = nextDealAt = autoFinishAt = 0;
            touching[0] = touching[1] = null;
            active = true; panel.SetActive(true);
            facing = Forward(); Place(true);
            app.input.fingerSelectionPlane = panel.transform;
            app.cards[0].transform.parent.gameObject.SetActive(false);
            Deal();
        }
        public void End()
        {
            active = false;
            autoFinishAt = 0;
            if (panel) panel.SetActive(false);
            foreach (var f in fingers) if (f) f.gameObject.SetActive(false);
            if (app)
            {
                if(app.input) app.input.fingerSelectionPlane = null;
                // Scene shutdown may destroy the floor UI before this component.
                if(app.cards!=null && app.cards.Length>0 && app.cards[0] && app.cards[0].transform.parent)
                    app.cards[0].transform.parent.gameObject.SetActive(true);
                if(app.guides) app.guides.gameObject.SetActive(true);
            }
        }
        Vector3 Forward()
        {
            var forward = Vector3.ProjectOnPlane(app.input.head.transform.forward, Vector3.up);
            return forward.sqrMagnitude > .01f ? forward.normalized : (facing.sqrMagnitude > .01f ? facing : Vector3.forward);
        }
        void Place(bool immediately)
        {
            var forward = Forward();
            if (Vector3.Angle(facing, forward) > app.config.snapAngle) facing = forward;
            // Offset is world-vertical, independent of where the player looks.
            panel.transform.position = app.input.head.transform.position + Vector3.down * .2f + facing * .45f;
            var rotation = Quaternion.LookRotation(facing, Vector3.up);
            panel.transform.rotation = immediately ? rotation : Quaternion.Slerp(panel.transform.rotation, rotation, 1 - Mathf.Exp(-app.config.followSpeed * Time.unscaledDeltaTime));
        }
        void LateUpdate()
        {
            if (!active) return;
            if (!app.input.HeadValid)
            {
                foreach (var f in fingers) f.gameObject.SetActive(false);
                touching[0] = touching[1] = null;
                return;
            }
            Place(false);
            sessionTime += Time.unscaledDeltaTime;
            if (!puzzle.Solved) puzzleTime += Time.unscaledDeltaTime;
            if (autoFinishAt > 0 && sessionTime >= autoFinishAt)
            {
                autoFinishAt = 0;
                if (puzzle.TryGetFinalCombination(out int first, out Operation operation, out int second))
                {
                    puzzle.SelectNumber(first, out _); puzzle.SelectOperator(operation); puzzle.SelectNumber(second, out _);
                    if(app.audioFeedback) app.audioFeedback.Play(app.audioFeedback.combine);
                    RecordSolve(); Refresh();
                }
            }
            if (nextDealAt > 0 && sessionTime >= nextDealAt) Deal();
            stats.text = "SOLVED  " + solved + "     SESSION  " + Clock(sessionTime) + "     AVG  " + (solved == 0 ? "—" : (solvedTime / solved).ToString("0.0") + "s");
            for (int hand = 0; hand < 2 && active; hand++)
            {
                var sample = app.input.Hands[hand];
                var finger = fingers[hand];
                finger.gameObject.SetActive(sample.valid);
                if (!sample.valid) { touching[hand] = null; continue; }
                finger.transform.position = sample.tip;
                HoldTarget hit = null;
                foreach (var target in targets)
                    if (target.Contains(sample, finger)) { hit = target; break; }
                var previous = touching[hand]; touching[hand] = hit;
                if (hit && hit != previous) { hit.PressFeedback(); hit.action?.Invoke(false); }
            }
        }
        static string Clock(float seconds) => ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00");
        void Deal()
        {
            puzzle.Load(Solver24.Generate(random, app.MaximumNumber));
            puzzleTime = nextDealAt = autoFinishAt = 0; Refresh();
        }
        void Number(int slot)
        {
            if (puzzle.Solved || autoFinishAt > 0) return;
            if (!puzzle.SelectNumber(slot, out int destination)) return;
            if(destination>=0 && app.audioFeedback) app.audioFeedback.Play(app.audioFeedback.combine);
            RecordSolve();
            if (destination >= 0 && puzzle.TryGetFinalCombination(out _, out _, out _)) autoFinishAt = sessionTime + .35f;
            Refresh();
        }
        void RecordSolve()
        {
            if (puzzle.Solved) { if(app.audioFeedback) app.audioFeedback.Play(app.audioFeedback.created24); solved++; solvedTime += puzzleTime; nextDealAt = sessionTime + .65f; }
        }
        void Refresh()
        {
            for (int i = 0; i < 4; i++)
            {
                cards[i].gameObject.SetActive(puzzle.Cards[i].HasValue);
                if (puzzle.Cards[i].HasValue) cards[i].label.text=puzzle.Cards[i].Value.ToString();
                cards[i].SetCombined(puzzle.Intermediate[i]);
                cards[i].SetFaceColor(puzzle.Solved ? app.config.gold : puzzle.Intermediate[i] ? app.config.combinedFill : app.config.ink);
                cards[i].label.color=puzzle.Solved ? app.config.ink : Color.white;
                cards[i].Highlight(!puzzle.Solved && puzzle.First == i, puzzle.Solved ? app.config.gold : app.config.mint);
                if(cards[i].jelly) cards[i].jelly.SetVictory(puzzle.Solved);
                operators[i].Highlight(puzzle.Operator == (Operation)i, app.config.mint);
            }
            hint.text = puzzle.Solved ? "24!  Nicely done" : puzzle.First < 0 ? "Touch a number to start" : puzzle.Operator.HasValue ? "Touch the second number" : "Choose an operator";
        }
        void BindUI()
        {
            targets.Clear();
            for(int i=0;i<4;i++)
            {
                int index=i;
                Bind(cards[i],()=>Number(index));
                Bind(operators[i],()=>{if(!puzzle.Solved && autoFinishAt==0){puzzle.SelectOperator((Operation)index);Refresh();}});
            }
            Bind(menuButton,()=>app.ExitPractice());menuButton.label.text="Menu";
            Bind(resetButton,()=>{if(!puzzle.Solved){autoFinishAt=0;puzzle.Reset();Refresh();}});
            Bind(skipButton,Deal);
        }
        void Bind(HoldTarget target,Action action)
        {
            target.activateOnPress=true;target.gameplay=false;target.action=_=>action();target.Fill(0);targets.Add(target);
        }
        void BuildFingers()
        {
            for(int i=0;i<2;i++)
            {
                var tip=GameObject.CreatePrimitive(PrimitiveType.Sphere);tip.name=i==0 ? "Practice Left Index" : "Practice Right Index";
                tip.hideFlags=HideFlags.DontSave;
                Destroy(tip.GetComponent<SphereCollider>());tip.transform.localScale=Vector3.one*.012f;
                fingers[i]=tip.AddComponent<CapsuleCollider>();fingers[i].radius=.5f;fingers[i].height=1;fingers[i].isTrigger=true;
                tip.SetActive(false);
            }
        }
        void OnDestroy()
        {
            End();
            foreach(var f in fingers) if(f) {if(Application.isPlaying)Destroy(f.gameObject);else DestroyImmediate(f.gameObject);}
        }
    }
}
