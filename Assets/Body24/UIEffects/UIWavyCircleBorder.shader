Shader "Body24/UI/Wavy Circle Border"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture",2D)="white"{}
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True"}
        Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata{float4 vertex:POSITION;float4 color:COLOR;float4 uv:TEXCOORD0;float4 shape:TEXCOORD1;float4 state:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct varying{float4 vertex:SV_POSITION;float4 color:COLOR;float2 p:TEXCOORD0;float4 shape:TEXCOORD1;float phase:TEXCOORD2;float2 local:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
            float4 _ClipRect;
            varying vert(appdata v)
            {
                varying o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.p=v.uv.xy;o.shape=v.shape;o.phase=v.state.x;o.local=v.vertex.xy;return o;
            }
            float4 frag(varying i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float angle=atan2(i.p.y,i.p.x);float time=_Time.y*i.shape.z+i.phase;
                float wave=(sin(angle*5+time)+.35*sin(angle*8-time*.73))*i.shape.y;
                float distance=abs(length(i.p)-(i.shape.x+wave));float aa=max(fwidth(distance),.35);
                float rim=1-smoothstep(i.shape.w*.5-aa,i.shape.w*.5+aa,distance);
                float glow=exp(-distance/2.7)*.22;
                float alpha=saturate(rim+glow)*i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha-.001);
                #endif
                return float4(i.color.rgb*alpha,alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
