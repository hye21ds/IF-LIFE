Shader "IFLife/BoardNaturalTone" {
 Properties { _MainTex("Board",2D)="white"{} _Saturation("Saturation",Float)=0.76 _Exposure("Exposure",Float)=0.94 _Shoulder("Highlight compression",Float)=0.29 _LogoShoulder("Logo highlight compression",Float)=0.38 }
 SubShader { Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_TexelSize;float _Saturation,_Exposure,_Shoulder,_LogoShoulder;
   float cubic(float x){x=abs(x);return x<=1?1.5*x*x*x-2.5*x*x+1:x<2?-.5*x*x*x+2.5*x*x-4*x+2:0;}
   float4 boardSample(float2 uv){
    float2 pixel=uv*_MainTex_TexelSize.zw-.5,basePixel=floor(pixel),fraction=pixel-basePixel;float4 value=0;
    for(int y=-1;y<=2;y++)for(int x=-1;x<=2;x++)value+=tex2D(_MainTex,(basePixel+float2(x,y)+.5)*_MainTex_TexelSize.xy)*cubic(x-fraction.x)*cubic(y-fraction.y);
    return saturate(value);
   }
   float4 frag(v2f_img input):SV_Target {
    float4 source=boardSample(input.uv);float luminance=dot(source.rgb,float3(0.2126,0.7152,0.0722));
    // Soften the printed logotype without darkening the playable tiles.
    float2 logoOffset=(input.uv-float2(0.48,0.626))/float2(0.158,0.094);
    float logoWeight=1-smoothstep(0.42,1,length(logoOffset));
    float3 color=lerp(luminance.xxx,source.rgb,_Saturation)*_Exposure;
    color=color/(1+(_Shoulder+_LogoShoulder*logoWeight)*color);
    return float4(color,source.a);
   }
   ENDCG
  }
 }
}
