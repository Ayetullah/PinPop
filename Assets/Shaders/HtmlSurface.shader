Shader "PinPop/HTML Surface" {
Properties { _Color("Color",Vector)=(1,1,1,1) _MainTex("Texture",2D)="white"{} _Glossiness("Smoothness",Range(0,1))=.5 _Metallic("Metal",Range(0,1))=0 _VertexColors("Vertex colors",Float)=0 _Cull("Cull",Float)=2 [HideInInspector] _TableFinish("Table finish",Float)=0 }
SubShader { Tags{"RenderType"="Opaque"} Cull [_Cull]
CGPROGRAM
#pragma surface surf Standard fullforwardshadows vertex:vert finalcolor:referenceFog nofog
#pragma target 3.0
sampler2D _MainTex; fixed4 _Color; half _Glossiness,_Metallic; float _VertexColors,_TableFinish;
struct Input { float facing:VFACE;float3 worldPos;float2 uv_MainTex; float4 color:COLOR; float3 localPoint; };
void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o);o.color=v.color;o.localPoint=v.vertex.xyz; }
void referenceFog(Input IN,SurfaceOutputStandard o,inout fixed4 color){float depth=-mul(UNITY_MATRIX_V,float4(IN.worldPos,1)).z;float fog=saturate((depth-38)/62);color.rgb=lerp(color.rgb,float3(.5457,.6867,.6724),fog);}
void surf(Input IN,inout SurfaceOutputStandard o){
 fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
 if(_VertexColors>.5)c*=IN.color;
 float3 p=IN.localPoint;
 float smoothness=_Glossiness;
 if(_TableFinish>.5&&_TableFinish<1.5){
  float2 q=abs(p.xz)-float2(3.88,4.44);
  float edgeDistance=.38-(length(max(q,0))+min(max(q.x,q.y),0));
  float rim=1-smoothstep(.012,.095,abs(edgeDistance-.045));
  float top=smoothstep(.135,.199,p.y);
  float plank=p.x*3.5+.43;
  float seam=1-smoothstep(.012,.05,abs(frac(plank)-.5));
  float grain=sin(p.x*41+sin(p.z*1.3+p.x*2.3)*.75)*.016
             +sin(p.x*13+p.z*.36)*.018;
  float light=saturate(.6-.10*p.x+.028*p.z);
  c.rgb*=lerp(float3(.89,.83,.76),float3(1.06,1.03,.97),light);
  c.rgb*=1+top*(grain-seam*.042);
  c.rgb=lerp(c.rgb,float3(1,.79,.48),rim*top*(.22+.28*light));
  smoothness=lerp(.35,.54,top);
 }else if(_TableFinish>1.5){
  float lip=smoothstep(.09,.21,p.y);
  c.rgb*=lerp(.67,1.1,lip);
 }
 o.Normal=float3(0,0,IN.facing>=0?1:-1);
 o.Albedo=c.rgb;o.Metallic=_Metallic;o.Smoothness=smoothness;o.Alpha=1;
}
ENDCG
} FallBack "Standard"
}
