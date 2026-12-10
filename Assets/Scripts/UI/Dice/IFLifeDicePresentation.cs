using UnityEngine;
namespace IFLife {
// 보드를 유지한 채 차례 패널에서 실제 굴림과 이동 결과를 표시합니다.
public partial class IFLifeApp {
    GUIStyle diceProgressFill;
    static readonly Rect DiceView=new Rect(1168,299,392,261.3333f);
    void DiceAnimationScreen(){
        var s=game.s;
        bool rolling=s.phase=="rolling"||diceAwaitingResult;
        Frame(new Rect(1140,138,448,576),true);
        OneLine(new Rect(1161,207,406,60),rolling?"주사위를 굴리는 중":"주사위 결과",34,ink,true,TextAnchor.MiddleCenter);
        Fill(DiceView,new Color(.11f,.18f,.23f));
        if(rolling){
            if(!reduceMotion&&diceTable?.Texture!=null)
                GUI.DrawTexture(DiceView,diceTable.Texture,ScaleMode.ScaleToFit,true);
            else EventIcon(4,new Rect(DiceView.center.x-44,DiceView.center.y-42,88,84));
            return;
        }

        bool twoDice=s.diceB>0;
        Dice(new Rect(DiceView.center.x-(twoDice?126:56),DiceView.center.y-56,112,112),s.diceA);
        if(twoDice)Dice(new Rect(DiceView.center.x+14,DiceView.center.y-56,112,112),s.diceB);
        int distance=Mathf.Max(0,VisibleMoveDestination-s.boardMoveFrom);
        string movement=distance<s.dice?"주사위 "+s.dice+" · "+distance+"칸 이동":distance+"칸 이동";
        OneLine(new Rect(1161,569,406,54),movement,37,ink,true,TextAnchor.MiddleCenter);
        string destination=BoardLayout.Names[BoardLayout.Index(VisibleMoveDestination)];
        OneLine(new Rect(1161,635,406,41),destination,24,muted,true,TextAnchor.MiddleCenter);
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



