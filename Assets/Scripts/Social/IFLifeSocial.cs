using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    void NeighborhoodWalk(float x,float width){
        var s=game.s;
        OneLine(new Rect(x,208,width,43),LifeGame.WalkTitle,29,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,252,width,25),"안내와 기록이 모이면 함께 산책해요.",19,ink,false,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,286,width,25),WalkInvitation(),18,muted,true,TextAnchor.MiddleCenter);

        if(network){
            float cellWidth=(width-8)/2;
            for(int i=0;i<s.players.Count;i++){
                var bounds=new Rect(x+(i%2)*(cellWidth+8),320+(i/2)*39,cellWidth,33);
                Fill(bounds,new Color(.44f,.32f,.14f,.11f));
                OneLine(new Rect(bounds.x+8,bounds.y,bounds.width-16,bounds.height),WalkSeatLabel(i),17,ink,i==me);
            }
            if(me>=0&&me<s.players.Count){
                OneLine(new Rect(x,414,width,28),"내 역할 고르기",20,ink,true);
                WalkRoleButtons(me,x,441,width,46,showBothEffects:true);
            }
        }else{
            for(int i=0;i<s.players.Count;i++){
                float y=310+i*83;
                OneLine(new Rect(x+4,y,width-8,20),WalkSeatLabel(i),17,ink,true);
                WalkRoleButtons(i,x,y+20,width,27,showBothEffects:false);
            }
        }

        OneLine(new Rect(x,644,width,22),"결과가 나오기 전에는 역할을 바꿀 수 있어요.",17,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,667,width,20),"시간이 끝나면 고르지 않은 사람은 쉽니다.",16,muted,false,TextAnchor.MiddleCenter);
        DecisionProgress(x,688,width,game.FinaleInputWindow(LifeGame.WalkChoiceSeconds));
    }

    string WalkInvitation(){
        var s=game.s;
        int guide=Array.IndexOf(s.votes,LifeGame.WalkGuide);
        int photo=Array.IndexOf(s.votes,LifeGame.WalkPhoto);
        if(guide>=0&&photo>=0)return "두 역할이 모였어요 · 함께 산책 준비 완료";
        if(guide>=0)return s.players[guide].name+" · 길 안내  /  사진 기록 1명 필요";
        if(photo>=0)return s.players[photo].name+" · 사진 기록  /  길 안내 1명 필요";
        return "혼자 산책해도 역할별 기본 효과를 받아요.";
    }

    string WalkSeatLabel(int seat){
        var player=game.s.players[seat];
        int vote=game.s.votes[seat];
        string state=vote>=0?LifeGame.WalkRoleName(vote):player.connected?"미선택":"자동 휴식";
        return player.name+(network&&seat==me?" · 나":"")+" · "+state;
    }

    void WalkRoleButtons(int seat,float x,float y,float width,float height,bool showBothEffects){
        var s=game.s;
        var player=s.players[seat];
        float cardWidth=(width-12)/3;
        bool editable=player.connected&&s.remaining>0;
        for(int i=LifeGame.WalkGuide;i<=LifeGame.WalkRest;i++){
            float left=x+i*(cardWidth+6);
            bool paired=i!=LifeGame.WalkRest&&s.votes.Where((_,index)=>index!=seat).Contains(1-i);
            bool needed=paired&&!s.votes.Contains(i);
            string label=LifeGame.WalkRoleName(i)+(needed?" · 필요":"");
            if(Button(new Rect(left,y,cardWidth,height),label,s.votes[seat]==i||needed,editable))Send("vote",i,player:seat);
            float effectY=y+height+2;
            if(showBothEffects){
                DrawWalkRoleProjection(left,effectY+5,cardWidth,i==LifeGame.WalkRest?"휴식 효과":"혼자",
                    game.PreviewWalkEffect(player,i,false));
                if(i!=LifeGame.WalkRest)
                    DrawWalkRoleProjection(left,effectY+65,cardWidth,"함께",game.PreviewWalkEffect(player,i,true));
            }else{
                string[] effects=WalkEffectLines(game.PreviewWalkEffect(player,i,paired));
                if(effects.Length==3)
                    Txt(new Rect(left+2,effectY,cardWidth-4,34),effects[0]+"\n"+effects[1]+"   "+effects[2],
                        15,ink,false,TextAnchor.MiddleCenter);
                else OneLine(new Rect(left+2,effectY,cardWidth-4,25),string.Join("   ",effects),15,ink,false,TextAnchor.MiddleCenter);
            }
        }
    }

    static string[] WalkEffectLines(string effect)=>ShortCommunityEffect(effect).Split(new[]{" · "},StringSplitOptions.None);

    void DrawWalkRoleProjection(float x,float y,float width,string title,string effect){
        OneLine(new Rect(x+2,y,width-4,20),title,16,muted,true,TextAnchor.MiddleCenter);
        string[] lines=WalkEffectLines(effect);
        for(int i=0;i<lines.Length;i++)
            OneLine(new Rect(x+2,y+21+i*17,width-4,18),lines[i],17,ink,false,TextAnchor.MiddleCenter);
    }

    void NeighborhoodWalkResult(float x,float width){
        var s=game.s;
        bool paired=s.communityParticipants.Length>0;
        OneLine(new Rect(x,207,width,42),LifeGame.WalkTitle,28,ink,true,TextAnchor.MiddleCenter);
        string result=paired?"길 안내와 사진 기록이 모였어요.":s.communityOutcomes.Any(outcome=>outcome.joined)?
            "각자 산책하거나 쉬어 갔어요.":"모두 쉬어 갔어요.";
        OneLine(new Rect(x+8,256,width-16,43),result,22,ink,true,TextAnchor.MiddleCenter);
        for(int i=0;i<s.communityOutcomes.Length;i++){
            var outcome=s.communityOutcomes[i];
            float y=316+i*73;
            Frame(new Rect(x,y,width,64),true);
            string role=outcome.automaticRest?"자동 휴식":LifeGame.WalkRoleName(outcome.role);
            OneLine(new Rect(x+12,y+5,width-24,26),s.players[i].name+(network&&i==me?" · 나":"")+" · "+role,19,ink,true);
            OneLine(new Rect(x+12,y+32,width-24,24),outcome.effect,18,ink);
        }
        DecisionClock(x,638,width,paired?"함께한 산책을 기록했어요":"다음 차례로 이어갑니다",LifeGame.SocialResultDuration);
    }
}
}
