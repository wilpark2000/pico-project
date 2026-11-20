Shader "Body24/World Height Dots"
{
    Properties { _Color("Color",Color)=(1,1,1,1) _Pitch("World Dot Spacing",Float)=.012 _Radius("Dot Radius",Float)=.0017 _Axis("World Dot Axis",Vector)=(0,1,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct outputData { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float worldY:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            float4 _Color,_Axis; float _Pitch,_Radius;
            outputData vert(input v)
            {
                outputData o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.worldY=dot(mul(unity_ObjectToWorld,v.vertex).xyz,_Axis.xyz); return o;
            }
            float4 frag(outputData i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=float2((i.uv.y-.5)*.004,(frac(i.worldY/max(_Pitch,.0001)+.5)-.5)*_Pitch);
                float distance=length(p); float aa=max(fwidth(distance),.00005);
                return float4(_Color.rgb,_Color.a*(1-smoothstep(_Radius-aa,_Radius+aa,distance)));
            }
            ENDCG
        }
    }
}
