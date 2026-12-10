using UnityEngine;
namespace IFLife {
// 장식 배경과 실제 물리 주사위를 분리해서 표시합니다.
public partial class IFLifeApp {
    Texture2D dicePopupSkin;
    GUIStyle diceProgressFill;
    static readonly Rect DiceView=new Rect(355,192,850,566.6667f);
    public static float DicePresentationProgress(float elapsed,bool settled){return settled?1:Mathf.Clamp(.94f*(1-Mathf.Exp(-Mathf.Max(0,elapsed)/1.75f)),0,.94f);}
    void DiceAnimationScreen(){
        bool rolling=game.s.phase=="rolling"||diceAwaitingResult;
        if(dicePopupSkin==null)dicePopupSkin=Resources.Load<Texture2D>("Dice/UI/dice-plaza-skin");
        Fill(new Rect(0,0,1600,900),new Color(.005f,.01f,.025f,.80f));
        if(dicePopupSkin!=null)Image(new Rect(0,0,1600,900),dicePopupSkin);else Frame(new Rect(300,135,1000,670));
        Txt(new Rect(420,244,760,55),rolling?"두 개의 주사위를 굴리는 중…":"두 주사위의 결과",34,cream,true,TextAnchor.MiddleCenter);
        if(diceTable!=null&&diceTable.Texture!=null){
            for(int i=0;i<2;i++){
                Vector3 shadow=diceTable.GroundViewport(i);Vector2 point=new Vector2(DiceView.x+shadow.x*DiceView.width,DiceView.y+(1-shadow.y)*DiceView.height);
                if(point.y>355&&point.y<657){var previous=GUI.color;GUI.color=new Color(.02f,.01f,0,.30f);GUI.DrawTexture(new Rect(point.x-45,point.y-8,90,19),disc);GUI.color=previous;}
                // The plaza uses restrained contact shadows instead of orbit ribbons.
            }
            // 투명도를 유지하며 실제 주사위만 배경 위에 합성합니다.
            GUI.DrawTexture(DiceView,diceTable.Texture,ScaleMode.StretchToFill,true);
        }
        DrawDiceProgress(new Rect(371,683,807,31),DicePresentationProgress(diceTable==null?0:diceTable.Elapsed,!rolling));
        if(rolling)OneLine(new Rect(360,746,830,43),"바닥에 닿아 완전히 멈추면 결과가 결정됩니다",21,cream,true,TextAnchor.MiddleCenter);
        else { Frame(new Rect(350,385,900,130),false,true);Frame(new Rect(355,390,890,120));OneLine(new Rect(375,394,850,112),game.s.dice+"칸으로 이동",68,gold,true,TextAnchor.MiddleCenter);OneLine(new Rect(360,746,830,43),game.s.boardMoveTo-game.s.boardMoveFrom<game.s.dice?"단계 마지막 칸에서 멈춥니다 · 실제 "+(game.s.boardMoveTo-game.s.boardMoveFrom)+"칸 이동":"도시의 칸을 따라 이동합니다",21,cream,true,TextAnchor.MiddleCenter); }
    }
    void DiceOrbit(Vector3 viewport,int index){
        if(viewport.z<=0)return;Vector2 center=new Vector2(DiceView.x+viewport.x*DiceView.width,DiceView.y+(1-viewport.y)*DiceView.height);float phase=Time.unscaledTime*2.3f+index*Mathf.PI;
        for(int i=0;i<32;i++){
            float angle=phase-i*.055f;Vector2 point=center+new Vector2(Mathf.Cos(angle)*76,Mathf.Sin(angle)*31);
            if(point.x<350||point.x>1250||point.y<350||point.y>655)continue;
            float alpha=(1-i/32f)*.65f;Circle(point.x,point.y,i<3?3.2f:1.7f,new Color(1,.72f,.20f,alpha));if(i==0)Circle(point.x,point.y,1.7f,new Color(1,1,.87f,.9f));
        }
    }
    void DrawDiceProgress(Rect r,float value){
        Frame(r);if(diceProgressFill==null){
            var tex=new Texture2D(128,32,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
            for(int y=0;y<32;y++)for(int x=0;x<128;x++){
                float dx=Mathf.Max(Mathf.Abs(x-63.5f)-48,0),dy=y-15.5f,d=15.5f-Mathf.Sqrt(dx*dx+dy*dy);
                Color c=Color.Lerp(new Color(.88f,.46f,.05f),new Color(1,.94f,.59f),Mathf.Sin(y/31f*Mathf.PI));if(d<2)c=new Color(1,.94f,.68f);if(d<0)c=Color.clear;tex.SetPixel(x,y,c);
            }
            tex.Apply();diceProgressFill=new GUIStyle{normal={background=tex},border=new RectOffset(16,16,15,15)};
        }
        if(value>0&&Event.current.type==EventType.Repaint)diceProgressFill.Draw(new Rect(r.x+4,r.y+4,(r.width-8)*Mathf.Clamp01(value),r.height-8),GUIContent.none,false,false,false,false);
    }
}
}



