using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Body24
{
    /// <summary>Independent score flights prevent skip, solve and time rewards overwriting one another.</summary>
    public sealed class ScoreFeedback : MonoBehaviour
    {
        sealed class Popup
        {
            public TMP_Text number, caption;
            public Vector3 localStart;
            public int delta;
            public float age, linger;
        }
        public Body24App app;
        public TMP_Text holdCaptionTemplate;
        [Min(.2f)] public float multiplierPopupSeconds=.75f;
        sealed class MultiplierPopup
        {
            public TMP_Text text;
            public Vector3 start, rise;
            public float age;
        }
        readonly List<MultiplierPopup> multipliers=new List<MultiplierPopup>();
        readonly List<Popup> popups=new List<Popup>();
        int landedScore;
        float visibleScore;
        public int DisplayedScore => Mathf.RoundToInt(visibleScore);
        public int ActivePopups => popups.Count;
        public int ActiveMultiplierPopups=>multipliers.Count;
        public void ShowMultiplier(HoldTarget target,double multiplier)
        {
            var surface=target.surface;
            var text=Instantiate(app.reward,surface.parent);text.name="Multiplier Popup";text.gameObject.hideFlags=HideFlags.DontSave;
            text.gameObject.SetActive(true);text.raycastTarget=false;text.text="×"+multiplier.ToString("0.##");
            text.fontSize=30;text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.Center;text.margin=Vector4.zero;text.color=app.config.gold;text.alpha=1;
            text.textWrappingMode=TextWrappingModes.NoWrap;text.rectTransform.sizeDelta=new Vector2(180,50);
            var top=surface.TransformPoint(new Vector3(surface.rect.center.x,surface.rect.yMax,0));
            float halfHeight=25*Mathf.Abs(surface.parent.lossyScale.y);
            text.transform.SetPositionAndRotation(top+surface.up*(.012f+halfHeight)-surface.forward*.002f,surface.rotation);
            text.transform.localScale=Vector3.one*.65f;
            multipliers.Add(new MultiplierPopup{text=text,start=text.transform.localPosition,rise=text.transform.parent.InverseTransformVector(surface.up*.025f)});
        }
        public void ResetSession() { Clear(); landedScore=0; visibleScore=0; }
        public void Show(int delta,Vector3 origin,string subtitle="",float linger=0)
        {
            var number=Instantiate(app.reward,app.reward.transform.parent);
            number.name=delta<0 ? "Skip Penalty" : subtitle.Length>0 ? "Hold Time Points" : "Puzzle Points";
            number.gameObject.SetActive(true); number.transform.position=origin; number.transform.localScale=Vector3.one*.65f;
            number.raycastTarget=false; number.alpha=1; number.color=delta<0 ? new Color(1,.27f,.28f) : app.config.mint;
            number.text=(delta>=0 ? "+" : "")+delta+" pts";
            TMP_Text caption=null;
            if(subtitle.Length>0)
            {
                if(holdCaptionTemplate) caption=Instantiate(holdCaptionTemplate,number.transform.parent);
                else
                {
                    var go=new GameObject("Hold Time Caption",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(number.transform.parent,false);go.layer=number.gameObject.layer;
                    caption=go.GetComponent<TextMeshProUGUI>();caption.font=number.font;caption.fontSize=20;caption.alignment=TextAlignmentOptions.Center;
                    caption.color=new Color(.75f,.9f,.85f,1);caption.rectTransform.sizeDelta=new Vector2(420,30);
                }
                caption.name="Hold Time Caption";caption.gameObject.SetActive(true);caption.raycastTarget=false;caption.text=subtitle;caption.alpha=1;
                caption.rectTransform.anchorMin=number.rectTransform.anchorMin; caption.rectTransform.anchorMax=number.rectTransform.anchorMax;
                Vector3 offset=holdCaptionTemplate ? holdCaptionTemplate.transform.localPosition-app.reward.transform.localPosition : Vector3.down*35;
                caption.transform.localPosition=number.transform.localPosition+offset;
            }
            popups.Add(new Popup {number=number,caption=caption,localStart=number.transform.localPosition,delta=delta,linger=linger});
        }
        void Update()
        {
            if (!app) return;
            if(app.State==AppState.Paused)
            {
                foreach(var p in popups) { if(p.number) p.number.gameObject.SetActive(false); if(p.caption) p.caption.gameObject.SetActive(false); }
                foreach(var p in multipliers) if(p.text) p.text.gameObject.SetActive(false);
                return;
            }
            if(!app.Playing) { Clear(); return; }
            float dt=Time.unscaledDeltaTime;
            for(int i=multipliers.Count-1;i>=0;i--)
            {
                var p=multipliers[i];p.age+=dt;
                if(!p.text){multipliers.RemoveAt(i);continue;}
                if(p.age>=multiplierPopupSeconds){Destroy(p.text.gameObject);multipliers.RemoveAt(i);continue;}
                p.text.gameObject.SetActive(true);
                float t=p.age/multiplierPopupSeconds;
                p.text.transform.localPosition=p.start+p.rise*Mathf.SmoothStep(0,1,t);
                float pop=Mathf.Clamp01(p.age/.12f);
                p.text.transform.localScale=Vector3.one*Mathf.Lerp(.65f,1,1-Mathf.Pow(1-pop,3));
                p.text.alpha=1-Mathf.SmoothStep(.6f,1,t);
            }
            if(app.State!=AppState.Classic) {ClearPoints();return;}
            for(int i=popups.Count-1;i>=0;i--)
            {
                var p=popups[i]; p.age+=dt;
                if(!p.number) {if(p.caption) Destroy(p.caption.gameObject);popups.RemoveAt(i);continue;}
                p.number.gameObject.SetActive(true); if(p.caption) p.caption.gameObject.SetActive(true);
                float grow=Mathf.Clamp01(p.age/.18f);
                p.number.transform.localScale=Vector3.one*Mathf.LerpUnclamped(.65f,1,1-Mathf.Pow(1-grow,3));
                if(p.age<p.linger) continue;
                float flight=Mathf.Clamp01((p.age-p.linger)/.65f);
                var start=p.number.transform.parent.TransformPoint(p.localStart);
                p.number.transform.position=Vector3.Lerp(start,app.scoreLabel.transform.position,Mathf.SmoothStep(0,1,flight));
                if(p.caption) p.caption.alpha=1-flight;
                if(flight<1) continue;
                landedScore+=p.delta; Destroy(p.number.gameObject); if(p.caption) Destroy(p.caption.gameObject); popups.RemoveAt(i);
            }
            visibleScore=Mathf.Lerp(visibleScore,landedScore,1-Mathf.Exp(-7*dt));
            if(Mathf.Abs(visibleScore-landedScore)<.05f) visibleScore=landedScore;
        }
        void ClearPoints()
        {
            foreach(var p in popups) { if(p.number) Destroy(p.number.gameObject); if(p.caption) Destroy(p.caption.gameObject); }
            popups.Clear();
        }
        public void Clear()
        {
            ClearPoints();foreach(var p in multipliers) if(p.text) Destroy(p.text.gameObject);multipliers.Clear();
        }
        void OnEnable() { if(Application.isPlaying && holdCaptionTemplate) holdCaptionTemplate.gameObject.SetActive(false); }
        void OnDisable() => Clear();
    }
}
