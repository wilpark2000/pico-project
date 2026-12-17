using UnityEngine;
using UnityEngine.UI;

namespace Body24.UIEffects
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WavyCircleBorder : MaskableGraphic
    {
        [Min(0)]public float amplitude=2;
        [Min(.1f)]public float speed=2.6f,thickness=1.4f;
        [Min(0)]public float padding=12;
        public float phase;
        protected override void OnEnable(){base.OnEnable();Channels();}
        protected override void OnCanvasHierarchyChanged(){base.OnCanvasHierarchyChanged();Channels();}
        void Channels(){if(canvas)canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Channels();var rect=GetPixelAdjustedRect();float radius=Mathf.Min(rect.width,rect.height)*.5f+2;
            float extent=radius+padding;
            for(int i=0;i<4;i++)
            {
                var vertex=UIVertex.simpleVert;
                var p=new Vector2(i<2?-extent:extent,i==0||i==3?-extent:extent);
                vertex.position=rect.center+p;vertex.color=color;vertex.uv0=new Vector4(p.x,p.y,0,0);
                vertex.uv1=new Vector4(radius,amplitude,speed,thickness);vertex.uv2=new Vector4(phase,0,0,0);vh.AddVert(vertex);
            }
            vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
        }
    }
}
