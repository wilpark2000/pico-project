using UnityEngine;

namespace Body24
{
    /// <summary>One guided target, using independent copies of the authored lane effects.</summary>
    [DefaultExecutionOrder(65)]
    public sealed class TutorialButtonGuidance : MonoBehaviour
    {
        public Body24App app;
        public ParticleSystem leftHandSource, rightHandSource;
        [Range(.1f,.95f)] public float frameCoverage=.82f;
        [Min(0)] public float surfaceLift=.003f;
        readonly ParticleSystem[] effects=new ParticleSystem[2];
        readonly Quaternion[] orientations=new Quaternion[2];
        HoldTarget current;
        int activeSide=-1;
        public HoldTarget CurrentTarget=>current;
        public int ActiveSide=>activeSide;
        public ParticleSystem ActiveParticle=>activeSide<0 ? null : effects[activeSide];
        void LateUpdate()
        {
            var next=app ? app.TutorialTarget : null;
            if(next && !next.gameObject.activeInHierarchy) next=null;
            int side=next ? (app.frame.InverseTransformPoint(next.surface.TransformPoint(next.surface.rect.center)).x<0 ? 0 : 1) : -1;
            if(next!=current || side!=activeSide)
            {
                Clear();current=next;activeSide=side;
                if(current)
                {
                    if(current.jelly) current.jelly.SetTutorialCue(true);
                    EnsureEffect(side);LayoutEffect();
                    if(effects[side]) {effects[side].gameObject.SetActive(true);effects[side].Play(true);}
                }
            }
            if(current) LayoutEffect();
        }
        void EnsureEffect(int side)
        {
            if(effects[side]) return;
            var source=side==0 ? leftHandSource : rightHandSource;
            if(!source) return;
            orientations[side]=Quaternion.Inverse(app.frame.rotation*Quaternion.Euler(90,0,0))*source.transform.rotation;
            var copy=Instantiate(source,app.frame);effects[side]=copy;
            copy.gameObject.hideFlags=HideFlags.DontSave;
            copy.name=side==0 ? "Tutorial Left Hand Cue" : "Tutorial Right Hand Cue";
            copy.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var ps in copy.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main=ps.main;main.playOnAwake=false;main.loop=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            }
            var canvas=current.surface.GetComponentInParent<Canvas>();
            if(canvas) foreach(var renderer in copy.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {renderer.sortingLayerID=canvas.sortingLayerID;renderer.sortingOrder=canvas.sortingOrder+1;}
        }
        void LayoutEffect()
        {
            if(activeSide<0 || !effects[activeSide]) return;
            var effect=effects[activeSide];var rect=current.surface;var world=rect.lossyScale;
            float diameter=frameCoverage*Mathf.Min(rect.rect.width*Mathf.Abs(world.x),rect.rect.height*Mathf.Abs(world.y));
            var source=activeSide==0 ? leftHandSource : rightHandSource;
            float size=Mathf.Max(.001f,source.main.startSize.constantMax);
            float scale=diameter/size;var parentScale=app.frame.lossyScale;
            effect.transform.localScale=new Vector3(scale/Mathf.Abs(parentScale.x),scale/Mathf.Abs(parentScale.y),scale/Mathf.Abs(parentScale.z));
            effect.transform.SetPositionAndRotation(rect.TransformPoint(rect.rect.center)-rect.forward*surfaceLift,rect.rotation*orientations[activeSide]);
        }
        void Clear()
        {
            if(current && current.jelly) current.jelly.SetTutorialCue(false);
            foreach(var effect in effects) if(effect)
            {effect.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);effect.gameObject.SetActive(false);}
            current=null;activeSide=-1;
        }
        void OnDisable()=>Clear();
        void OnDestroy()
        {
            if(!Application.isPlaying) return;
            foreach(var effect in effects) if(effect) Destroy(effect.gameObject);
        }
    }
}
