using UnityEngine;
using TMPro;

namespace Body24
{
    [DefaultExecutionOrder(-25)]
    public sealed class PlayzoneHeightAdjuster : MonoBehaviour
    {
        public const float HandleHeight = .12f, SphereRadius = .006f;
        public Body24App app;
        public LineRenderer[] lines = new LineRenderer[2];
        public Transform marker;
        public TMP_Text[] labels=new TMP_Text[2];
        readonly bool[] previouslyPinching = new bool[2];
        readonly PinchHeightDrag drag = new PinchHeightDrag();
        int owner = -1, side;
        float pop;
        public bool IsDragging => owner >= 0;
        public int CapturedHand => owner;
        public void Initialize(Body24App application)
        {
            app = application;
            for (int i=0; i<2; i++)
            {
                if (lines[i]) continue;
                var go=new GameObject(i==0 ? "Left Height Handle" : "Right Height Handle"); go.transform.SetParent(app.frame,false);
                var line=go.AddComponent<LineRenderer>(); lines[i]=line;
                line.useWorldSpace=true; line.positionCount=2; line.startWidth=line.endWidth=.004f;
                line.alignment=LineAlignment.View; line.textureMode=LineTextureMode.Stretch;
                line.sharedMaterial=Resources.Load<Material>("Body24HeightDots");
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows=false;
            }
            if (!marker)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name="Height Pinch Marker"; go.transform.SetParent(app.frame,false);
                var collider=go.GetComponent<Collider>();
                if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
                go.GetComponent<Renderer>().sharedMaterial=app.input.probeVisuals[0].GetComponent<Renderer>().sharedMaterial;
                marker=go.transform; marker.localScale=Vector3.one*(SphereRadius*2); go.SetActive(false);
            }
            for(int i=0;i<2;i++) if(!labels[i])
            {
                var go=new GameObject(i==0 ? "Left Height Handle Label" : "Right Height Handle Label",typeof(RectTransform),typeof(Canvas));
                go.transform.SetParent(app.frame,false);go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                go.transform.localScale=Vector3.one*.001f;
                var textGo=new GameObject("Pinch to adjust height",typeof(RectTransform),typeof(TextMeshProUGUI));textGo.transform.SetParent(go.transform,false);
                var text=textGo.GetComponent<TextMeshProUGUI>();labels[i]=text;text.font=app.title.font;text.fontSize=24;
                text.text="Pinch to adjust\nheight";text.alignment=TextAlignmentOptions.Center;text.color=Color.white;text.raycastTarget=false;
                text.rectTransform.sizeDelta=new Vector2(235,75);
            }
            Layout();
        }
        public Vector3 HandleBase(int index)
            => app.frame.TransformPoint(new Vector3((index==0 ? -1 : 1)*app.PlayzoneHalfWidth,0,app.StandingHeight*.75f));
        public void Layout()
        {
            if (!app) return;
            bool visible=app.guides.gameObject.activeInHierarchy && app.PresentationState!=AppState.Practice && app.PresentationState!=AppState.Calibration;
            for(int i=0;i<2;i++) if(lines[i])
            {
                lines[i].gameObject.SetActive(visible);
                Vector3 start=HandleBase(i); lines[i].SetPosition(0,start); lines[i].SetPosition(1,start+Vector3.up*HandleHeight);
                if(labels[i])
                {
                    var labelRoot=labels[i].transform.parent;labelRoot.gameObject.SetActive(visible);labelRoot.position=start+Vector3.up*(HandleHeight+.045f);
                    var direction=labelRoot.position-app.input.head.transform.position;
                    if(direction.sqrMagnitude>.001f) labelRoot.rotation=Quaternion.LookRotation(direction,Vector3.up);
                }
            }
            if (!visible) Release();
        }
        void Update()
        {
            if (!app || !marker) return;
            Layout(); ProcessInput();
        }
        public void ProcessInput()
        {
            if (!app.input.HeadValid || !lines[0].gameObject.activeInHierarchy) { Release(); return; }
            if(owner>=0)
            {
                var hand=app.input.Hands[owner];
                if(!hand.valid || !hand.pinching) Release();
                else
                {
                    app.SetPlayzoneVerticalOffset(drag.OffsetAt(hand.pinchPosition.y));
                    if(app.audioFeedback) app.audioFeedback.MoveAdjustment(this,hand.pinchPosition.y);
                    var axis=HandleBase(side); axis.y=hand.pinchPosition.y; marker.position=axis;
                    pop=Mathf.Min(1,pop+Time.unscaledDeltaTime/.1f);
                    marker.localScale=Vector3.one*(SphereRadius*2*Mathf.SmoothStep(0,1,pop));
                    Layout();
                }
            }
            else
            {
                for(int hand=0;hand<2;hand++)
                {
                    var sample=app.input.Hands[hand];
                    if(!sample.valid || !sample.pinching || previouslyPinching[hand]) continue;
                    for(int index=0;index<2;index++)
                    {
                        var start=HandleBase(index);
                        var closest=new Vector3(start.x,Mathf.Clamp(sample.pinchPosition.y,start.y,start.y+HandleHeight),start.z);
                        if(Vector3.Distance(sample.pinchPosition,closest)>.02f) continue;
                        owner=hand; side=index; pop=0;
                        drag.Begin(sample.pinchPosition.y,app.PlayzoneVerticalOffset);
                        if(app.audioFeedback) app.audioFeedback.BeginAdjustment(this,sample.pinchPosition.y);
                        marker.gameObject.SetActive(true); marker.position=closest; marker.localScale=Vector3.zero;
                        break;
                    }
                    if(owner>=0) break;
                }
            }
            for(int i=0;i<2;i++) previouslyPinching[i]=app.input.Hands[i].valid && app.input.Hands[i].pinching;
        }
        public void Release() { if(app && app.audioFeedback) app.audioFeedback.EndAdjustment(this);owner=-1; if(marker) marker.gameObject.SetActive(false); }
        void OnDisable() { Release(); foreach(var line in lines) if(line) line.gameObject.SetActive(false);foreach(var label in labels) if(label) label.transform.parent.gameObject.SetActive(false); }
        void OnDestroy()
        {
            if (!Application.isPlaying) return;
            foreach(var line in lines) if(line) Destroy(line.gameObject);
            if(marker) Destroy(marker.gameObject);
        }
    }
}
