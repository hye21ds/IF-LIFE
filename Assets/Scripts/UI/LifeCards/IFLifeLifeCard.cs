using UnityEngine;

namespace IFLife {
// 인생 카드의 장식은 제공 이미지, 내용은 선택한 플레이어의 실시간 기록입니다.
public partial class IFLifeApp {
    Texture2D lifeCardReference;
    Rect lifeCardCanvas;
    Rect LifeCardRect(float x,float y,float w,float h){return new Rect(lifeCardCanvas.x+x/1536f*lifeCardCanvas.width,lifeCardCanvas.y+y/1024f*lifeCardCanvas.height,w/1536f*lifeCardCanvas.width,h/1024f*lifeCardCanvas.height);}
    void LifeCardCrop(Rect source,float x,float y,float w,float h){Crop(LifeCardRect(x,y,w,h),lifeCardReference,source);}
    void LifeCardBlank(float x,float y,float w,float h,bool dark=false){LifeCardCrop(dark?new Rect(502,91,3,66):new Rect(800,535,8,8),x,y,w,h);}
    void LifeCardText(float x,float y,float w,float h,string text,int size,Color color,bool bold=true){OneLine(LifeCardRect(x,y,w,h),text,Mathf.Max(12,Mathf.RoundToInt(size*lifeCardCanvas.width/1350f)),color,bold,TextAnchor.MiddleCenter);}
    void PlayerDetails(){
        if(inspectedPlayer<0||inspectedPlayer>=game.s.players.Count){inspectedPlayer=-1;return;}
        var p=game.s.players[inspectedPlayer];if(lifeCardReference==null)lifeCardReference=Resources.Load<Texture2D>("LifeCards/life-card-reference");
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.65f));lifeCardCanvas=new Rect(350,150,900,600);
        if(lifeCardReference==null){Frame(lifeCardCanvas,true);Txt(new Rect(430,230,740,80),p.name+"의 인생 카드",29,ink,true);Stats(p,new Rect(410,400,780,90));if(Button(new Rect(570,640,460,60),"도시로 돌아가기",true))inspectedPlayer=-1;return;}
        Image(lifeCardCanvas,lifeCardReference);
        LifeCardBlank(502,91,529,66,true);LifeCardText(505,89,524,70,p.name+"의 인생 카드",44,cream);
        LifeCardCrop(new Rect(507,207,3,48),508,207,315,48);LifeCardText(510,207,312,48,game.CareerOf(p)?.name??(string.IsNullOrEmpty(p.route)?"아직 정하지 않은 길":p.route),29,navy);
        LifeCardCrop(new Rect(1027,207,3,48),1027,207,236,48);
        LifeCardText(1028,207,233,48,LifeGame.Goals[Mathf.Clamp(p.goal,0,LifeGame.Goals.Length-1)],29,navy);
        LifeCardBlank(930,251,430,33);
        LifeCardText(931,250,428,34,game.UsesGoalRanking
            ?game.FinalGoalPercentText(p)+" · "+game.FinalGoalProgress(p)
            :LifeGame.GoalProgress(p),24,ink,false);
        LifeCardBlank(550,285,860,50);LifeCardText(550,285,860,50,"인생 성장도 "+LifeGame.Growth(p)+" / 100",26,navy);if(game.CareerOf(p)!=null)EventIcon(game.CareerOf(p).icon,LifeCardRect(415,205,55,55));
        Rect face=LifeCardRect(130,64,188,188);DrawCharacterPortrait(face,p.avatar,CharacterStageFor(p));

        for(int i=0;i<5;i++){
            float x=97+i*281.5f;LifeCardBlank(x,421,224,62);LifeCardText(x,420,224,62,p.stats[i].ToString(),46,navy);
            LifeCardCrop(new Rect(222,490,92,16),x,490,224,16);
            float progress=Mathf.Clamp01(p.stats[i]/100f);if(progress>0)LifeCardCrop(new Rect(97+i*281.5f,490,110,16),x,490,224*progress,16);
        }
        var featured=p.finalReview?System.Linq.Enumerable.FirstOrDefault(FinalReviewHighlights(p)):null;
        string memory=featured!=null?(string.IsNullOrEmpty(featured.choice)?featured.title:featured.choice):p.recent;
        LifeCardCrop(new Rect(1400,585,3,52),565,585,861,52);
        LifeCardText(566,583,857,56,string.IsNullOrEmpty(memory)?"아직 새로운 이야기를 기다리는 중입니다.":memory,27,ink,false);
        string activity=p.activities.Count==0?"기록된 공동 활동이 아직 없습니다.":p.activities[p.activities.Count-1];
        LifeCardCrop(new Rect(1400,713,3,53),567,713,860,53);LifeCardText(568,711,855,57,activity,27,ink,false);
        Rect back=LifeCardRect(446,841,647,112);if(back.Contains(Event.current.mousePosition))Fill(back,new Color(1,.85f,.42f,.07f));if(GUI.Button(back,new GUIContent("","도시로 돌아가기"),GUIStyle.none))inspectedPlayer=-1;
    }
}
}


