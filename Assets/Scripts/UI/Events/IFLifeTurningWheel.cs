using System;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D turningSkin,turningReference,turningDisk;
    int turningVisualSerial=-1,turningResultSound=-1,lastTurningTick=-1;float turningStarted,lastTurningTickTime=-10;
    static readonly int[] TurningSectors={1,2,3,0};
    Rect TurningRect(float x,float y,float w,float h){return new Rect(x*1600/1672f,y*900/941f,w*1600/1672f,h*900/941f);}
    void TurningText(float x,float y,float w,float h,string text,int size,Color color,bool bold=true){OneLine(TurningRect(x,y,w,h),text,size,color,bold,TextAnchor.MiddleCenter);}
    public static float TurningStopAngle(int index){return Mathf.Repeat((1-Mathf.Clamp(index,0,3))*90,360);}
    public static float TurningWheelAngle(int index,float progress){float t=Mathf.Clamp01(progress);return (1440+TurningStopAngle(index))*(1-Mathf.Pow(1-t,3));}
    public static int TurningPointerIndex(float angle){int quarter=((4-Mathf.RoundToInt(Mathf.Repeat(angle,360)/90))%4+4)%4;return TurningSectors[quarter];}
    public static Texture2D BuildTurningDisk(){
        const int size=1024;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="IF LIFE rotating turning wheel",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        Color[] tones={new Color(.62f,.18f,.18f),new Color(.97f,.66f,.20f),new Color(.27f,.43f,.23f),new Color(.16f,.40f,.62f)};
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=x-511.5f,dy=y-511.5f,radius=Mathf.Sqrt(dx*dx+dy*dy);if(radius>511)continue;
            float angle=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;float quarter=Mathf.Repeat(90-angle+45,360)/90;
            int sector=TurningSectors[Mathf.FloorToInt(quarter)%4];Color color=tones[sector]*Mathf.Lerp(.63f,1.13f,radius/511);color.a=1;
            float edge=Mathf.Min(quarter-Mathf.Floor(quarter),1-(quarter-Mathf.Floor(quarter)))*90*Mathf.Deg2Rad*radius;
            if(edge<4||radius>504)color=new Color(1,.83f,.40f);
            if(radius>509)color.a=Mathf.Clamp01(511-radius);
            pixels[y*size+x]=color;
        }
        texture.SetPixels32(pixels);texture.Apply();return texture;
    }
    void TurningReferenceIcon(int index,Rect target){
        Rect[] source={new Rect(344,387,71,63),new Rect(501,258,76,53),new Rect(650,386,84,64),new Rect(504,552,66,63)};
        if(turningReference!=null)GUI.DrawTextureWithTexCoords(target,turningReference,new Rect(source[index].x/1672,1-(source[index].y+source[index].height)/941,source[index].width/1672,source[index].height/941));
        else EventIcon(index==0?16:index==1?15:index==2?18:17,target);
    }
    public static Rect TurningWheelBounds(){
        var source=new Rect(275*1600/1672f,220*900/941f,522*1600/1672f,522*900/941f);float diameter=Mathf.Min(source.width,source.height);
        return new Rect(source.center.x-diameter/2,source.center.y-diameter/2,diameter,diameter);
    }
    public static Matrix4x4 TurningRotationMatrix(Matrix4x4 canvas,Rect wheel,float angle){
        Vector3 center=new Vector3(wheel.center.x,wheel.center.y,0);
        // Rotate in the game's logical canvas before applying viewport scale/letterboxing.
        return canvas*Matrix4x4.Translate(center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-center);
    }
    void DrawTurningDisk(float angle){
        if(turningDisk==null)turningDisk=BuildTurningDisk();Rect wheel=TurningWheelBounds();var matrix=GUI.matrix;
        GUI.matrix=TurningRotationMatrix(matrix,wheel,angle);Image(wheel,turningDisk);
        float[] xx={304,448,621,438},yy={379,249,378,548};
        for(int i=0;i<4;i++){
            TurningReferenceIcon(i,TurningRect(xx[i]+40,yy[i]+7,74,64));
            string title=game.careers.turnings[i].title;
            Txt(TurningRect(xx[i]-8,yy[i]+77,174,82),title,24,i==1?ink:cream,true,TextAnchor.MiddleCenter);
        }
        Circle(wheel.center.x,wheel.center.y,35,gold);Circle(wheel.center.x,wheel.center.y,29,new Color(.40f,.24f,.07f));
        OneLine(new Rect(wheel.center.x-32,wheel.center.y-34,64,68),"★",43,gold,true,TextAnchor.MiddleCenter);GUI.matrix=matrix;
        // The original pointer stays still while the coloured disk rotates underneath.
        if(turningSkin!=null)GUI.DrawTextureWithTexCoords(TurningRect(499,155,75,96),turningSkin,new Rect(499/1672f,1-251/941f,75/1672f,96/941f));
    }
    void TurningWheelScreen(){
        if(turningSkin==null)turningSkin=Resources.Load<Texture2D>("Turning/turning-wheel-skin");
        if(turningReference==null)turningReference=Resources.Load<Texture2D>("Turning/turning-wheel-reference");
        var s=game.s;var person=game.Current;bool result=s.phase=="roulette-result";
        if(result&&turningVisualSerial!=s.serial){turningVisualSerial=s.serial;turningStarted=Time.unscaledTime-Mathf.Clamp(8-s.remaining,0,8);lastTurningTick=-1;}
        float progress=result?Mathf.Clamp01((Time.unscaledTime-turningStarted)/3):0;bool spinning=result&&progress<1;
        float angle=result?TurningWheelAngle(s.turningIndex,progress):0;
        Fill(new Rect(0,0,1600,900),navy);if(turningSkin!=null)Image(new Rect(0,0,1600,900),turningSkin);
        TurningText(500,8,690,66,person.name+" · 인생의 전환점 룰렛",43,gold);
        TurningText(520,79,650,38,"인생 성장도 "+LifeGame.Growth(person)+" / 100 · "+(game.CareerOf(person)?.name??person.route),24,cream,false);
        DrawTurningDisk(angle);
        if(Event.current.type==EventType.Repaint&&spinning){int tick=Mathf.FloorToInt(angle/45);if(tick!=lastTurningTick&&Time.unscaledTime-lastTurningTickTime>.08f){lastTurningTick=tick;lastTurningTickTime=Time.unscaledTime;PlaySound("ui-click",.4f);}}
        if(result&&!spinning){
            if(Event.current.type==EventType.Repaint&&turningResultSound!=s.serial){turningResultSound=s.serial;PlaySound("stage-up",.6f);}
            var turning=game.careers.turnings[s.turningIndex];TurningReferenceIcon(s.turningIndex,TurningRect(1189,354,73,65));
            TurningText(1001,429,450,54,turning.title,29,gold);
            Txt(TurningRect(963,514,532,50),turning.description,21,cream,false,TextAnchor.MiddleCenter);
            string effect=person.history.LastOrDefault(h=>h.card==turning.id)?.effect??LifeGame.Effect(new Choice{delta=turning.delta});
            TurningText(968,565,523,32,effect,21,gold);
        }else {
            TurningText(1162,360,124,111,"?",88,gold);
            TurningText(960,523,539,58,spinning?"룰렛을 돌려 전환점을 확인하는 중…":"룰렛을 돌려 다음 이벤트를 결정하세요!",23,cream,false);
        }
        Rect action=TurningRect(957,649,529,104);bool enabled=MyTurn&&!spinning;
        if(enabled&&action.Contains(Event.current.mousePosition))Fill(action,new Color(1,.94f,.65f,.06f));
        TurningText(1140,666,308,65,!MyTurn?"친구의 차례":spinning?"돌아가는 중…":result?"확인 · 다음으로  ›":"룰렛 돌리기  ›",31,cream);
        bool old=GUI.enabled;GUI.enabled=old&&enabled;if(GUI.Button(action,new GUIContent("",result?"전환점 확인":"룰렛 돌리기"),GUIStyle.none)){PlaySound("ui-click",.5f);Send(result?"turning-next":"roulette");}GUI.enabled=old;
        string time=spinning?"룰렛이 멈추면 결과가 공개됩니다":Mathf.CeilToInt(s.remaining)+"초 · "+(MyTurn?"시간이 지나면 자동으로 진행됩니다":"현재 플레이어의 선택을 기다립니다");
        TurningText(645,874,450,35,time,17,cream,false);
    }
    void ReleaseTurningWheel(){if(turningDisk!=null)Destroy(turningDisk);}
}
}
