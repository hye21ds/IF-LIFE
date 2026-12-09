Shader "IFLife/BoardNaturalTone" {
 Properties { _MainTex("Board",2D)="white"{} _Saturation("Saturation",Float)=0.88 _Exposure("Exposure",Float)=0.96 _Shoulder("Highlight compression",Float)=0.24 }
 SubShader { Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float _Saturation,_Exposure,_Shoulder;
   float4 frag(v2f_img input):SV_Target {
    float4 source=tex2D(_MainTex,input.uv);float luminance=dot(source.rgb,float3(0.2126,0.7152,0.0722));
    float3 color=lerp(luminance.xxx,source.rgb,_Saturation)*_Exposure;
    color=color/(1+_Shoulder*color);
    return float4(color,source.a);
   }
   ENDCG
  }
 }
}
