using Body24.UIEffects;
using UnityEngine;

namespace Body24
{
    [DefaultExecutionOrder(-24)]
    public sealed class OperatorOffsetAdjuster : MonoBehaviour
    {
        public Body24App app;
        public LineRenderer[] lines=new LineRenderer[2];
        public JellyButtonGraphic[] previews=new JellyButtonGraphic[2];
        public Transform marker;
        public RectTransform previewCanvas;
        readonly bool[] previouslyPinching=new bool[2];
        MaterialPropertyBlock properties;
        int owner=-1,side;
        float startPinch,startReach,pop;
        public bool IsDragging=>owner>=0;
        public void Initialize(Body24App application)
        {
            app=application;
            if(Application.isPlaying)
            {
                if(!previewCanvas || !marker || lines.Length<2 || !lines[0] || !lines[1] || previews.Length<2 || !previews[0] || !previews[1])
                {Debug.LogError("Assign the scene-owned operator slider objects before starting BODY24.",this);enabled=false;return;}
                Layout();return;
            }
            if(!previewCanvas)
            {
                var go=new GameObject("Operator Offset Preview",typeof(RectTransform),typeof(Canvas));go.transform.SetParent(app.frame,false);
                previewCanvas=go.GetComponent<RectTransform>();go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                previewCanvas.localRotation=Quaternion.Euler(90,0,0);previewCanvas.localScale=Vector3.one*.001f;
            }
            for(int i=0;i<2;i++)
            {
                if(!lines[i])
                {
                    var go=new GameObject(i==0 ? "Left Operator Offset Slider" : "Right Operator Offset Slider");go.transform.SetParent(app.frame,false);
                    var line=go.AddComponent<LineRenderer>();lines[i]=line;line.positionCount=2;line.useWorldSpace=true;
                    line.startWidth=line.endWidth=.004f;line.alignment=LineAlignment.View;
                    line.sharedMaterial=Resources.Load<Material>("Body24HeightDots");line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if(!previews[i])
                {
                    var go=new GameObject(i==0 ? "Left Operator Ghost" : "Right Operator Ghost",typeof(RectTransform),typeof(CanvasRenderer),typeof(JellyButtonGraphic));
                    go.transform.SetParent(previewCanvas,false);var ghost=go.GetComponent<JellyButtonGraphic>();previews[i]=ghost;
                    ghost.OutlineOnly=true;ghost.color=new Color(.86f,.89f,.9f,.45f);ghost.raycastTarget=false;
                    ghost.rectTransform.sizeDelta=app.operators[0].surface.sizeDelta*Body24App.GameplayCardScale;
                }
            }
            if(!marker)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Operator Offset Pinch Marker";go.transform.SetParent(app.frame,false);
                var collider=go.GetComponent<Collider>();if(Application.isPlaying) Destroy(collider);else DestroyImmediate(collider);
                go.GetComponent<Renderer>().sharedMaterial=app.input.probeVisuals[0].GetComponent<Renderer>().sharedMaterial;
                marker=go.transform;marker.localScale=Vector3.one*.012f;marker.gameObject.SetActive(false);
            }
            Layout();
        }
        public Vector3 Endpoint(int index,bool outer)
        {
            float x=(index==0 ? -1 : 1)*(outer ? app.MaximumOperatorReach : app.MinimumOperatorReach);
            return app.frame.TransformPoint(new Vector3(x,0,PlayzoneView.LaneCenterDepth(app.StandingHeight)-.28f));
        }
        public void Layout()
        {
            if(!app || !previewCanvas) return;
            if(properties==null) properties=new MaterialPropertyBlock();
            bool visible=app.PresentationState==AppState.Settings;
            previewCanvas.gameObject.SetActive(visible);
            for(int i=0;i<2;i++) if(lines[i])
            {
                lines[i].gameObject.SetActive(visible);lines[i].SetPosition(0,Endpoint(i,false));lines[i].SetPosition(1,Endpoint(i,true));
                properties.SetVector("_Axis",app.frame.right);lines[i].SetPropertyBlock(properties);
                var p=Endpoint(i,false);p+=app.frame.forward*.13f;
                var local=app.frame.InverseTransformPoint(p);local.x=(i==0 ? -1 : 1)*Mathf.Clamp(app.OperatorReach,app.MinimumOperatorReach,app.MaximumOperatorReach);
                previews[i].transform.position=app.frame.TransformPoint(local);
            }
            if(!visible) Release();
        }
        void Update() {if(!app) return;Layout();ProcessInput();}
        public void ProcessInput()
        {
            if(!marker || !lines[0].gameObject.activeInHierarchy || !app.input.HeadValid) {Release();return;}
            if(owner>=0)
            {
                var hand=app.input.Hands[owner];
                if(!hand.valid || !hand.pinching) Release();
                else
                {
                    float x=app.frame.InverseTransformPoint(hand.pinchPosition).x;
                    if(app.audioFeedback) app.audioFeedback.MoveAdjustment(this,Vector3.Dot(hand.pinchPosition,app.frame.right));
                    float outward=(side==0 ? -1 : 1)*(x-startPinch)/3;
                    app.SetOperatorReach(startReach+outward);
                    var a=Endpoint(side,false);var b=Endpoint(side,true);
                    marker.position=a+app.frame.right*Vector3.Dot(hand.pinchPosition-a,app.frame.right);
                    pop=Mathf.Min(1,pop+Time.unscaledDeltaTime/.1f);marker.localScale=Vector3.one*(.012f*pop);
                }
            }
            else if(!app.heightAdjuster || !app.heightAdjuster.IsDragging)
            {
                for(int hand=0;hand<2;hand++)
                {
                    var sample=app.input.Hands[hand];if(!sample.valid || !sample.pinching || previouslyPinching[hand]) continue;
                    for(int i=0;i<2;i++)
                    {
                        Vector3 a=Endpoint(i,false),b=Endpoint(i,true),axis=b-a;
                        float t=Mathf.Clamp01(Vector3.Dot(sample.pinchPosition-a,axis)/axis.sqrMagnitude);
                        if(Vector3.Distance(sample.pinchPosition,a+axis*t)>.018f) continue;
                        owner=hand;side=i;startPinch=app.frame.InverseTransformPoint(sample.pinchPosition).x;
                        if(app.audioFeedback) app.audioFeedback.BeginAdjustment(this,Vector3.Dot(sample.pinchPosition,app.frame.right));
                        startReach=app.OperatorReach;pop=0;marker.position=a+axis*t;marker.localScale=Vector3.zero;marker.gameObject.SetActive(true);break;
                    }
                    if(owner>=0) break;
                }
            }
            for(int i=0;i<2;i++) previouslyPinching[i]=app.input.Hands[i].valid && app.input.Hands[i].pinching;
        }
        public void Release() {if(app && app.audioFeedback) app.audioFeedback.EndAdjustment(this);if(owner>=0) app.SetOperatorReach(app.OperatorReach,true);owner=-1;if(marker) marker.gameObject.SetActive(false);}
        void OnDisable() {Release();foreach(var line in lines) if(line) line.gameObject.SetActive(false);if(previewCanvas) previewCanvas.gameObject.SetActive(false);}
    }
}
