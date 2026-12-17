using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Body24
{
    public enum ProgressPeriod { Month,Year,AllTime }
    public sealed class ProgressTracker : MonoBehaviour
    {
        public Body24App app;
        public RectTransform frontUI,floorUI;
        public GameObject bodyPanel,mindPanels;
        public HoldTarget bodyButton,mindButton;
        public HoldTarget[] periodButtons=new HoldTarget[3];
        public ProgressGraph holdGraph,puzzlesGraph,averageGraph;
        public TMP_Text holdValue,puzzlesValue,averageValue,periodCaption,weeklyHold,weeklyPuzzles,weeklyDays;
        public TMP_Text[] graphStartLabels=new TMP_Text[3],graphEndLabels=new TMP_Text[3];
        public UnityEngine.UI.Image[] goalSpheres=new UnityEngine.UI.Image[3];
        public RectTransform trainingDaysGroup;
        public UnityEngine.UI.Image[] goalSegments=new UnityEngine.UI.Image[3];
        public Body24.UIEffects.WavyCircleBorder[] goalBorders=new Body24.UIEffects.WavyCircleBorder[3];
        public TMP_Text[] goalLabels=new TMP_Text[3];
        public bool showMind;
        public ProgressPeriod period;
        public bool editorSampleData=true;
        [Range(0,3)] public int editorTrainingDays=2;
        public bool Owns(HoldTarget target)
        {if(target==bodyButton||target==mindButton)return true;foreach(var b in periodButtons)if(target==b)return true;return false;}
        public void ApplyState(AppState state)
        {
            bool visible=state==AppState.Menu;
            frontUI.gameObject.SetActive(visible);floorUI.gameObject.SetActive(visible);
            if(!visible)return;
            bodyButton.action=_=>SelectBody();mindButton.action=_=>SelectMind();
            for(int i=0;i<periodButtons.Length;i++){int index=i;periodButtons[i].action=_=>SelectPeriod((ProgressPeriod)index);}
            Refresh();
        }
        public void FollowPlayzone()
        {
            if(!app||!frontUI||!floorUI)return;
            var pivot=app.title.transform.parent;
            frontUI.SetPositionAndRotation(pivot.position,pivot.rotation);
            floorUI.SetPositionAndRotation(app.frame.TransformPoint(new Vector3(0,.003f,app.StandingHeight)),app.frame.rotation*Quaternion.Euler(90,0,0));
        }
        public void SelectBody(){showMind=false;Refresh();}
        public void SelectMind(){showMind=true;Refresh();}
        public void SelectPeriod(ProgressPeriod value){period=value;Refresh();}
        static string Duration(float seconds)
        {
            int total=Mathf.FloorToInt(seconds);
            if(total>=3600)return (total/3600)+"h "+(total%3600/60)+"m";
            return (total/60)+"m "+(total%60).ToString("00")+"s";
        }
        public void Refresh()
        {
            bodyPanel.SetActive(!showMind);mindPanels.SetActive(showMind);
            bodyButton.Highlight(!showMind,app.config.mint);mindButton.Highlight(showMind,app.config.mint);
            for(int i=0;i<periodButtons.Length;i++)periodButtons[i].Highlight(i==(int)period,app.config.mint);
            bool sample=!Application.isPlaying&&editorSampleData;
            var today=DateTime.Now.Date;DateTime start;
            if(period==ProgressPeriod.Month)start=new DateTime(today.Year,today.Month,1);
            else if(period==ProgressPeriod.Year)start=new DateTime(today.Year,1,1);
            else
            {
                start=today;foreach(var day in TrainingHistory.Days)if(DateTime.TryParseExact(day.date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var d)&&d<start)start=d;
                if(sample)start=today.AddMonths(-8);
            }
            int buckets=period==ProgressPeriod.Month?DateTime.DaysInMonth(today.Year,today.Month):12;
            var hold=new float[buckets];var puzzles=new float[buckets];var seconds=new float[buckets];
            float totalHold=0,totalSolve=0;int totalPuzzles=0,trained=0;float weekHold=0;int weekPuzzles=0;
            var weekStart=today.AddDays(-(((int)today.DayOfWeek+6)%7));
            if(sample)
            {
                float sumHold=0,sumPuzzles=0;
                for(int i=0;i<buckets;i++)
                {
                    float activity=i%4==1?0:70+i*8+(i%3)*35;
                    sumHold+=activity;sumPuzzles+=activity>0?2+i%4:0;hold[i]=sumHold/60;puzzles[i]=sumPuzzles;
                    seconds[i]=activity>0?Mathf.Max(16,48-i*1.6f+(i%3)*3):float.NaN;
                }
                totalHold=sumHold;totalPuzzles=(int)sumPuzzles;totalSolve=totalPuzzles*27.4f;
                trained=editorTrainingDays;weekHold=1112;weekPuzzles=27;
            }
            else
            {
                var trainingDates=new HashSet<string>();
                foreach(var day in TrainingHistory.Days)
                {
                    if(!DateTime.TryParseExact(day.date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var date)||date>today)continue;
                    if(date>=weekStart){weekHold+=day.plankSeconds;weekPuzzles+=day.puzzles;if(day.used||day.plankSeconds>0)trainingDates.Add(day.date);}
                    if(date<start)continue;
                    int index=period==ProgressPeriod.Month?date.Day-1:period==ProgressPeriod.Year?date.Month-1:Mathf.Clamp((int)((date-start).TotalDays/Math.Max(1,(today-start).TotalDays+1)*buckets),0,buckets-1);
                    hold[index]+=day.plankSeconds/60;puzzles[index]+=day.puzzles;seconds[index]+=day.solveSeconds;
                    totalHold+=day.plankSeconds;totalPuzzles+=day.puzzles;totalSolve+=day.solveSeconds;
                }
                trained=trainingDates.Count;
                float cumulativeHold=0,cumulativePuzzles=0;
                for(int i=0;i<buckets;i++)
                {
                    seconds[i]=puzzles[i]>0?seconds[i]/puzzles[i]:float.NaN;
                    cumulativeHold+=hold[i];cumulativePuzzles+=puzzles[i];hold[i]=cumulativeHold;puzzles[i]=cumulativePuzzles;
                    if(period==ProgressPeriod.Month&&i>=today.Day||period==ProgressPeriod.Year&&i>=today.Month){hold[i]=puzzles[i]=seconds[i]=float.NaN;}
                }
            }
            holdGraph.SetData(hold);puzzlesGraph.SetData(puzzles);averageGraph.SetData(seconds);
            holdValue.text=Duration(totalHold);puzzlesValue.text=totalPuzzles.ToString("N0");averageValue.text=totalPuzzles>0?(totalSolve/totalPuzzles).ToString("0.0")+" s":"--";
            periodCaption.text=period==ProgressPeriod.Month?today.ToString("MMMM yyyy"):period==ProgressPeriod.Year?today.Year.ToString():"ALL TIME";
            string from=period==ProgressPeriod.AllTime?start.ToString("d MMM yyyy"):period==ProgressPeriod.Year?"JAN":start.ToString("d MMM");
            string to=period==ProgressPeriod.Month?new DateTime(today.Year,today.Month,buckets).ToString("d MMM"):period==ProgressPeriod.Year?"DEC":today.ToString("d MMM yyyy");
            foreach(var label in graphStartLabels)label.text=from;foreach(var label in graphEndLabels)label.text=to;
            string valueColor=ColorUtility.ToHtmlStringRGB(trained>=3?app.config.gold:app.config.mint);
            weeklyHold.text="Plank time: <color=#"+valueColor+">"+Duration(weekHold)+"</color>";
            weeklyPuzzles.text="Puzzles Solved: <color=#"+valueColor+">"+weekPuzzles+"</color>";
            SetWeeklyProgress(trained);
        }
        public void SetWeeklyProgress(int trained)
        {
            Color achieved=trained>=3?app.config.gold:app.config.mint;
            Color pending=new Color(.28f,.38f,.43f,1);
            weeklyDays.text=Mathf.Min(trained,3)+" / 3 TRAINING DAYS";
            weeklyDays.color=achieved;
            for(int i=0;i<3;i++)
            {
                bool done=i<trained;goalSpheres[i].color=done?achieved:pending;
                if(goalSegments[i])goalSegments[i].color=done?achieved:pending;
                if(goalBorders[i]){goalBorders[i].enabled=done;goalBorders[i].color=achieved;goalBorders[i].SetAllDirty();}
                goalLabels[i].color=done?achieved:new Color(.62f,.7f,.73f,1);
                goalLabels[i].text="DAY "+(i+1)+"\n<size=18>"+(done?"COMPLETE":"ANY DAY THIS WEEK")+"</size>";
            }
        }
    }
}
