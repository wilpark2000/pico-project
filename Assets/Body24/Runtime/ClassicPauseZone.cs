using TMPro;
using UnityEngine;

namespace Body24
{
    /// <summary>Moves the authored pause group to the captured head area. Children remain designer-owned.</summary>
    public sealed class ClassicPauseZone : MonoBehaviour
    {
        public ParticleSystem ring;
        public TMP_Text timer, returnMessage;
        public GameObject endSessionUI;
        public UnityEngine.UI.Image okProgress;
        public void Refresh(Body24App app)
        {
            bool visible=app.ClassicPause;
            if(gameObject.activeSelf!=visible)gameObject.SetActive(visible);
            if(!visible)
            {
                if(ring && (ring.isPlaying || ring.particleCount>0))ring.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }
            transform.SetPositionAndRotation(app.HeadSearchGroundCenter,app.frame.rotation);
            if(ring)
            {
                var shape=ring.shape;
                if(!Mathf.Approximately(shape.radius,app.HeadSearchRadius))shape.radius=app.HeadSearchRadius;
                if(Application.isPlaying && !ring.isPlaying)ring.Play(true);
            }
            if(timer)timer.text=Mathf.CeilToInt(app.PauseSecondsRemaining).ToString();
            if(okProgress)okProgress.fillAmount=app.okProgress.fillAmount;
        }
    }
}
