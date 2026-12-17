using System.Collections;
using UnityEngine;

namespace Body24
{
    /// <summary>Scene-owned clips and playback; independent sources keep cancellations local.</summary>
    [DefaultExecutionOrder(-60)]
    public sealed class Body24Audio : MonoBehaviour
    {
        public static Body24Audio Instance { get; private set; }
        public Body24App app;
        public AudioClip fillEnter, fillProgress, selected, backResetSkip, combine, created24, calibrationFinished, countdown, adjustPinch, adjustTick;
        public AudioClip[] menuMusic, classicMusic;
        [Range(0,1)] public float sfxVolume=.7f, musicVolume=.3f;
        [Min(.05f)] public float musicCrossfade=1.2f;
        public const float TickDistance=.005f;
        AudioSource effects, entry, filling, adjustment;
        readonly AudioSource[] music=new AudioSource[2];
        Object fillOwner, sliderOwner;
        float lastSliderPosition, sliderTravel;
        bool classic, musicReady;
        int activeMusic, menuIndex=-1, classicIndex=-1;
        Coroutine transition;
        public bool ClassicMusicActive=>classic;
        public bool FillPlaying=>filling && (filling.isPlaying || entry.isPlaying);
        public int AdjustmentTicks { get; private set; }
        public AudioClip LastSfx { get; private set; }
        void Awake()
        {
            Instance=this;
            effects=Source("One Shot SFX");entry=Source("Fill Entry SFX");filling=Source("Fill Progress SFX");adjustment=Source("Adjustment Pinch SFX");
            effects.volume=1;
            music[0]=Source("Music A");music[1]=Source("Music B");
        }
        AudioSource Source(string label)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);
            go.hideFlags=HideFlags.DontSave;
            var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.volume=0;
            source.ignoreListenerPause=false;return source;
        }
        public void Play(AudioClip clip) {if(clip && effects) {LastSfx=clip;effects.PlayOneShot(clip,sfxVolume*(clip==adjustTick ? .24f : 1f));}}
        public void BeginFill(Object owner)
        {
            if(!Application.isPlaying || fillOwner==owner) return;
            EndFill();fillOwner=owner;
            entry.volume=filling.volume=sfxVolume;
            entry.clip=fillEnter;filling.clip=fillProgress;
            if(fillEnter) entry.Play();if(fillProgress) filling.Play();
        }
        public void EndFill(Object owner=null)
        {
            if(owner && fillOwner!=owner) return;
            if(entry) entry.Stop();if(filling) filling.Stop();fillOwner=null;
        }
        public void ButtonSelected(HoldTarget target)
        {
            string label=target.label ? target.label.text.ToUpperInvariant() : "";
            bool back=label=="MENU" || label.Contains("BACK") || label.Contains("RESET") || label.Contains("SKIP") || label.Contains("CANCEL");
            Play(back ? backResetSkip : selected);
        }
        public void BeginAdjustment(Object owner,float axisPosition)
        {
            EndAdjustment();sliderOwner=owner;lastSliderPosition=axisPosition;sliderTravel=0;
            adjustment.clip=adjustPinch;adjustment.volume=sfxVolume;if(adjustPinch) adjustment.Play();
        }
        public void MoveAdjustment(Object owner,float axisPosition)
        {
            if(sliderOwner!=owner) return;
            sliderTravel+=Mathf.Abs(axisPosition-lastSliderPosition);lastSliderPosition=axisPosition;
            int ticks=Mathf.FloorToInt((sliderTravel+.000001f)/TickDistance);
            sliderTravel=Mathf.Max(0,sliderTravel-ticks*TickDistance);
            for(int i=0;i<ticks;i++) {Play(adjustTick);AdjustmentTicks++;}
        }
        public void EndAdjustment(Object owner=null)
        {
            if(owner && owner!=sliderOwner) return;
            if(adjustment) adjustment.Stop();sliderOwner=null;sliderTravel=0;
        }
        void Update()
        {
            if(!app) return;
            // Pausing preserves the current music. Practice and the entire start countdown use menu music.
            bool wantClassic=app.State==AppState.Classic || (app.State==AppState.Paused && classic);
            if(!musicReady || wantClassic!=classic)
            {
                classic=wantClassic;musicReady=true;NextTrack();
            }
            else if(transition==null && music[activeMusic].clip &&
                (!music[activeMusic].isPlaying || music[activeMusic].clip.length-music[activeMusic].time<=musicCrossfade)) NextTrack();
            effects.volume=1;
            if(transition==null) music[activeMusic].volume=musicVolume;
        }
        void NextTrack()
        {
            var tracks=classic ? classicMusic : menuMusic;
            if(tracks==null || tracks.Length==0) return;
            int index=classic ? (classicIndex+1)%tracks.Length : (menuIndex+1)%tracks.Length;
            if(classic) classicIndex=index;else menuIndex=index;
            if(!tracks[index]) return;
            if(transition!=null) {StopCoroutine(transition);transition=null;}
            int outgoing=music[0].volume>=music[1].volume ? 0 : 1;
            int incoming=1-outgoing;
            music[incoming].Stop();music[incoming].clip=tracks[index];music[incoming].volume=0;music[incoming].Play();
            activeMusic=incoming;transition=StartCoroutine(Crossfade(outgoing,incoming));
        }
        IEnumerator Crossfade(int outgoing,int incoming)
        {
            float start=music[outgoing].volume;
            for(float t=0;t<musicCrossfade;t+=Time.unscaledDeltaTime)
            {
                float blend=Mathf.SmoothStep(0,1,t/musicCrossfade);
                music[outgoing].volume=start*(1-blend);music[incoming].volume=musicVolume*blend;yield return null;
            }
            music[outgoing].Stop();music[outgoing].volume=0;music[incoming].volume=musicVolume;transition=null;
        }
        void OnDisable()
        {
            EndFill();EndAdjustment();StopAllCoroutines();transition=null;musicReady=false;
            foreach(var source in music) if(source) source.Stop();
            if(effects) effects.Stop();if(Instance==this) Instance=null;
        }
        void OnEnable() {if(Application.isPlaying) Instance=this;}
    }
}
