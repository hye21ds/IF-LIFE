using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    void CharacterGrowthScreen(){
        int before=Mathf.Clamp(growthFromStage,0,5),after=Mathf.Clamp(growthToStage,0,5);
        Frame(new Rect(88,105,1424,688));
        OneLine(new Rect(125,126,1350,68),(before+1)+"단계  →  "+(after+1)+"단계 · 새로운 모습으로 성장!",36,gold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(150,209,1300,43),LifeGame.Stages[before]+"  →  "+LifeGame.Stages[after],25,cream,true,TextAnchor.MiddleCenter);
        Rule(130,271,1340);
        int count=game.s.positionProgress?1:game.s.players.Count;float width=1320f/Mathf.Max(1,count);
        for(int i=0;i<count;i++){
            var p=game.s.positionProgress?game.Current:game.s.players[i];float x=140+i*width;float cardWidth=width-20;
            Frame(new Rect(x,301,cardWidth,350),true);
            OneLine(new Rect(x+10,315,cardWidth-20,40),p.name,27,ink,true,TextAnchor.MiddleCenter);
            float pictureWidth=Mathf.Min(126,(cardWidth-66)/2),height=pictureWidth*1.5f;
            float center=x+cardWidth/2,y=377;
            CharacterImage(new Rect(center-27-pictureWidth,y,pictureWidth,height),CharacterArtwork.Body(p.avatar,before));
            float pulse=1+Mathf.Sin(Time.unscaledTime*4)*.018f;
            CharacterImage(new Rect(center+27-pictureWidth*(pulse-1)/2,y-height*(pulse-1),pictureWidth*pulse,height*pulse),CharacterArtwork.Body(p.avatar,after));
            DrawGrowthEffect(new Rect(center+23+pictureWidth*.5f-52,y+height*.46f-52,104,104));
            OneLine(new Rect(center-23,y+height*.40f,46,52),"→",36,new Color(.58f,.36f,.10f),true,TextAnchor.MiddleCenter);
            OneLine(new Rect(center-27-pictureWidth,y+height+12,pictureWidth,34),(before+1)+"단계 모습",19,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(center+27,y+height+12,pictureWidth,34),(after+1)+"단계 모습",19,ink,true,TextAnchor.MiddleCenter);
        }
        float progress=Mathf.Clamp01((Time.unscaledTime-growthStarted)/CharacterGrowthDuration);
        OneLine(new Rect(150,679,1300,39),game.s.positionProgress?game.Current.name+"의 모습이 바뀌었습니다 · 도착한 단계의 이야기가 이어집니다":"모두의 모습이 바뀌었습니다 · 곧 다음 단계가 시작됩니다",22,cream,true,TextAnchor.MiddleCenter);
        Frame(new Rect(420,741,760,20));Fill(new Rect(425,746,750*progress,10),gold);
    }
}
}
