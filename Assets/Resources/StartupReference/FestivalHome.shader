Shader "UI/PinPopFestivalHome" {
 Properties {
  [PerRendererData] _MainTex ("Sprite",2D)="white" {}
  _Color ("Tint",Color)=(1,1,1,1)
  _Clock ("Animation clock",Float)=0
  _Motion ("Flag motion",Float)=1
  _TitleMotion ("Title motion",Float)=0
  _StencilComp ("Stencil comparison",Float)=8
  _Stencil ("Stencil ID",Float)=0
  _StencilOp ("Stencil operation",Float)=0
  _StencilWriteMask ("Stencil write mask",Float)=255
  _StencilReadMask ("Stencil read mask",Float)=255
  _ColorMask ("Color mask",Float)=15
 }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;};
   sampler2D _MainTex;fixed4 _Color;float4 _ClipRect;float _Clock,_Motion,_TitleMotion;
   v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
   float coverage(float3 c){float cyan=smoothstep(.35,.49,c.g)*smoothstep(.13,.27,c.b-c.r);float warm=smoothstep(.36,.57,c.r)*smoothstep(.05,.19,c.r-c.b);return max(cyan,warm);}
   fixed4 frag(v2f i):SV_Target {
    float2 uv=i.uv;fixed4 rest=tex2D(_MainTex,uv);
    float x=uv.x*830,y=(1-uv.y)*1895,arch=uv.x*2-1,below=y-(255-47*arch*arch);
    float weight=smoothstep(5,43,below)*(1-smoothstep(49,69,below))*_Motion;
    float wave=sin(3.1*_Clock+.017*x+.075*below),ripple=sin(4.6*_Clock-.022*x+.10*below),fold=sin(3.7*_Clock+.021*x-.042*below);
    float2 moved=uv+float2((6.5*wave+2*ripple)/830,-(1.7*fold+.75*ripple)/1895)*weight;
    fixed4 cloth=tex2D(_MainTex,moved);float affected=max(coverage(rest.rgb),coverage(cloth.rgb))*weight;
    cloth.rgb*=1+.025*cos(3.1*_Clock+.017*x+.075*below)*weight;
    fixed4 color=lerp(rest,cloth,affected);
    float logoArea=smoothstep(390,425,y)*(1-smoothstep(650,680,y))*smoothstep(45,75,x)*(1-smoothstep(750,785,x));
    float gold=smoothstep(.12,.28,rest.r-rest.b)*smoothstep(.32,.48,rest.g);
    float pink=smoothstep(.12,.3,rest.r-rest.g)*smoothstep(.24,.43,rest.b);
    float logoMask=logoArea*max(gold,pink)*_TitleMotion;
    float2 titleUv=uv+float2(sin(_Clock*2.7+x*.016+y*.01)*3.2/830,-cos(_Clock*2.4+x*.012)*2.1/1895)*logoMask;
    fixed4 title=tex2D(_MainTex,titleUv);
    color.rgb=lerp(color.rgb,title.rgb,logoMask*.7);
    float glint=pow(max(0,sin(_Clock*1.8-x*.023-y*.009)),16)*logoMask;
    color.rgb+=glint*.13;
    color*=i.color;
    #ifdef UNITY_UI_CLIP_RECT
    color.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
    #endif
    return color;
   }
   ENDCG
  }
 }
}
