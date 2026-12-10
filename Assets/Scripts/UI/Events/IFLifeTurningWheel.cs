using System;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D turningSkin,turningDisk,turningPointer;
    int turningVisualSerial=-1,turningResultSound=-1,lastTurningTick=-1;float turningStarted,lastTurningTickTime=-10;
    static readonly int[] TurningSectors={1,2,3,0};
    static readonly Color[] TurningSectorColors={new Color(.62f,.18f,.18f),new Color(.97f,.66f,.20f),new Color(.27f,.43f,.23f),new Color(.16f,.40f,.62f)};
    static readonly string[] TurningLegend={"경제 위기","새로운 배움","함께하는 사람","휴식"};
    Rect TurningRect(float x,float y,float w,float h){return new Rect(x*1600/1672f,y*900/941f,w*1600/1672f,h*900/941f);}
    void TurningText(float x,float y,float w,float h,string text,int size,Color color,bool bold=true){OneLine(TurningRect(x,y,w,h),text,size,color,bold,TextAnchor.MiddleCenter);}
    public static float TurningStopAngle(int index){return Mathf.Repeat((1-Mathf.Clamp(index,0,3))*90,360);}
    public static float TurningWheelAngle(int index,float progress){float t=Mathf.Clamp01(progress);return (1440+TurningStopAngle(index))*(1-Mathf.Pow(1-t,3));}
    public static int TurningPointerIndex(float angle){int quarter=((4-Mathf.RoundToInt(Mathf.Repeat(angle,360)/90))%4+4)%4;return TurningSectors[quarter];}
    public static Texture2D BuildTurningDisk(){
        const int size=1024;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="IF LIFE rotating turning wheel",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=x-511.5f,dy=y-511.5f,radius=Mathf.Sqrt(dx*dx+dy*dy);if(radius>511)continue;
            float angle=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;float quarter=Mathf.Repeat(90-angle+45,360)/90;
            int sector=TurningSectors[Mathf.FloorToInt(quarter)%4];Color color=TurningSectorColors[sector]*Mathf.Lerp(.63f,1.13f,radius/511);color.a=1;
            float edge=Mathf.Min(quarter-Mathf.Floor(quarter),1-(quarter-Mathf.Floor(quarter)))*90*Mathf.Deg2Rad*radius;
            if(edge<4||radius>504)color=new Color(1,.83f,.40f);
            if(radius>509)color.a=Mathf.Clamp01(511-radius);
            pixels[y*size+x]=color;
        }
        texture.SetPixels32(pixels);texture.Apply();return texture;
    }
    public static Texture2D BuildTurningPointer(){
        var texture=new Texture2D(64,96,TextureFormat.RGBA32,false){name="IF LIFE transparent turning pointer",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        for(int y=0;y<96;y++)for(int x=0;x<64;x++){
            float halfWidth=.5f+y/95f*31,edge=halfWidth-Mathf.Abs(x-31.5f);
            Color color=Color.Lerp(new Color(.76f,.40f,.07f),new Color(1,.85f,.43f),x/63f);
            if(edge<2)color=new Color(1,.88f,.55f);color.a=Mathf.Clamp01(edge+.5f);texture.SetPixel(x,y,color);
        }
        texture.Apply();return texture;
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
        Circle(wheel.center.x,wheel.center.y,35,gold);Circle(wheel.center.x,wheel.center.y,29,new Color(.40f,.24f,.07f));
        GUI.matrix=matrix;
        // Only a transparent gold tip is overlaid; no rectangular screenshot background.
        if(turningPointer==null)turningPointer=BuildTurningPointer();Image(TurningRect(512,194,48,60),turningPointer);
    }
    void DrawTurningLegend(int active){
        for(int i=0;i<TurningLegend.Length;i++){
            float x=898+i*165;
            Rect cell=TurningRect(x,164,155,45);
            Frame(cell,false,i==active);
            Rect swatch=TurningRect(x+12,178,15,15);
            Fill(swatch,TurningSectorColors[i]);
            Outline(swatch,1,new Color(1f,.83f,.4f,.85f));
            TurningText(x+36,168,111,37,TurningLegend[i],21,i==active?gold:cream);
        }
    }
    void TurningWheelScreen(){
        if(turningSkin==null)turningSkin=Resources.Load<Texture2D>("Turning/turning-wheel-skin");
        var s=game.s;var person=game.Current;bool result=s.phase=="roulette-result";
        if(!result){turningVisualSerial=-1;turningResultSound=-1;}
        bool animate=result&&s.turningResultSpin;
        if(animate&&turningVisualSerial!=s.serial){
            turningVisualSerial=s.serial;
            float elapsed=Mathf.Max(0,LifeGame.TurningReadSeconds+LifeGame.TurningSpinSeconds-s.remaining);
            turningStarted=Time.unscaledTime-elapsed;
            lastTurningTick=-1;
        }
        float progress=animate?Mathf.Clamp01((Time.unscaledTime-turningStarted)/LifeGame.TurningSpinSeconds):1;
        bool spinning=animate&&progress<1;
        float angle=!result?0:animate?TurningWheelAngle(s.turningIndex,progress):TurningStopAngle(s.turningIndex);
        Fill(new Rect(0,0,1600,900),navy);if(turningSkin!=null)Image(new Rect(0,0,1600,900),turningSkin);
        TurningText(478,8,728,66,person.name+(result&&!animate?" · 이번 판 공통 전환점":" · 인생의 전환점 룰렛"),43,gold);
        TurningText(520,79,650,38,"인생 성장도 "+LifeGame.Growth(person)+" / 100 · "+(game.CareerOf(person)?.name??person.route),24,cream,false);
        DrawTurningDisk(angle);
        DrawTurningLegend(result&&!spinning?s.turningIndex:-1);
        if(Event.current.type==EventType.Repaint&&spinning){int tick=Mathf.FloorToInt(angle/45);if(tick!=lastTurningTick&&Time.unscaledTime-lastTurningTickTime>.08f){lastTurningTick=tick;lastTurningTickTime=Time.unscaledTime;PlaySound("ui-click",.4f);}}
        if(result&&!spinning){
            if(animate&&Event.current.type==EventType.Repaint&&turningResultSound!=s.serial){turningResultSound=s.serial;PlaySound("stage-up",.6f);}
            if(animate&&!reduceMotion)DrawTurningReveal(s.turningIndex,Time.unscaledTime-turningStarted-LifeGame.TurningSpinSeconds);
            var turning=game.careers.turnings[s.turningIndex];
            TurningText(1001,380,450,92,turning.title,32,gold);
            Txt(TurningRect(963,510,532,46),turning.description,22,cream,false,TextAnchor.MiddleCenter);
            string effect=person.history.LastOrDefault(h=>h.card==turning.id)?.effect??LifeGame.Effect(new Choice{delta=turning.delta});
            TurningText(955,561,542,38,(MyTurn?"내 변화 · ":person.name+"의 변화 · ")+effect,23,gold);
        }else {
            TurningText(1162,360,124,111,"?",88,gold);
            TurningText(938,523,588,58,spinning?"이번 판의 공통 전환점을 뽑는 중…":"한 판에 한 번 뽑아 모두에게 적용합니다.",24,cream,false);
        }
        Rect action=TurningRect(957,649,529,104);bool enabled=MyTurn&&!spinning;
        if(enabled&&action.Contains(Event.current.mousePosition))Fill(action,new Color(1,.94f,.65f,.06f));
        TurningText(1140,666,308,65,!MyTurn?"친구의 차례":spinning?"돌아가는 중…":result?"확인 · 다음으로  ›":"룰렛 돌리기  ›",31,cream);
        bool old=GUI.enabled;GUI.enabled=old&&enabled;if(GUI.Button(action,new GUIContent("",result?"전환점 확인":"룰렛 돌리기"),GUIStyle.none)){PlaySound("ui-click",.5f);Send(result?"turning-next":"roulette");}GUI.enabled=old;
        string time=spinning?"룰렛이 멈추면 결과가 공개됩니다":Mathf.CeilToInt(s.remaining)+"초 · "+(MyTurn?"시간이 지나면 자동으로 진행됩니다":"현재 플레이어의 선택을 기다립니다");
        TurningText(645,874,450,35,time,17,cream,false);
    }

    void DrawTurningReveal(int index,float elapsed){
        if(Event.current.type!=EventType.Repaint||elapsed<0||elapsed>1.35f)return;
        var rect=TurningRect(952,340,548,156);
        float life=Mathf.Clamp01(elapsed/1.35f);
        float light=Mathf.Sin(life*Mathf.PI);
        Color tint=Color.Lerp(gold,TurningSectorColors[Mathf.Clamp(index,0,TurningSectorColors.Length-1)],.26f);
        tint.a=.52f*light;
        Outline(new Rect(rect.x-3-life*6,rect.y-3-life*5,rect.width+6+life*12,rect.height+6+life*10),2,tint);
        for(int i=0;i<6;i++){
            float x=rect.x+rect.width*(i%3+1)/4;
            float y=i<3?rect.y-5-life*12:rect.yMax+5+life*12;
            Circle(x+(i%3-1)*life*15,y,2.5f+(i%2),tint);
        }
    }

    void ReleaseTurningWheel(){if(turningDisk!=null)Destroy(turningDisk);if(turningPointer!=null)Destroy(turningPointer);}
}
}
