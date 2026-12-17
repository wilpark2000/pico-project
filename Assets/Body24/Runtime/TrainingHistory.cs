using System;
using System.Collections.Generic;
using UnityEngine;

namespace Body24
{
    /// <summary>Local daily Classic training totals; pause and menu time never contribute.</summary>
    public static class TrainingHistory
    {
        const string Key="BODY24.TrainingHistory.v1";
        [Serializable] public sealed class Day
        { public string date;public float plankSeconds,solveSeconds;public int puzzles;public bool used; }
        [Serializable] sealed class History { public List<Day> days=new List<Day>(); }
        static History history;static float unsavedSeconds;static bool dirty;
        public static IReadOnlyList<Day> Days
        {
            get
            {
                if(history==null)
                {
                    var json=PlayerPrefs.GetString(Key,"");
                    try{history=string.IsNullOrEmpty(json)?new History():JsonUtility.FromJson<History>(json);}
                    catch(ArgumentException){history=new History();}
                    if(history==null)history=new History();if(history.days==null)history.days=new List<Day>();
                }
                return history.days;
            }
        }
        static Day Today()
        {
            var days=Days;string date=DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            foreach(var day in days)if(day.date==date)return day;
            var entry=new Day{date=date};history.days.Add(entry);return entry;
        }
        public static void AddHold(float seconds)
        {if(seconds<=0)return;Today().plankSeconds+=seconds;dirty=true;unsavedSeconds+=seconds;if(unsavedSeconds>=10)Save();}
        public static void MarkUsage(){Today().used=true;dirty=true;Save();}
        public static void AddSolve(float seconds)
        {var day=Today();day.puzzles++;day.solveSeconds+=Mathf.Max(0,seconds);dirty=true;}
        public static void Save()
        {if(!dirty)return;PlayerPrefs.SetString(Key,JsonUtility.ToJson(history));PlayerPrefs.Save();unsavedSeconds=0;dirty=false;}
    }
}
