using System.Collections.Generic;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    bool boardMapShowsNames;
    Texture2D[] crispBoardIcons=new Texture2D[22];
    // Independent, high-resolution line pictograms. They do not sample enlarged bitmap icons.
    static readonly int[] boardIconKinds={0,1,2,3,4,5,6,7,8,7,9,8,10,11,7,7,7,12,13,14,18,16,17,15,2,18,8,13,19,20,2,11};
    public static string CrispTileName(int index){string name=BoardLayout.Names[BoardLayout.Index(index)];if(index==0)return "대학생활\nSTART";int space=name.LastIndexOf(' ');if(space>0)return name.Substring(0,space)+"\n"+name.Substring(space+1);return name.Length>3?name.Substring(0,name.Length/2)+"\n"+name.Substring(name.Length/2):name;}
    int DrawBoardMapTiles(Rect target,int currentTile){
        int hovered=-1;
        for(int tile=0;tile<BoardLayout.Count;tile++){
            Vector2 point=BoardScreenPoint(tile,target);
            float width=boardMapShowsNames?(tile==0?62:46):36;
            float height=boardMapShowsNames?34:26;
            Rect chip=new Rect(point.x-width/2,point.y+16,width,height);
            bool warning=BoardLayout.IsWarning(tile);
            bool onChip=GUI.enabled&&chip.Contains(Event.current.mousePosition);
            if(onChip)hovered=tile;
            bool highlighted=currentTile==tile||pinnedMapTile==tile||onChip;
            Color edge=warning?new Color(1,.67f,.24f):highlighted?gold:new Color(.52f,.66f,.73f);
            Fill(chip,highlighted?new Color(.29f,.19f,.075f,.99f):new Color(.025f,.055f,.10f,.98f));
            Outline(chip,highlighted?2:1,edge);
            Rect text=new Rect(chip.x+2,chip.y+1,chip.width-4,chip.height-2);
            if(boardMapShowsNames)Txt(text,warning?"이벤트":CrispTileName(tile),14,warning?edge:cream,true,TextAnchor.MiddleCenter);
            else OneLine(text,(warning?"? ":"")+tile,16,warning?edge:cream,true,TextAnchor.MiddleCenter);
            if(GUI.Button(chip,new GUIContent("",BoardLayout.Names[tile]),GUIStyle.none))pinnedMapTile=pinnedMapTile==tile?-1:tile;
        }
        return hovered>=0?hovered:pinnedMapTile;
    }
    void DrawBoardMapDetails(int tile){
        bool warning=BoardLayout.IsWarning(tile);
        Frame(new Rect(338,151,481,42));
        var original=GUI.color;
        GUI.color=warning?new Color(1,.67f,.24f):gold;
        GUI.DrawTexture(new Rect(355,160,24,24),CrispBoardIcon(boardIconKinds[tile]),ScaleMode.ScaleToFit,true);
        GUI.color=original;
        string detail=warning?"이벤트 · 사건 발생 또는 아이템 발견":tile==BoardLayout.Count-1?"노후 설계 · 마지막 칸":BoardLayout.Names[tile];
        OneLine(new Rect(391,156,417,32),tile+"번 "+detail,18,cream,true);
    }
    static float SegmentDistance(Vector2 p,Vector4 line){Vector2 a=new Vector2(line.x,line.y),b=new Vector2(line.z,line.w),ab=b-a;return Vector2.Distance(p,a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.00001f,ab.sqrMagnitude)));}
    Texture2D CrispBoardIcon(int kind){if(crispBoardIcons[kind]==null)crispBoardIcons[kind]=BuildCrispBoardIcon(kind);return crispBoardIcons[kind];}
    public static Texture2D BuildCrispBoardIcon(int kind,bool readable=false){
        var lines=new List<Vector4>();var circles=new List<Vector3>();
        System.Action<float,float,float,float> line=(a,b,c,d)=>lines.Add(new Vector4(a,b,c,d));
        System.Action<float,float,float,float> box=(x,y,w,h)=>{line(x,y,x+w,y);line(x+w,y,x+w,y+h);line(x+w,y+h,x,y+h);line(x,y+h,x,y);};
        System.Action<float,float,float> circle=(x,y,r)=>circles.Add(new Vector3(x,y,r));
        switch(kind){
         case 0:line(.1f,.6f,.5f,.85f);line(.5f,.85f,.9f,.6f);line(.9f,.6f,.5f,.35f);line(.5f,.35f,.1f,.6f);line(.25f,.5f,.25f,.27f);line(.25f,.27f,.75f,.27f);line(.75f,.27f,.75f,.5f);line(.9f,.6f,.9f,.2f);break;
         case 1:box(.1f,.2f,.8f,.6f);line(.5f,.2f,.5f,.8f);line(.18f,.65f,.4f,.6f);line(.6f,.6f,.82f,.65f);line(.18f,.5f,.4f,.45f);line(.6f,.45f,.82f,.5f);break;
         case 2:circle(.5f,.7f,.14f);circle(.2f,.62f,.1f);circle(.8f,.62f,.1f);line(.3f,.17f,.3f,.4f);line(.3f,.4f,.7f,.4f);line(.7f,.4f,.7f,.17f);line(.08f,.2f,.08f,.4f);line(.08f,.4f,.2f,.4f);line(.8f,.4f,.92f,.4f);line(.92f,.4f,.92f,.2f);break;
         case 3:case 4:box(.2f,.1f,.6f,.8f);for(int n=0;n<3;n++)line(.3f,.7f-n*.15f,.68f,.7f-n*.15f);if(kind==4){circle(.66f,.2f,.14f);line(.6f,.1f,.57f,0);line(.72f,.1f,.75f,0);}break;
         case 5:box(.13f,.3f,.74f,.5f);line(.25f,.3f,.25f,.13f);line(.25f,.13f,.45f,.3f);for(int n=0;n<3;n++)circle(.32f+n*.18f,.55f,-.035f);break;
         case 6:line(.5f,.1f,.5f,.9f);line(.15f,.7f,.85f,.7f);line(.85f,.7f,.72f,.83f);line(.85f,.7f,.72f,.57f);line(.85f,.38f,.15f,.38f);line(.15f,.38f,.28f,.5f);line(.15f,.38f,.28f,.26f);break;
         case 7:box(.1f,.18f,.8f,.55f);box(.35f,.73f,.3f,.15f);line(.1f,.5f,.9f,.5f);box(.44f,.43f,.12f,.12f);break;
         case 8:line(.5f,.92f,.05f,.12f);line(.05f,.12f,.95f,.12f);line(.95f,.12f,.5f,.92f);line(.5f,.65f,.5f,.38f);circle(.5f,.24f,-.035f);break;
         case 9:box(.3f,.48f,.4f,.35f);line(.3f,.55f,.5f,.3f);line(.7f,.55f,.5f,.3f);line(.5f,.3f,.5f,.14f);line(.25f,.12f,.75f,.12f);line(.3f,.75f,.12f,.75f);line(.12f,.75f,.18f,.5f);line(.18f,.5f,.32f,.5f);line(.7f,.75f,.88f,.75f);line(.88f,.75f,.82f,.5f);break;
         case 10:line(.15f,.15f,.85f,.85f);circle(.7f,.7f,.2f);line(.15f,.85f,.85f,.15f);line(.1f,.7f,.3f,.9f);break;
         case 11:line(.12f,.12f,.9f,.12f);for(int n=0;n<3;n++)box(.18f+n*.24f,.2f,.12f,.15f+n*.2f);line(.2f,.65f,.85f,.93f);break;
         case 12:circle(.5f,.5f,.38f);circle(.3f,.64f,.05f);circle(.52f,.75f,.05f);circle(.72f,.55f,.05f);circle(.45f,.3f,.07f);break;
         case 13:box(.36f,.12f,.28f,.76f);box(.12f,.36f,.76f,.28f);break;
         case 14:line(.15f,.8f,.5f,.94f);line(.5f,.94f,.85f,.8f);line(.85f,.8f,.78f,.3f);line(.78f,.3f,.5f,.08f);line(.5f,.08f,.22f,.3f);line(.22f,.3f,.15f,.8f);line(.32f,.52f,.46f,.35f);line(.46f,.35f,.7f,.67f);break;
         case 15:line(.05f,.86f,.2f,.86f);line(.2f,.86f,.32f,.3f);line(.32f,.3f,.82f,.3f);line(.25f,.72f,.93f,.72f);line(.93f,.72f,.83f,.42f);line(.83f,.42f,.3f,.42f);circle(.37f,.16f,.06f);circle(.77f,.16f,.06f);break;
         case 16:box(.2f,.1f,.6f,.8f);box(.3f,.65f,.4f,.12f);for(int x=0;x<3;x++)for(int y=0;y<2;y++)circle(.34f+x*.16f,.3f+y*.16f,-.025f);break;
         case 17:line(.5f,.93f,.2f,.48f);line(.2f,.48f,.2f,.25f);line(.2f,.25f,.5f,.1f);line(.5f,.1f,.8f,.25f);line(.8f,.25f,.8f,.48f);line(.8f,.48f,.5f,.93f);break;
         case 18:line(.08f,.55f,.5f,.93f);line(.5f,.93f,.92f,.55f);box(.22f,.12f,.56f,.5f);box(.44f,.12f,.16f,.3f);break;
         case 19:box(.1f,.2f,.8f,.55f);box(.24f,.75f,.24f,.12f);circle(.52f,.47f,.18f);break;
         case 20:line(.1f,.5f,.9f,.5f);line(.5f,.12f,.5f,.9f);line(.1f,.5f,.5f,.7f);line(.9f,.5f,.5f,.7f);line(.35f,.18f,.65f,.18f);break;
        }
        const int size=128;var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            var point=new Vector2((x+.5f)/size,(y+.5f)/size);float alpha=0;
            foreach(var segment in lines)alpha=Mathf.Max(alpha,Mathf.Clamp01(.5f+(.027f-SegmentDistance(point,segment))*size));
            foreach(var c in circles){float distance=Vector2.Distance(point,new Vector2(c.x,c.y));float edge=c.z<0?distance+c.z:Mathf.Abs(distance-c.z)-.027f;alpha=Mathf.Max(alpha,Mathf.Clamp01(.5f-edge*size));}
            pixels[y*size+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
        }
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Crisp board pictogram "+kind,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};texture.SetPixels32(pixels);texture.Apply(false,!readable);return texture;
    }
    void ReleaseBoardIcons(){foreach(var texture in crispBoardIcons)if(texture!=null)Destroy(texture);}
}
}
