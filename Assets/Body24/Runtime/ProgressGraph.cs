using UnityEngine;
using UnityEngine.UI;

namespace Body24
{
    [AddComponentMenu("BODY 24/Progress Graph")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ProgressGraph : MaskableGraphic
    {
        public float[] values=new float[0];
        public float maximum=10,lineWidth=3,pointRadius=4;
        public Color gridColor=new Color(.65f,.8f,.85f,.1f);
        public TMPro.TMP_Text maximumLabel;
        public string unit="";
        public void SetData(float[] data)
        {
            values=data;maximum=1;foreach(float v in values)if(!float.IsNaN(v))maximum=Mathf.Max(maximum,v*1.15f);
            float step=Mathf.Pow(10,Mathf.Floor(Mathf.Log10(maximum)));maximum=Mathf.Ceil(maximum/step)*step;
            if(maximumLabel)maximumLabel.text=maximum.ToString("0")+unit;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=GetPixelAdjustedRect();
            for(int i=0;i<4;i++){float y=Mathf.Lerp(rect.yMin,rect.yMax,i/3f);Line(vh,new Vector2(rect.xMin,y),new Vector2(rect.xMax,y),1,gridColor);}
            if(values==null||values.Length==0)return;
            Vector2 previous=Vector2.zero;bool connected=false;
            for(int i=0;i<values.Length;i++)
            {
                // Connect recorded samples across rest days without inventing zero solve times.
                if(float.IsNaN(values[i]))continue;
                var point=new Vector2(Mathf.Lerp(rect.xMin,rect.xMax,values.Length==1?1:(float)i/(values.Length-1)),Mathf.Lerp(rect.yMin,rect.yMax,Mathf.Clamp01(values[i]/Mathf.Max(1,maximum))));
                if(connected)
                {
                    var fill=color;fill.a*=.07f;
                    Quad(vh,new Vector2(previous.x,rect.yMin),previous,point,new Vector2(point.x,rect.yMin),fill);
                    Line(vh,previous,point,lineWidth,color);
                }
                Dot(vh,point,pointRadius,color);previous=point;connected=true;
            }
        }
        static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Quad(vh,a-n,a+n,b+n,b-n,color);}
        static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        static void Dot(VertexHelper vh,Vector2 p,float radius,Color color)
        {int n=vh.currentVertCount;vh.AddVert(p,color,Vector2.zero);for(int i=0;i<=12;i++){float a=i*Mathf.PI*2/12;vh.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,color,Vector2.zero);if(i>0)vh.AddTriangle(n,n+i,n+i+1);}}
    }
}
