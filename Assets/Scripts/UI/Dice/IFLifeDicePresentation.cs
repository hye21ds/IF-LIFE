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
        if(quickDicePresentation){DrawQuickDice(rolling);return;}
        if(dicePopupSkin==null)dicePopupSkin=Resources.Load<Texture2D>("Dice/UI/dice-plaza-skin");
        Fill(new Rect(0,0,1600,900),new Color(.005f,.01f,.025f,.80f));
        if(dicePopupSkin!=null)Image(new Rect(0,0,1600,900),dicePopupSkin);else Frame(new Rect(300,135,1000,670));
        Txt(new Rect(420,244,760,55),rolling?"주사위를 굴리는 중…":"주사위 결과",34,cream,true,TextAnchor.MiddleCenter);
        if(diceTable!=null&&diceTable.Texture!=null){
            for(int i=0;i<diceTable.Count;i++){
                Vector3 shadow=diceTable.GroundViewport(i);Vector2 point=new Vector2(DiceView.x+shadow.x*DiceView.width,DiceView.y+(1-shadow.y)*DiceView.height);
                if(point.y>355&&point.y<657){var previous=GUI.color;GUI.color=new Color(.02f,.01f,0,.30f);GUI.DrawTexture(new Rect(point.x-45,point.y-8,90,19),disc);GUI.color=previous;}
                // The plaza uses restrained contact shadows instead of orbit ribbons.
            }
            // 투명도를 유지하며 실제 주사위만 배경 위에 합성합니다.
            GUI.DrawTexture(DiceView,diceTable.Texture,ScaleMode.StretchToFill,true);
        }
        if(rolling){
            DrawDiceProgress(new Rect(371,683,807,31),DicePresentationProgress(diceTable==null?0:diceTable.Elapsed,false));
            OneLine(new Rect(360,746,830,43),"바닥에 닿아 완전히 멈추면 결과가 결정됩니다",21,cream,true,TextAnchor.MiddleCenter);
        }
        else{
            var banner=new Rect(480,628,640,101);
            Frame(banner,false,true);
            Frame(new Rect(banner.x+5,banner.y+5,banner.width-10,banner.height-10));
            DrawDiceResultGlints(banner);
            int distance=Mathf.Max(0,VisibleMoveDestination-game.s.boardMoveFrom);
            string movement=distance<game.s.dice?"마지막 칸까지 "+distance+"칸 이동합니다":"도시의 칸을 따라 이동합니다";
            OneLine(banner,game.s.dice+"칸",62,gold,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(360,746,830,43),movement,21,cream,true,TextAnchor.MiddleCenter);
        }
    }

    void DrawQuickDice(bool rolling){
        var panel=new Rect(354,278,442,261);
        Frame(panel,false,!rolling);
        if(rolling){
            OneLine(new Rect(panel.x+16,panel.y+11,panel.width-32,41),"주사위 굴리는 중",28,cream,true,TextAnchor.MiddleCenter);
            var tray=new Rect(panel.x+24,panel.y+58,panel.width-48,panel.height-78);
            Fill(tray,new Color(.10f,.16f,.22f));
            if(diceTable?.Texture!=null)GUI.DrawTexture(tray,diceTable.Texture,ScaleMode.ScaleToFit,true);
            return;
        }

        var s=game.s;
        bool twoDice=s.diceB>0;
        Dice(new Rect(panel.center.x-(twoDice?100:45),panel.y+41,90,90),s.diceA);
        if(twoDice)Dice(new Rect(panel.center.x+10,panel.y+41,90,90),s.diceB);
        int distance=Mathf.Max(0,VisibleMoveDestination-s.boardMoveFrom);
        string label=distance<s.dice?distance+"칸만 이동":distance+"칸 이동";
        OneLine(new Rect(panel.x+16,panel.y+145,panel.width-32,53),label,37,gold,true,TextAnchor.MiddleCenter);
        string destination=BoardLayout.Names[BoardLayout.Index(VisibleMoveDestination)];
        OneLine(new Rect(panel.x+16,panel.y+203,panel.width-32,30),destination,21,cream,false,TextAnchor.MiddleCenter);
    }

    void DrawDiceResultGlints(Rect banner){
        if(reduceMotion||Event.current.type!=EventType.Repaint)return;
        float progress=Mathf.Clamp01(1-(diceResultUntil-Time.unscaledTime)/DiceResultDuration);
        float opacity=Mathf.SmoothStep(0,1,progress*8)*(1-progress);
        float expansion=1-(1-progress)*(1-progress);
        var highlight=new Color(1f,.84f,.43f,opacity*.85f);
        float streak=Mathf.Lerp(60,320,expansion);
        Fill(new Rect(banner.center.x-streak*.5f,banner.y+5,streak,2),highlight);
        Fill(new Rect(banner.center.x-streak*.5f,banner.yMax-6,streak,2),highlight);
        for(int i=0;i<12;i++){
            float angle=(i+.3f)*2*Mathf.PI/12;
            var point=banner.center+new Vector2(Mathf.Cos(angle)*(banner.width*.36f+120*expansion),Mathf.Sin(angle)*(banner.height*.30f+34*expansion));
            DrawMotionGlint(point,(i%3==0?8:5)*(1-progress*.45f),highlight,opacity*.88f);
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



