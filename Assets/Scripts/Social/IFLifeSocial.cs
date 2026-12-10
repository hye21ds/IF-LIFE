using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    int observedWalkSerial=-1,localWalkSeat;
    bool showWalkEffects;

    void NeighborhoodWalk(float x,float width){
        var s=game.s;
        if(observedWalkSerial!=s.serial){
            observedWalkSerial=s.serial;
            localWalkSeat=NextWalkSeat(0);
            showWalkEffects=false;
        }
        int seat=network?me:localWalkSeat;
        if(seat<0||seat>=s.players.Count)return;

        OneLine(new Rect(x,208,width,43),LifeGame.WalkTitle,29,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,258,width,27),WalkInvitation(),21,ink,true,TextAnchor.MiddleCenter);
        float cellWidth=(width-8)/2;
        for(int i=0;i<s.players.Count;i++){
            var bounds=new Rect(x+(i%2)*(cellWidth+8),294+(i/2)*40,cellWidth,35);
            DrawWalkSeat(bounds,i,seat);
        }
        string heading=network?"내 역할 고르기":s.players[seat].name+"의 역할 고르기";
        OneLine(new Rect(x+4,377,width-137,32),heading,23,ink,true);
        if(Button(new Rect(x+width-128,377,128,32),showWalkEffects?"목표 보기":"효과 보기",showWalkEffects))
            showWalkEffects=!showWalkEffects;
        for(int role=LifeGame.WalkGuide;role<=LifeGame.WalkRest;role++)
            DrawWalkChoice(new Rect(x,416+role*69,width,62),seat,role);

        OneLine(new Rect(x,635,width,26),"결과가 나오기 전에는 역할을 바꿀 수 있어요.",19,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,661,width,21),"시간이 끝나면 미선택은 쉬기로 진행합니다.",17,muted,false,TextAnchor.MiddleCenter);
        DecisionProgress(x,688,width,game.FinaleInputWindow(LifeGame.WalkChoiceSeconds));
    }

    int NextWalkSeat(int start){
        var s=game.s;
        for(int offset=0;offset<s.players.Count;offset++){
            int seat=(start+offset)%s.players.Count;
            if(s.players[seat].connected&&s.votes[seat]<0)return seat;
        }
        return start%s.players.Count;
    }

    void DrawWalkSeat(Rect bounds,int seat,int selected){
        var player=game.s.players[seat];
        Fill(bounds,seat==selected?new Color(.91f,.77f,.49f):new Color(.44f,.32f,.14f,.11f));
        if(seat==selected)Outline(bounds,1,muted);
        if(!network&&player.connected&&GUI.Button(bounds,new GUIContent("",player.name+"의 역할 고르기"),GUIStyle.none))
            localWalkSeat=seat;
        string name=player.name+(network&&seat==me?" · 나":"");
        OneLine(new Rect(bounds.x+8,bounds.y,bounds.width-102,bounds.height),name,18,ink,seat==selected);
        OneLine(new Rect(bounds.xMax-88,bounds.y,80,bounds.height),WalkSeatStatus(seat),18,muted,true,TextAnchor.MiddleRight);
    }

    string WalkInvitation(){
        var s=game.s;
        int guide=Array.IndexOf(s.votes,LifeGame.WalkGuide);
        int photo=Array.IndexOf(s.votes,LifeGame.WalkPhoto);
        if(guide>=0&&photo>=0)return "두 역할이 모였어요 · 함께 산책";
        if(guide>=0)return "길 안내 선택됨 · 사진 기록 1명 필요";
        if(photo>=0)return "사진 기록 선택됨 · 길 안내 1명 필요";
        return "길 안내와 사진 기록이 모이면 함께 산책해요.";
    }

    string WalkSeatStatus(int seat){
        var player=game.s.players[seat];
        int vote=game.s.votes[seat];
        return vote>=0?LifeGame.WalkRoleName(vote):player.connected?"미선택":"자동 휴식";
    }

    void DrawWalkChoice(Rect card,int seat,int role){
        var s=game.s;
        var player=s.players[seat];
        bool editable=player.connected&&s.remaining>0;
        bool selected=s.votes[seat]==role;
        bool paired=role!=LifeGame.WalkRest&&s.votes.Where((_,index)=>index!=seat).Contains(1-role);
        bool needed=paired&&!s.votes.Contains(role);
        var projected=game.PreviewWalkStats(player,role,paired);
        string effect=ShortCommunityEffect(game.PreviewWalkEffect(player,role,paired));
        string badge=selected?"선택됨":needed?"필요한 역할":paired?"함께할 수 있음":"";
        if(badge.Length==0&&role!=LifeGame.WalkRest){
            var together=game.PreviewWalkStats(player,role,true);
            var gains=together.Zip(projected,(after,before)=>after-before).ToArray();
            int extra=Array.FindIndex(gains,value=>value>0);
            if(extra>=0&&gains.Count(value=>value!=0)==1){
                string stat=extra==4?"관계":LifeGame.StatNames[extra];
                badge="협력 시 "+stat+" +"+gains[extra];
            }else badge=extra>=0?"협력 시 효과 변경":"짝이 맞으면 함께 산책";
        }
        string projection=showWalkEffects?effect:GoalChangeLabel(player,projected,includeGoalName:false);
        if(!showWalkEffects&&LifeGame.GoalPercentText(player)==LifeGame.GoalPercentText(player,projected)&&
            (!LifeGame.GoalMet(player)||!game.UsesStretchGoalRanking||
             LifeGame.StretchGoalPercentText(player)==LifeGame.StretchGoalPercentText(player,projected)))
            projection=effect=="변화 없음"?"목표 유지 · 변화 없음":"목표 유지 · "+effect;

        Frame(card,true);
        var body=new Rect(card.x+8,card.y+5,card.width-16,card.height-10);
        if(selected||needed)Fill(body,selected?new Color(.86f,.72f,.44f,.65f):new Color(.79f,.83f,.69f,.71f));
        if(editable&&card.Contains(Event.current.mousePosition))Outline(body,1,muted);
        OneLine(new Rect(card.x+19,card.y+4,card.width-176,29),LifeGame.WalkRoleName(role),25,ink,true);
        OneLine(new Rect(card.xMax-165,card.y+6,145,25),badge,19,muted,true,TextAnchor.MiddleRight);
        OneLine(new Rect(card.x+19,card.y+32,card.width-38,24),projection,21,ink);

        bool enabled=GUI.enabled;
        GUI.enabled=enabled&&editable;
        GUI.SetNextControlName("walk.role."+role);
        bool picked=GUI.Button(card,new GUIContent("",LifeGame.WalkRoleName(role)+" · "+effect),GUIStyle.none);
        GUI.enabled=enabled;
        if(!picked)return;
        bool wasUnselected=s.votes[seat]<0;
        Send("vote",role,player:seat);
        if(!network&&wasUnselected&&s.votes[seat]>=0)localWalkSeat=NextWalkSeat((seat+1)%s.players.Count);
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
