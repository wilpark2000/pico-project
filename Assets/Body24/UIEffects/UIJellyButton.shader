Shader "Body24/UI/Jelly Button"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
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
            struct appdata
            {
                float4 vertex:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0;
                float4 shape:TEXCOORD1; float4 state:TEXCOORD2; float4 accent:TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct varying
            {
                float4 vertex:SV_POSITION; float4 color:COLOR; float4 uv:TEXCOORD0;
                float4 shape:TEXCOORD1; float4 state:TEXCOORD2; float4 accent:TEXCOORD3;
                float4 mask:TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;
            varying vert(appdata v)
            {
                varying o;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex); o.color=v.color; o.uv=v.uv;
                o.shape=v.shape; o.state=v.state; o.accent=v.accent;
                float2 pixel=o.vertex.w / max(abs(mul((float2x2)UNITY_MATRIX_P,_ScreenParams.xy)),.00001);
                float4 rect=clamp(_ClipRect,-2e10,2e10);
                o.mask=float4(v.vertex.xy*2-rect.xy-rect.zw,.25/(.25*float2(_UIMaskSoftnessX,_UIMaskSoftnessY)+abs(pixel)));
                return o;
            }
            float4 frag(varying i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float age=max(0,_Time.y-i.state.w);
                float impulse=sin(age*30)*exp(-age*9);
                float contact=max(i.state.x,i.state.y*.65);
                float2 p=i.uv.xy;
                float edgeWeight=pow(saturate(max(abs(p.x)/i.shape.x,abs(p.y)/i.shape.y)),4);
                float amplitude=min(i.shape.x,i.shape.y)*(.018*i.state.x+.045*impulse);
                p+=float2(sin(p.y*.075+_Time.y*4),sin(p.x*.065-_Time.y*3.4))*amplitude*edgeWeight;
                float2 q=abs(p)-(i.shape.xy-i.shape.z);
                float d=length(max(q,0))+min(max(q.x,q.y),0)-i.shape.z;
                float aa=max(fwidth(d),.35);
                float face=1-smoothstep(-aa,aa,d);
                float activity=max(contact,exp(-age*9));
                float strength=lerp(lerp(.045,.22,i.state.z),1.1,saturate(activity));
                strength+=i.uv.z;
                float rim=exp(-abs(d)/1.15);
                float glow=exp(-max(d,0)/3.5)*(1-face)*strength;
                // Fade to zero before the padded geometry's boundary.
                glow*=1-smoothstep(i.shape.w*.65,i.shape.w,max(d,0));
                float glowAlpha=saturate(glow*i.accent.a)*i.color.a;
                float faceAlpha=face*i.color.a;
                float3 faceRGB=i.color.rgb*(1+.05*sin(p.y*.015)) + i.accent.rgb*rim*(.13+strength*.55);
                float3 rgb=faceRGB*faceAlpha + i.accent.rgb*glowAlpha*1.6*(1-faceAlpha);
                float alpha=faceAlpha+glowAlpha*(1-faceAlpha);
                float4 output=float4(rgb,alpha);
                if(i.uv.w<.5)
                {
                    float outline=exp(-abs(d)/.85)*i.color.a;
                    output=float4(i.color.rgb*outline,outline);
                }
                #ifdef UNITY_UI_CLIP_RECT
                float2 mask=saturate((_ClipRect.zw-_ClipRect.xy-abs(i.mask.xy))*i.mask.zw);
                output*=mask.x*mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(output.a-.001);
                #endif
                return output;
            }
            ENDCG
        }
    }
    Fallback Off
}
