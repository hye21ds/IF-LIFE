using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D festivalArtwork;
    int festivalRevisionSeat=-1;
    int festivalSelectionSerial=-1;
    Texture2D FestivalArtwork{
        get{
            if(festivalArtwork==null)festivalArtwork=Resources.Load<Texture2D>("Events/neighborhood-festival");
            return festivalArtwork;
        }
    }

    bool FinaleSettlementVisible=>game.FestivalActive||game.s.phase=="retirement";

    int ActiveFinaleSeat(bool retirement){
        if(network)return Mathf.Clamp(me,0,game.s.players.Count-1);
        if(!retirement&&festivalSelectionSerial!=game.s.serial){
            festivalSelectionSerial=game.s.serial;
            festivalRevisionSeat=-1;
        }
        for(int i=0;i<game.s.players.Count;i++){
            if(game.s.players[i].connected&&(retirement?!game.RetirementReady(i):FestivalVote(i)<0))return i;
        }
        if(!retirement&&game.s.festivalRevising){
            if(festivalRevisionSeat>=0&&festivalRevisionSeat<game.s.players.Count&&game.s.players[festivalRevisionSeat].connected)
                return festivalRevisionSeat;
            return game.s.players.FindIndex(player=>player.connected);
        }
        return -1;
    }

    int FestivalVote(int seat){
        var votes=game.s.votes;
        return votes!=null&&seat<votes.Length?votes[seat]:-1;
    }

    void DrawFinaleSettlement(){
        var state=game.s;
        bool retirement=state.phase=="retirement";
        bool result=state.phase=="social-result";
        int seat=ActiveFinaleSeat(retirement);
        var scene=new Rect(18,83,982,627);
        var sheet=new Rect(1016,83,566,627);
        DrawFinaleScene(scene,retirement,result,seat);
        Frame(sheet,true);
        if(retirement)DrawRetirementSheet(sheet,seat);
        else if(result)DrawFestivalSummary(sheet);
        else DrawFestivalChoices(sheet,seat);
    }

    void DrawFinaleScene(Rect scene,bool retirement,bool result,int seat){
        var state=game.s;
        Fill(scene,EndingInk);
        var artwork=FestivalArtwork;
        if(artwork!=null)GUI.DrawTexture(scene,artwork,ScaleMode.ScaleAndCrop,false);
        Fill(scene,new Color(.035f,.05f,.10f,.31f));
        Outline(scene,1,new Color(.66f,.52f,.29f));
        if(result&&state.festivalSucceeded&&!reduceMotion)DrawFestivalGlints(scene);
        Fill(new Rect(scene.x+28,scene.y+24,scene.width-56,151),new Color(.037f,.059f,.11f,.92f));
        var title=new Rect(scene.x+51,scene.y+48,scene.width-102,62);
        OneLine(title,retirement?"노후 설계":"동네 문화제",47,cream,true);
        OneLine(new Rect(title.x,scene.y+121,title.width,33),retirement
            ?"모두의 선택이 모이면 이번 판의 점수가 정해집니다."
            :result?(state.festivalSucceeded?"두 역할이 모여 문화제가 열렸어요.":"작은 모임으로 마무리했어요.")
            :"장터와 무대에 한 사람씩 모이면 문화제가 열려요.",22,EndingGold,true);

        float spacing=Mathf.Min(212,(scene.width-112)/state.players.Count);
        for(int i=0;i<state.players.Count;i++){
            var person=state.players[i];
            float center=scene.center.x+(i-(state.players.Count-1)/2f)*spacing;
            float foot=scene.y+460;
            DrawEndingActor(person,5,center,foot,207);
            if(person.reactionUntil>0){
                var reaction=new Rect(center+36,foot-155,37,37);
                Frame(reaction,true);
                CharacterImage(new Rect(reaction.x+5,reaction.y+5,27,27),CharacterArtwork.Reaction(person.reaction));
            }
            var label=new Rect(center-spacing/2+5,foot+18,spacing-10,84);
            Frame(label,false,i==seat&&!result);
            OneLine(new Rect(label.x+9,label.y+9,label.width-18,34),person.name,23,cream,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(label.x+9,label.y+46,label.width-18,29),FinaleSeatStatus(i,retirement,result),17,
                person.connected?EndingGold:faint,false,TextAnchor.MiddleCenter);
            if(!network&&!retirement&&!result&&state.festivalRevising&&person.connected&&
                GUI.Button(label,new GUIContent("",person.name+" 역할 바꾸기"),GUIStyle.none))
                festivalRevisionSeat=i;
        }
    }

    void DrawFestivalGlints(Rect scene){
        if(Event.current.type!=EventType.Repaint)return;
        float progress=(LifeGame.SocialResultDuration-game.s.remaining)/1.15f;
        if(progress<0||progress>=1)return;
        float strength=Mathf.Sin(progress*Mathf.PI)*.76f;
        for(int i=0;i<12;i++){
            float x=scene.x+scene.width*(.14f+Mathf.Repeat(i*.219f,1)*.72f);
            float y=scene.y+292+Mathf.Repeat(i*.317f,1)*155-progress*62;
            DrawMotionGlint(new Vector2(x,y),i%3==0?8:5,EndingGold,strength);
        }
    }

    string FinaleSeatStatus(int seat,bool retirement,bool result){
        if(!game.s.players[seat].connected)return "기본 선택";
        if(retirement)return game.RetirementReady(seat)?"선택 완료":"고르는 중";
        int choice=result&&seat<game.s.communityOutcomes.Length?game.s.communityOutcomes[seat].role:FestivalVote(seat);
        if(choice>=0)return LifeGame.FestivalRoleName(choice);
        int intent=game.FestivalIntentFor(seat);
        return intent==LifeGame.FestivalUndecided?"역할 고르는 중":"희망 · "+LifeGame.FestivalRoleName(intent);
    }

    void DrawFestivalChoices(Rect sheet,int seat){
        var s=game.s;
        float x=sheet.x+24,w=sheet.width-48;
        bool market=Array.IndexOf(s.votes,LifeGame.FestivalMarket)>=0;
        bool stage=Array.IndexOf(s.votes,LifeGame.FestivalStage)>=0;
        string missing=market&&stage?"필요한 역할이 모두 모였어요":
            market?"무대·안내가 필요해요":stage?"장터 운영이 필요해요":"두 역할을 나눠 맡아 보세요";
        string heading=seat>=0?s.players[seat].name+(s.festivalRevising?" 님의 역할 조정":" 님의 역할"):"모두의 역할을 정하는 중";
        OneLine(new Rect(x,109,w,50),heading,31,ink,true);
        OneLine(new Rect(x,164,w,30),missing,20,muted,true);
        Rule(x,211,w);
        if(seat>=0){
            var person=s.players[seat];
            int intent=game.FestivalIntentFor(seat);
            int vote=FestivalVote(seat);
            for(int role=0;role<3;role++){
                float y=231+role*100;
                var box=new Rect(x,y,w,88);
                bool missingRole=(market&&!stage&&role==LifeGame.FestivalStage)||
                    (stage&&!market&&role==LifeGame.FestivalMarket);
                bool myIntent=vote<0&&intent==role;
                Fill(box,missingRole||myIntent?new Color(.96f,.89f,.70f):new Color(.92f,.87f,.76f));
                Outline(box,1,missingRole||myIntent?gold:new Color(.67f,.55f,.34f));
                OneLine(new Rect(x+15,y+5,w-191,28),LifeGame.FestivalRoleName(role)+(myIntent?" · 내 희망":""),22,ink,true);
                OneLine(new Rect(x+15,y+35,w-186,23),game.PreviewFestivalEffect(person,role),17,muted);
                bool canVote=game.CanVoteFestival(seat,role);
                if(canVote)OneLine(new Rect(x+15,y+60,w-186,23),GoalChangeLabel(person,game.PreviewFestivalStats(person,role)),17,ink,true);
                bool chosen=vote==role;
                if(Button(new Rect(x+w-156,y+21,138,46),chosen?"선택함":myIntent?"희망 확정":missingRole?"필요한 역할":"이 역할",chosen||missingRole||myIntent,
                    !chosen&&canVote))Send("vote",role,player:seat);
            }
            if(network){
                bool canSuggest=Time.unscaledTime-lastChat>=2;
                if(Button(new Rect(x,544,w/2-5,43),"장터 운영 제안",false,canSuggest))
                    SendFestivalSuggestion("장터 운영에 한 명 더 필요해요.");
                if(Button(new Rect(x+w/2+5,544,w/2-5,43),"무대·안내 제안",false,canSuggest))
                    SendFestivalSuggestion("무대·안내에 한 명 더 필요해요.");
            }
        }
        var latest=s.conversation.LastOrDefault(entry=>entry.kind=="chat"&&
            (entry.text=="장터 운영에 한 명 더 필요해요."||entry.text=="무대·안내에 한 명 더 필요해요."));
        string instructions=s.festivalRevising?(!network?"이름을 눌러 역할을 바꿔 보세요.":"역할을 맞출 시간이 한 번 더 열렸어요."):
            "역할 효과는 문화제가 열리면 적용돼요. 미선택은 쉬기로 진행합니다.";
        string note=latest==null?instructions:
            latest.playerName+" · "+latest.text;
        Txt(new Rect(x,598,w,44),note,17,muted);
        DecisionClock(x,652,w,s.festivalRevising?"역할을 다시 맞출 시간":"역할을 고르는 시간",game.FinaleInputWindow(
            s.festivalRevising?LifeGame.FestivalRevisionSeconds:LifeGame.FestivalChoiceSeconds));
    }

    void SendFestivalSuggestion(string text){
        lastChat=Time.unscaledTime;
        Send("chat",text:text);
    }

    void DrawFestivalSummary(Rect sheet){
        var s=game.s;
        float x=sheet.x+24,w=sheet.width-48;
        OneLine(new Rect(x,115,w,55),s.festivalSucceeded?"문화제 준비 완료":"동네에서 잠시 쉬었어요",31,ink,true);
        Rule(x,195,w);
        for(int i=0;i<s.players.Count&&i<s.communityOutcomes.Length;i++){
            var outcome=s.communityOutcomes[i];
            float y=218+98*i;
            Fill(new Rect(x,y,w,82),new Color(.92f,.87f,.76f));
            OneLine(new Rect(x+15,y+8,w-30,36),s.players[i].name+" · "+LifeGame.FestivalRoleName(outcome.role),22,ink,true);
            OneLine(new Rect(x+15,y+49,w-30,24),string.IsNullOrEmpty(outcome.effect)?"능력치 변화 없음":outcome.effect,17,muted);
        }
        DecisionClock(x,652,w,"이어서 노후 설계를 고릅니다",LifeGame.SocialResultDuration);
    }

    void DrawRetirementSheet(Rect sheet,int seat){
        var s=game.s;
        float x=sheet.x+24,w=sheet.width-48;
        bool ready=seat<0||game.RetirementReady(seat);
        OneLine(new Rect(x,109,w,50),ready?"노후 설계 선택 완료":s.players[seat].name+" 님의 노후 설계",30,ink,true);
        string subtitle=ready?"선택을 모아 각자의 최종 목표 달성률을 확정해요."
            :GoalName(s.players[seat])+" · 현재 "+LifeGame.GoalPercentText(s.players[seat]);
        OneLine(new Rect(x,165,w,29),subtitle,20,muted,true);
        Rule(x,213,w);
        if(!ready){
            var person=s.players[seat];
            var card=game.content.Get("G131");
            for(int i=0;i<card.choices.Length;i++){
                var option=card.choices[i];
                float y=229+i*124;
                bool canChoose=game.Affordable(person,option);
                Fill(new Rect(x,y,w,110),new Color(.92f,.87f,.76f));
                var line=new Rect(x+15,y+11,w-30,36);
                OneLine(line,option.text,22,ink,true);
                string effect=game.PreviewChoiceEffect(person,option);
                OneLine(new Rect(x+15,y+48,w-42,25),canChoose?effect:"비용 부족 · "+effect,18,canChoose?ink:muted);
                if(canChoose)OneLine(new Rect(x+15,y+75,w-171,24),
                    GoalChangeLabel(person,game.PreviewChoiceStats(person,option),includeGoalName:false),17,muted);
                if(Button(new Rect(x+w-140,y+63,125,36),"선택",true,canChoose))
                    Send("retire",i,player:seat);
            }
        }else{
            OneLine(new Rect(x,327,w,57),"다른 참가자의 선택을 기다리는 중",24,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x,393,w,35),"모두 결정하면 우승 발표로 이어집니다.",18,muted,false,TextAnchor.MiddleCenter);
        }
        DecisionClock(x,652,w,"미선택은 기본 노후 설계로 진행",game.FinaleInputWindow(LifeGame.RetirementChoiceSeconds));
    }
}
}
