using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    public const int BoardDisplayScale=2;
    Texture2D balancedBoardArt;
    // One cached display texture; the supplied PNG and all board coordinates remain intact.
    public static Texture2D BuildBoardDisplay(Texture2D source,bool natural=true){
        if(source==null)return null;var shader=Resources.Load<Shader>("Board/BoardNaturalTone");
        if(shader==null||!shader.isSupported)return source;
        int width=source.width*BoardDisplayScale,height=source.height*BoardDisplayScale;
        var material=new Material(shader);var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
        var previous=RenderTexture.active;
        try {
            material.SetFloat("_Saturation",natural?.88f:1);material.SetFloat("_Exposure",natural?.96f:1);material.SetFloat("_Shoulder",natural?.24f:0);
            Graphics.Blit(source,target,material);RenderTexture.active=target;
            var result=new Texture2D(width,height,TextureFormat.RGBA32,false){name=natural?"IF LIFE natural board":"IF LIFE neutral board",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            result.ReadPixels(new Rect(0,0,width,height),0,0);result.Apply(false,false);return result;
        }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(material);}
    }
}
}
