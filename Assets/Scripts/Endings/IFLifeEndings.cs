using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D endingAchievementArt,endingRelationshipsArt,endingComebackArt,endingArtShade,endingWalkArt,endingCultureArt;
    Texture2D endingMentorArt,endingSoftwareMentorArt;
    Texture2D endingNeighborsArt;
    float nextRecordSaveAttempt;
    bool endingSelectionInitialized,showEndingHistory,showSharedEndingScene,showEpilogueChoice,confirmEndingRetry;
    History endingDecision;
    string[] epiloguePreviewTitles=Array.Empty<string>();
    int endingChatSpeaker,sharedEndingMemoryIndex;
    static readonly Color EndingInk=new Color(.058f,.082f,.125f);
    static readonly Color EndingGold=new Color(.94f,.73f,.39f);

    void InitializeEndingPresentation(int count){
        if(endingSelectionInitialized)return;
        selectedPlayer=network?Mathf.Clamp(me,0,count-1):0;
        historyScroll=Vector2.zero;
        showEndingHistory=showSharedEndingScene=showEpilogueChoice=confirmEndingRetry=false;
        endingDecision=null;
        epiloguePreviewTitles=Array.Empty<string>();
        chatOpen=false;
        endingChatSpeaker=0;
        sharedEndingMemoryIndex=0;
        endingSelectionInitialized=true;
        BeginEndingPresentationEffects();
    }

    void EndingScreen(){
        int count=game.s.players.Count;
        if(count==0)return;
        InitializeEndingPresentation(count);
        if(EndingCeremonyVisible){DrawEndingCeremony();return;}
        if(endingCeremonyStarted>=0)FinishEndingCeremony();
        selectedPlayer=Mathf.Clamp(selectedPlayer,0,count-1);
        bool enabled=GUI.enabled;
        HandleEndingKeys(count);
        if(showEpilogueChoice&&!game.CanChooseEpilogue(selectedPlayer))showEpilogueChoice=false;
        GUI.enabled=enabled&&!showEndingHistory&&!showSharedEndingScene&&endingDecision==null&&!showEpilogueChoice&&!confirmEndingRetry;

        var person=game.s.players[selectedPlayer];
        var outcome=game.GetEnding(person);
        var story=game.DescribeEnding(person,outcome);
        var personal=game.ChosenPersonalEndingScene(person);
        bool hasPersonalScene=!string.IsNullOrEmpty(personal.Theme);
        var displayed=hasPersonalScene?personal:story;
        var memories=game.SharedEndingMemories(person);
        var journey=EndingDecisionChain(person,displayed);
        DrawEndingHero(person,displayed,hasPersonalScene,journey.Length>0||memories.Length>0);
        if(journey.Length>0)DrawEndingDecisionChain(journey,new Rect(32,603,memories.Length>0?900:1536,173));
        if(memories.Length>0)DrawEndingMemoryCard(person,memories[0],memories.Length,
            new Rect(journey.Length>0?946:32,603,journey.Length>0?622:1536,173));

        DrawEndingPlayers(count);
        if(Button(new Rect(918,817,185,52),"전체 기록")){
            GUI.FocusControl(null);
            chatOpen=false;
            historyScroll=Vector2.zero;
            showEndingHistory=true;
        }
        if(Button(new Rect(1115,817,190,52),chatOpen?"대화 닫기":"함께 대화하기"))ToggleEndingConversation();
        string retryLabel=game.EpiloguePending?"결말 선택을 기다리는 중":network&&client?"방장의 새 게임 대기 중":"새 게임 준비  ›";
        if(Button(new Rect(1317,817,251,52),retryLabel,true,game.CanRetryCurrentMatch&&(!network||!client))){
            if(!network)Send("retry");
            else{
                chatOpen=false;
                confirmEndingRetry=true;
            }
        }

        GUI.enabled=enabled;
        if(confirmEndingRetry)DrawEndingRetryConfirmation();
        else if(showEpilogueChoice)DrawPersonalEpilogue(person);
        else if(showEndingHistory)DrawEndingDetails(person,outcome);
        else if(endingDecision!=null)DrawEndingDecision(person,endingDecision);
        else if(showSharedEndingScene&&memories.Length>0)DrawEndingMemoryDialog(person,memories);
    }

    void DrawEndingRetryConfirmation(){
        Fill(new Rect(0,69,1600,831),new Color(0,0,0,.67f));
        Frame(new Rect(425,304,750,284),true);
        OneLine(new Rect(468,331,664,50),"새 게임 대기실을 열까요?",31,ink,true,TextAnchor.MiddleCenter);
        Rule(481,397,638);
        OneLine(new Rect(475,421,650,47),"연결된 참가자 모두가 함께 대기실로 이동합니다.",23,ink,false,TextAnchor.MiddleCenter);
        if(Button(new Rect(476,495,309,55),"엔딩 계속 보기"))confirmEndingRetry=false;
        if(Button(new Rect(815,495,309,55),"함께 대기실로",true,game.CanRetryCurrentMatch))Send("retry");
    }

    void SelectEndingPlayer(int player){
        if(selectedPlayer==player)return;
        selectedPlayer=player;
        showEndingHistory=showSharedEndingScene=showEpilogueChoice=false;
        endingDecision=null;
        sharedEndingMemoryIndex=0;
        epiloguePreviewTitles=Array.Empty<string>();
        historyScroll=Vector2.zero;
        endingStoryStarted=Time.unscaledTime;
    }

    void HandleEndingKeys(int count){
        if(!GUI.enabled||Event.current.type!=EventType.KeyDown)return;
        if(Event.current.keyCode==KeyCode.Escape){
            if(confirmEndingRetry)confirmEndingRetry=false;
            else if(showEpilogueChoice)showEpilogueChoice=false;
            else if(endingDecision!=null)endingDecision=null;
            else if(showSharedEndingScene)showSharedEndingScene=false;
            else if(showEndingHistory){showEndingHistory=false;historyScroll=Vector2.zero;}
            else if(chatOpen)ToggleEndingConversation();
            else return;
        }else{
            int step=Event.current.keyCode==KeyCode.LeftArrow?-1:Event.current.keyCode==KeyCode.RightArrow?1:0;
            if(step==0)return;
            if(showSharedEndingScene){
                int memoryCount=game.SharedEndingMemories(game.s.players[selectedPlayer]).Length;
                if(memoryCount==0)return;
                sharedEndingMemoryIndex=Mathf.Clamp(sharedEndingMemoryIndex+step,0,memoryCount-1);
            }else{
                if(chatOpen||showEndingHistory||endingDecision!=null||showEpilogueChoice||confirmEndingRetry)return;
                SelectEndingPlayer((selectedPlayer+step+count)%count);
            }
        }
        Event.current.Use();
    }

    void ToggleEndingConversation(){
        GUI.FocusControl(null);
        chatOpen=!chatOpen;
        if(chatOpen){
            conversationTab=1;
            conversationPinned=true;
            chatScroll.y=100000;
        }
    }

    void DrawEndingPlayers(int count){
        const float gap=10;
        float width=Mathf.Min(352,(858-gap*(count-1))/count);
        for(int i=0;i<count;i++){
            var person=game.s.players[i];
            var card=new Rect(32+i*(width+gap),796,width,80);
            bool selected=i==selectedPlayer;
            string control="ending.player."+i;
            bool hover=GUI.enabled&&card.Contains(Event.current.mousePosition);
            Fill(card,selected?new Color(.18f,.17f,.17f):hover?new Color(.12f,.17f,.24f):EndingInk);
            Outline(card,selected||GUI.GetNameOfFocusedControl()==control?2:1,selected?EndingGold:new Color(.38f,.32f,.23f));
            DrawCharacterPortrait(new Rect(card.x+13,card.y+13,54,54),person.avatar,5);
            float left=card.x+80;
            string name=person.name+(network&&i==me?" · 나":"");
            bool showStatus=game.UsesStoryEpilogue;
            OneLine(new Rect(left,card.y+(showStatus?4:10),width-90,29),name,22,cream,true);
            OneLine(new Rect(left,card.y+(showStatus?32:44),width-90,25),EndingRankAndProgress(person),17,game.RaceWinner(person)?EndingGold:faint);
            if(showStatus)
                OneLine(new Rect(left,card.y+56,width-90,21),game.EpilogueStatus(i),15,
                    game.CanChooseEpilogue(i)?EndingGold:faint);
            GUI.SetNextControlName(control);
            if(GUI.Button(card,new GUIContent("",person.name+"의 엔딩 보기"),GUIStyle.none))SelectEndingPlayer(i);
        }
    }

    public static string EndingSceneArtwork(Ending ending){
        return EndingThemeArtwork(ending.requiredTag=="expansion"?"career":ending.requiredTag=="relations"?"relationships":"restart");
    }

    static string EndingThemeArtwork(string theme){
        if(theme=="career")return "Endings/epilogue-rooftop";
        if(theme=="relationships")return "Endings/epilogue-courtyard";
        return "Endings/epilogue-bridge";
    }

    Texture2D EndingSceneTexture(string theme){
        string path=EndingThemeArtwork(theme);
        if(theme=="career"){
            if(endingAchievementArt==null)endingAchievementArt=Resources.Load<Texture2D>(path);
            return endingAchievementArt;
        }
        if(theme=="relationships"){
            if(endingRelationshipsArt==null)endingRelationshipsArt=Resources.Load<Texture2D>(path);
            return endingRelationshipsArt;
        }
        if(endingComebackArt==null)endingComebackArt=Resources.Load<Texture2D>(path);
        return endingComebackArt;
    }

    Texture2D PersonalEndingSceneTexture(string theme){
        if(theme=="neighbors"){
            if(endingNeighborsArt==null)endingNeighborsArt=Resources.Load<Texture2D>("Endings/epilogue-neighbor-table");
            if(endingNeighborsArt!=null)return endingNeighborsArt;
        }
        if(theme=="career"){
            if(endingMentorArt==null)endingMentorArt=Resources.Load<Texture2D>("Endings/epilogue-workshop");
            if(endingMentorArt!=null)return endingMentorArt;
        }
        return EndingSceneTexture(theme);
    }

    public const string SoftwareMentorScenePath="Endings/epilogue-software-mentor";

    public static bool UsesSoftwareMentorScene(Player person,EndingStory story)=>
        person.careerId=="JOB01"&&story.Evidence?.card=="J_JOB01_4"&&story.Evidence.index==1&&
        story.Evidence.choice=="후임에게 설계와 운영 기준을 나눠 준다";

    void DrawEndingHero(Player person,EndingStory displayed,bool hasPersonalScene,bool hasExtraCards){
        var hero=new Rect(32,84,1536,hasExtraCards?501:692);
        bool softwareMentor=UsesSoftwareMentorScene(person,displayed);
        if(softwareMentor&&endingSoftwareMentorArt==null)
            endingSoftwareMentorArt=Resources.Load<Texture2D>(SoftwareMentorScenePath);
        var artwork=softwareMentor?endingSoftwareMentorArt:null;
        if(artwork==null)artwork=hasPersonalScene?PersonalEndingSceneTexture(displayed.Theme):EndingSceneTexture(displayed.Theme);
        float reveal=EndingStoryEntrance();
        Fill(hero,EndingInk);
        if(artwork!=null)GUI.DrawTexture(hero,artwork,ScaleMode.ScaleAndCrop,false);
        if(reveal<1)Fill(hero,new Color(EndingInk.r,EndingInk.g,EndingInk.b,(1-reveal)*.25f));
        DrawEndingArtShade(new Rect(hero.x,hero.y,hero.width*.73f,hero.height));
        Outline(hero,1,new Color(.64f,.50f,.29f));
        float scale=Mathf.Min(369,hero.height*.63f);
        DrawEndingActor(person,5,hero.x+hero.width*.77f,hero.yMax-55+(1-reveal)*14,scale);

        float textY=hero.y+(hasExtraCards?41:116);
        string career=game.CareerOf(person)?.name??person.route;
        OneLine(new Rect(93,textY,741,39),string.IsNullOrEmpty(career)?person.name:person.name+" · "+career,25,EndingGold,true);
        Txt(new Rect(89,textY+53,842,116),displayed.Title,53,cream,true);
        Txt(new Rect(94,textY+175,790,110),displayed.Line,25,cream);

        string rank=EndingRankLabel(person);
        string award=game.RaceWinner(person)?(rank.StartsWith("공동",StringComparison.Ordinal)?"공동 우승":"우승"):rank;
        string rankSummary=!game.UsesGoalRanking&&person.growthFinishRound>0&&!game.s.freeStageNavigation
            ?award+" · "+person.growthFinishRound+"라운드":award;
        EndingBadge(new Rect(94,textY+297,218,52),rankSummary,game.RaceWinner(person)?EndingGold:cream);
        EndingBadge(new Rect(326,textY+297,353,52),GoalCaption(person),game.FinalGoalMet(person)?new Color(.70f,.90f,.73f):cream);
        if((!network||selectedPlayer==me)&&game.CanChooseEpilogue(selectedPlayer)){
            int seconds=Mathf.CeilToInt(game.EpilogueTimeLeft(selectedPlayer));
            string action=game.UsesStoryEpilogue?"마지막 한 장면 · "+seconds+"초":"개인 결말 선택  ›";
            if(Button(new Rect(94,textY+370,285,48),action,true)){
                chatOpen=false;
                ShowPersonalEpilogue(person);
            }
        }
    }

    static string EndingEvidenceLabel(History evidence){
        if(evidence==null)return "";
        if(string.IsNullOrWhiteSpace(evidence.choice))
            return string.IsNullOrWhiteSpace(evidence.title)?"":"기록 · "+evidence.title;
        return "기록 · "+evidence.choice;
    }

    static bool HasEndingDecision(History record)=>record!=null&&record.index>=0&&!string.IsNullOrWhiteSpace(record.choice);

    static History OpeningDecision(Player person)=>person.history?.FirstOrDefault(record=>record?.card=="B01"&&HasEndingDecision(record));

    public static (string Label,History Decision)[] EndingDecisionChain(Player person,EndingStory story){
        var history=person.history;
        if(history==null||history.Count==0)return Array.Empty<(string,History)>();
        var opening=OpeningDecision(person);
        int evidenceIndex=HasEndingDecision(story.Evidence)?history.IndexOf(story.Evidence):-1;
        var beforeConclusion=history.Take(evidenceIndex>=0?evidenceIndex:history.Count).Where(HasEndingDecision);
        var midpoint=beforeConclusion.FirstOrDefault(record=>record.card==LifeGame.ProjectRouteCard)
            ??beforeConclusion.FirstOrDefault(record=>record.card==person.careerId)
            ??beforeConclusion.LastOrDefault(record=>record.card?.StartsWith("J_",StringComparison.Ordinal)==true);
        var moments=new List<(string,History)>(3);
        if(opening!=null)moments.Add(("첫 결정",opening));
        if(midpoint!=null)moments.Add(("중간 갈림길",midpoint));
        if(evidenceIndex>=0&&story.Evidence!=opening)moments.Add(("결말에 남은 선택",story.Evidence));
        return moments.ToArray();
    }

    void DrawEndingDecisionChain((string Label,History Decision)[] journey,Rect box){
        Frame(box);
        OneLine(new Rect(box.x+21,box.y+9,box.width-42,31),"내가 고른 길",22,EndingGold,true);
        const float gap=19;
        float width=(box.width-40-gap*(journey.Length-1))/journey.Length;
        for(int i=0;i<journey.Length;i++){
            var moment=journey[i];
            var card=new Rect(box.x+20+i*(width+gap),box.y+48,width,103);
            if(i>0)OneLine(new Rect(card.x-gap,card.y+28,gap,35),"›",21,EndingGold,true,TextAnchor.MiddleCenter);
            if(Button(card,"")){
                GUI.FocusControl(null);
                chatOpen=false;
                endingDecision=moment.Decision;
            }
            OneLine(new Rect(card.x+14,card.y+7,width-28,25),moment.Label,17,EndingGold,true);
            Txt(new Rect(card.x+14,card.y+34,width-28,59),moment.Decision.choice,22,cream,true);
        }
    }

    void DrawEndingDecision(Player person,History decision){
        var followup=decision.card=="B01"?person.history.FirstOrDefault(record=>record?.card=="G04"||record?.card=="G05"||record?.card=="G06"):null;
        Fill(new Rect(0,65,1600,835),new Color(0,0,0,.79f));
        var scene=new Rect(205,130,1190,666);
        if(lifeJournalArt==null)lifeJournalArt=Resources.Load<Texture2D>("Results/life-journal-at-dusk");
        Fill(scene,EndingInk);
        if(lifeJournalArt!=null)GUI.DrawTexture(scene,lifeJournalArt,ScaleMode.ScaleAndCrop,false);
        Outline(scene,1,EndingGold);
        Frame(new Rect(227,161,565,544));
        OneLine(new Rect(254,181,507,37),string.IsNullOrEmpty(decision.title)?person.name+"의 선택":decision.title,25,EndingGold,true);
        Txt(new Rect(253,244,503,101),decision.choice,34,cream,true);
        Txt(new Rect(255,373,501,57),decision.effect,20,cream);
        if(followup!=null){
            Rule(256,429,495);
            OneLine(new Rect(255,448,506,35),"이 선택에서 이어진 일 · "+followup.title,20,EndingGold,true);
            Txt(new Rect(254,493,506,99),followup.choice,21,cream);
        }else if(!string.IsNullOrWhiteSpace(decision.cause)){
            Rule(256,449,495);
            Txt(new Rect(254,487,506,157),decision.cause,22,cream);
        }
        if(Button(new Rect(1117,732,249,43),"엔딩으로 돌아가기",true))endingDecision=null;
    }

    void ShowPersonalEpilogue(Player person){
        if(!game.UsesStoryEpilogue){
            epiloguePreviewTitles=game.ReflectionScene(person).choices
                .Select((_,index)=>game.PreviewEpilogueTitle(person,index)).ToArray();
            Send("epilogue-open",player:selectedPlayer);
        }
        showEpilogueChoice=true;
    }

    void DrawPersonalEpilogue(Player person){
        if(game.UsesStoryEpilogue){DrawStoryEpilogue(person);return;}
        Fill(new Rect(0,65,1600,835),new Color(0,0,0,.79f));
        Frame(new Rect(133,147,1334,595),true);
        var scene=game.ReflectionScene(person);
        OneLine(new Rect(182,184,1236,55),"개인 결말 선택 · "+scene.title,34,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(1255,192,158,40),Mathf.CeilToInt(game.EpilogueTimeLeft(selectedPlayer))+"초",24,ink,true,TextAnchor.MiddleRight);
        OneLine(new Rect(182,262,1236,34),"확정된 목표 달성률은 "+game.FinalGoalPercentText(person)+"입니다. 선택은 내 결말에 반영돼요.",20,muted,false,TextAnchor.MiddleCenter);
        Rule(182,317,1236);
        for(int i=0;i<scene.choices.Length;i++){
            var box=new Rect(177+i*416,340,401,260);
            Fill(box,new Color(.93f,.88f,.76f));
            Outline(box,1,new Color(.67f,.55f,.34f));
            Txt(new Rect(box.x+18,box.y+12,box.width-36,76),scene.choices[i].text,23,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(box.x+13,box.y+92,box.width-26,32),
                LifeGame.Effect(new Choice{delta=game.EpilogueDelta(person,i)}),18,muted,true,TextAnchor.MiddleCenter);
            if(i<epiloguePreviewTitles.Length){
                OneLine(new Rect(box.x+14,box.y+132,box.width-28,24),"예상 결말",15,muted,true,TextAnchor.MiddleCenter);
                OneLine(new Rect(box.x+14,box.y+157,box.width-28,27),epiloguePreviewTitles[i],19,ink,true,TextAnchor.MiddleCenter);
            }
            if(Button(new Rect(box.x+43,box.y+198,box.width-86,45),"이 선택으로 마무리",true)){
                Send("epilogue",i,player:selectedPlayer);
                showEpilogueChoice=false;
            }
        }
        if(Button(new Rect(607,647,386,54),"기본 결말 보기")){
            Send("epilogue",-1,player:selectedPlayer);
            showEpilogueChoice=false;
        }
    }

    void DrawStoryEpilogue(Player person){
        Fill(new Rect(0,65,1600,835),new Color(0,0,0,.80f));
        Frame(new Rect(133,137,1334,643),true);
        OneLine(new Rect(183,170,1234,57),person.name+"의 마지막 한 장면",34,ink,true,TextAnchor.MiddleCenter);
        int seconds=Mathf.CeilToInt(game.EpilogueTimeLeft(selectedPlayer));
        OneLine(new Rect(1250,180,152,34),seconds+"초 남음",22,ink,true,TextAnchor.MiddleRight);
        OneLine(new Rect(183,235,1234,36),"순위가 확정됐어요. 시간이 지나면 기존 결말을 보여줍니다.",21,muted,false,TextAnchor.MiddleCenter);
        Rule(183,283,1234);
        for(int i=0;i<LifeGame.PersonalEndingSceneCount;i++){
            var story=game.PreviewPersonalEndingScene(person,i);
            var box=new Rect(177+i*416,305,401,365);
            Fill(box,new Color(.93f,.88f,.76f));
            Outline(box,1,new Color(.67f,.55f,.34f));
            var art=new Rect(box.x+6,box.y+6,box.width-12,107);
            Fill(art,EndingInk);
            var artwork=PersonalEndingSceneTexture(story.Theme);
            if(artwork!=null)GUI.DrawTexture(art,artwork,ScaleMode.ScaleAndCrop,false);
            OneLine(new Rect(box.x+15,box.y+122,box.width-30,35),story.Title,22,ink,true,TextAnchor.MiddleCenter);
            string evidenceLabel=EndingEvidenceLabel(story.Evidence);
            bool hasEvidence=!string.IsNullOrEmpty(evidenceLabel);
            Txt(new Rect(box.x+20,box.y+162,box.width-40,hasEvidence?105:135),story.Line,20,ink,false,TextAnchor.MiddleCenter);
            if(hasEvidence)Txt(new Rect(box.x+20,box.y+271,box.width-40,36),evidenceLabel,16,muted,false,TextAnchor.MiddleCenter);
            if(Button(new Rect(box.x+38,box.y+313,box.width-76,45),"이 장면으로 마무리",true)){
                Send("epilogue",i,player:selectedPlayer);
                showEpilogueChoice=false;
            }
        }
        if(Button(new Rect(607,697,386,54),"기존 결말 그대로 보기")){
            Send("epilogue",-1,player:selectedPlayer);
            showEpilogueChoice=false;
        }
    }

    string GoalCaption(Player person){
        int index=Mathf.Clamp(person.goal,0,LifeGame.Goals.Length-1);
        string progress=game.UsesGoalRanking?game.FinalGoalPercentText(person):(game.FinalGoalMet(person)?"달성":"미달성");
        return LifeGame.Goals[index]+" · "+progress;
    }

    void EndingBadge(Rect r,string text,Color tint){
        Fill(r,new Color(.035f,.056f,.10f,.87f));
        Outline(r,1,new Color(.63f,.49f,.28f,.9f));
        OneLine(new Rect(r.x+16,r.y+4,r.width-32,r.height-8),text,22,tint,true);
    }

    void DrawEndingActor(Player person,int stage,float x,float foot,float height){
        CharacterImage(new Rect(x-height*.25f,foot-height*.06f,height*.5f,height*.18f),CharacterArtwork.Load("Effects/character_shadow"));
        CharacterImage(new Rect(x-height/3f,foot-height*352f/384f,height*2f/3f,height),CharacterArtwork.Body(person.avatar,stage));
    }

    void DrawEndingArtShade(Rect area){
        if(endingArtShade==null){
            endingArtShade=new Texture2D(64,1,TextureFormat.RGBA32,false);
            endingArtShade.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color[64];
            for(int i=0;i<pixels.Length;i++){
                pixels[i]=EndingInk;
                float fade=Mathf.InverseLerp(.34f,1,i/(float)(pixels.Length-1));
                pixels[i].a=.92f*(1-Mathf.SmoothStep(0,1,fade));
            }
            endingArtShade.SetPixels(pixels);
            endingArtShade.Apply(false,true);
        }
        GUI.DrawTexture(area,endingArtShade);
    }

    void ReleaseEndingArt(){if(endingArtShade!=null)Destroy(endingArtShade);}

    string EndingRankLabel(Player person){
        if(game.s.freeStageNavigation)return "자유 진행";
        int rank=game.RaceRank(person);
        if(rank==0)return "순위 기록 없음";
        bool tied=game.s.players.Count(player=>game.RaceRank(player)==rank)>1;
        return (tied?"공동 ":"")+rank+"위";
    }

    string EndingRankAndProgress(Player person){
        string rank=EndingRankLabel(person);
        return game.UsesGoalRanking&&game.RaceRank(person)>0?rank+" · "+game.FinalGoalPercentText(person):rank;
    }

    Texture2D SharedSceneTexture(string card){
        if(card=="C02"){
            if(endingWalkArt==null)endingWalkArt=Resources.Load<Texture2D>("Events/river-walk-memory");
            return endingWalkArt;
        }
        if(card=="C03"){
            if(endingCultureArt==null)endingCultureArt=Resources.Load<Texture2D>("Events/culture-courtyard-memory");
            return endingCultureArt;
        }
        if(clubGatheringPlaza==null)clubGatheringPlaza=Resources.Load<Texture2D>("Events/club-gathering-plaza");
        return clubGatheringPlaza;
    }

    void DrawEndingMemoryCard(Player person,History memory,int count,Rect card){
        float width=Mathf.Min(card.width-4,770);
        var scene=new Rect(card.center.x-width/2,card.y+2,width,116);
        Frame(card);
        var companions=game.SharedEndingCompanions(person,memory);
        DrawEndingMemoryScene(scene,person,memory,companions,false);
        OneLine(new Rect(card.x+18,card.y+127,card.width-163,36),"함께한 장면 · "+memory.title,22,EndingGold,true);
        if(Button(new Rect(card.xMax-130,card.y+127,114,36),count>1?"장면 "+count+"개 보기":"장면 보기")){
            GUI.FocusControl(null);
            chatOpen=false;
            sharedEndingMemoryIndex=0;
            showSharedEndingScene=true;
        }
    }

    void DrawEndingMemoryScene(Rect scene,Player person,History memory,Player[] companions,bool large){
        Fill(scene,EndingInk);
        var artwork=memory.festivalEvent&&memory.festivalSucceeded?FestivalArtwork:SharedSceneTexture(memory.card);
        if(artwork!=null)GUI.DrawTexture(scene,artwork,ScaleMode.ScaleAndCrop,false);
        if(companions.Length==0)return;
        var participants=game.s.players.Where(p=>p==person||companions.Contains(p)).ToArray();
        float size=large?Mathf.Min(235,scene.height*.45f):scene.height*.7f;
        float step=large?166:Mathf.Min(145,(scene.width-16)/participants.Length);
        float foot=scene.yMax-(large?88:29);
        for(int i=0;i<participants.Length;i++){
            var player=participants[i];
            float x=scene.center.x+(i-(participants.Length-1)/2f)*step;
            DrawEndingActor(player,game.SharedEndingStage(player,memory),x,foot,size);
            float w=step-10;
            var label=new Rect(x-w/2,foot+4,w,large?36:23);
            Fill(label,new Color(.034f,.06f,.11f,.89f));
            string role=game.SharedEndingRole(player,memory);
            string name=string.IsNullOrEmpty(role)?player.name:player.name+" · "+role;
            OneLine(label,name,large?20:16,cream,true,TextAnchor.MiddleCenter);
        }
    }

    void DrawEndingMemoryDialog(Player person,History[] memories){
        sharedEndingMemoryIndex=Mathf.Clamp(sharedEndingMemoryIndex,0,memories.Length-1);
        var memory=memories[sharedEndingMemoryIndex];
        Fill(new Rect(0,65,1600,835),new Color(0,0,0,.77f));
        Frame(new Rect(250,111,1100,703));
        OneLine(new Rect(284,130,800,61),memory.title,33,cream,true);
        if(memories.Length>1)OneLine(new Rect(1112,137,200,46),(sharedEndingMemoryIndex+1)+" / "+memories.Length,22,EndingGold,true,TextAnchor.MiddleRight);
        DrawEndingMemoryScene(new Rect(269,206,1062,527),person,memory,game.SharedEndingCompanions(person,memory),true);
        if(memories.Length>1){
            if(Button(new Rect(275,751,145,45),"‹  이전 장면",enabled:sharedEndingMemoryIndex>0))sharedEndingMemoryIndex--;
            if(Button(new Rect(433,751,145,45),"다음 장면  ›",enabled:sharedEndingMemoryIndex<memories.Length-1))sharedEndingMemoryIndex++;
        }
        if(Button(new Rect(1095,751,229,45),"엔딩으로 돌아가기",true))showSharedEndingScene=false;
    }

    void DrawEndingDetails(Player person,Ending ending){
        Fill(new Rect(0,65,1600,835),new Color(0,0,0,.77f));
        Frame(new Rect(200,117,1200,703),true);
        OneLine(new Rect(248,145,686,49),person.name+"의 전체 기록",33,ink,true);
        if(Button(new Rect(947,150,214,42),"결과 다시 보기")){
            showEndingHistory=false;
            endingCeremonyStarted=Time.unscaledTime;
            endingStoryStarted=endingCeremonyStarted+EndingCeremonyDuration;
        }
        if(Button(new Rect(1175,150,181,42),"닫기",true))showEndingHistory=false;
        Rule(248,204,1104);
        string goalHeading=game.UsesGoalRanking?"노후 설계 기준 · "+GoalCaption(person):GoalCaption(person);
        OneLine(new Rect(250,216,730,27),goalHeading,21,ink,true);
        string criteria=game.FinalGoalProgress(person,true);
        if(!game.s.freeStageNavigation&&game.StretchGoalBreaksTie(person))
            criteria+="  ·  목표 초과 달성률 "+game.FinalStretchGoalPercentText(person);
        OneLine(new Rect(250,243,730,23),criteria,16,muted);
        OneLine(new Rect(1000,216,336,27),EndingRankLabel(person),21,ink,true,TextAnchor.MiddleRight);
        if(person.growthFinishRound>0&&!game.s.freeStageNavigation)
            OneLine(new Rect(985,243,351,23),"성장도 100 첫 도달 · "+person.growthFinishRound+"라운드",16,muted,false,TextAnchor.MiddleRight);
        for(int i=0;i<5;i++){
            var stat=new Rect(250+i*220,272,205,59);
            Fill(stat,new Color(.88f,.84f,.73f));
            EventIcon(14+i,new Rect(stat.x+12,stat.y+14,28,27));
            OneLine(new Rect(stat.x+48,stat.y+9,stat.width-59,41),LifeGame.StatNames[i]+"  "+person.stats[i],22,ink,true);
        }
        var story=game.DescribeEnding(person,ending);
        var personal=game.ChosenPersonalEndingScene(person);
        string why=string.IsNullOrEmpty(personal.Theme)?story.Line:personal.Line;
        if(game.UsesGoalRanking)
            OneLine(new Rect(250,334,1100,19),game.UsesStoryEpilogue?"순위 확정 당시 능력치":"마지막 성장까지 반영한 능력치",14,muted);
        if(!string.IsNullOrEmpty(why))Txt(new Rect(250,359,1100,56),why,20,ink);
        DrawFullEndingHistory(person,ending,story.Evidence,personal.Evidence,new Rect(250,424,1100,360));
    }

    void DrawFullEndingHistory(Player person,Ending ending,History featured,History personal,Rect viewport){
        var records=person.history.Where(record=>record!=null).Reverse().ToArray();
        if(records.Length==0){
            OneLine(viewport,"이번 인생의 선택 기록이 없습니다.",19,muted);
            return;
        }
        var evidence=new HashSet<History>(game.EndingEvidence(person,ending));
        if(featured!=null)evidence.Add(featured);
        if(personal!=null)evidence.Add(personal);
        float width=viewport.width-45;
        var titles=records.Select(h=>{
            string caption=string.IsNullOrEmpty(h.title)?h.choice:string.IsNullOrEmpty(h.choice)?h.title:h.title+"  /  "+h.choice;
            return evidence.Contains(h)?"엔딩에 반영 · "+caption:caption;
        }).ToArray();
        var notes=records.Select(h=>(string.IsNullOrEmpty(h.cause)?"":h.cause+"\n")+
            (string.IsNullOrEmpty(h.effect)?h.card==LifeGame.PersonalEndingCard?"최종 순위 유지":"능력치 변화 없음":h.effect)).ToArray();
        var titleHeights=titles.Select(title=>TextBlockHeight(title,width,19,true)).ToArray();
        var noteHeights=notes.Select(note=>TextBlockHeight(note,width-18,17,false)).ToArray();
        float total=titleHeights.Sum()+noteHeights.Sum()+records.Length*16;
        historyScroll=GUI.BeginScrollView(viewport,historyScroll,new Rect(0,0,viewport.width-30,Mathf.Max(total,viewport.height)));
        float rowY=0;
        for(int i=0;i<records.Length;i++){
            Color titleColor=evidence.Contains(records[i])?new Color(.49f,.29f,.13f):ink;
            Txt(new Rect(0,rowY,width,titleHeights[i]),titles[i],19,titleColor,true);
            Txt(new Rect(0,rowY+titleHeights[i]+4,width-18,noteHeights[i]),notes[i],17,muted);
            rowY+=titleHeights[i]+noteHeights[i]+16;
        }
        GUI.EndScrollView();
    }

    bool CanSaveCompletedMatch=>!saved&&!qaMode&&!developmentPreview&&!game.EpiloguePending&&Time.unscaledTime>=nextRecordSaveAttempt;

    void SaveExitingEnding(){
        if(game?.s.phase!="ending"||qaMode||developmentPreview)return;
        if(game.UsesStoryEpilogue){SaveCompletedRecord(leaving:true);return;}
        game.CompletePendingEpilogues();
        SaveCompletedRecord();
    }

    void SaveCompletedRecord(bool leaving=false){
        if(game?.s.phase!="ending"){
            endingSelectionInitialized=false;
            return;
        }
        if(!CanSaveCompletedMatch&&(!leaving||saved||qaMode||developmentPreview))return;
        try{
            WriteCompletedRecord(RecordsPath,game);
            saved=true;
            nextRecordSaveAttempt=0;
            notice="이번 인생의 기록을 저장했습니다.";
        }catch(Exception e){
            nextRecordSaveAttempt=Time.unscaledTime+2;
            notice="기록을 저장하지 못했습니다. 잠시 후 다시 시도합니다.";
            Debug.LogWarning("IF LIFE result save failed: "+e.Message);
        }
    }

    const int CompletedRecordVersion=1;

    public static string WriteCompletedRecord(string directory,LifeGame game){
        var session=game.s;
        Directory.CreateDirectory(directory);
        if(!Guid.TryParseExact(session.matchId,"N",out var matchId)||matchId==Guid.Empty){
            string legacyFile=Path.Combine(directory,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N")+".json");
            return StoreCompletedRecord(legacyFile,game);
        }

        string id=matchId.ToString("N");
        string file=Path.Combine(directory,"match-"+id+".json");
        using(var mutex=new System.Threading.Mutex(false,"IFLife-CompletedRecord-"+id)){
            bool acquired;
            try{acquired=mutex.WaitOne(250);}
            catch(System.Threading.AbandonedMutexException){acquired=true;}
            if(!acquired)throw new IOException("Another local instance is saving this match.");
            try{
                if(File.Exists(file)){
                    CompletedRecord existing=null;
                    try{existing=JsonUtility.FromJson<Session>(File.ReadAllText(file))?.completedRecord;}
                    catch(ArgumentException){ /* Recover a malformed record from the same match. */ }
                    if(existing?.version>CompletedRecordVersion)return file;
                    if(existing?.version==CompletedRecordVersion&&existing.players?.Length==session.players.Count){
                        int pending=session.epiloguePendingMask;
                        // Multiple clients can share this folder. Only promote when more epilogues have settled.
                        if(pending==existing.pendingEpilogueMask||(pending&existing.pendingEpilogueMask)!=pending)return file;
                    }
                }
                return StoreCompletedRecord(file,game);
            }finally{mutex.ReleaseMutex();}
        }
    }

    static string StoreCompletedRecord(string file,LifeGame game){
        var session=game.s;
        var record=JsonUtility.FromJson<Session>(JsonUtility.ToJson(session));
        var ranks=session.players.Select(game.RaceRank).ToArray();
        record.completedRecord=new CompletedRecord{
            version=CompletedRecordVersion,
            savedAtUtc=DateTimeOffset.UtcNow.ToString("O"),
            pendingEpilogueMask=session.epiloguePendingMask,
            players=session.players.Select((player,index)=>{
                var ending=game.GetEnding(player);
                var personal=game.ChosenPersonalEndingScene(player);
                bool hasPersonalScene=!string.IsNullOrEmpty(personal.Theme);
                var story=hasPersonalScene?personal:game.DescribeEnding(player,ending);
                int rank=ranks[index];
                return new CompletedPlayerRecord{
                    careerEndingTitle=ending.title,endingTitle=story.Title,endingLine=story.Line,endingTheme=story.Theme,
                    personalEnding=hasPersonalScene,rank=rank,tied=rank>0&&ranks.Count(other=>other==rank)>1,
                    goalPercent=game.UsesGoalRanking?game.FinalGoalPercentText(player):"",
                    stretchGoalPercent=game.StretchGoalBreaksTie(player)?game.FinalStretchGoalPercentText(player):""
                };
            }).ToArray()
        };
        record.epiloguePendingMask=0;
        record.epilogueTime=Array.Empty<float>();
        record.chat?.Clear();
        record.conversation?.RemoveAll(entry=>entry?.kind=="chat");
        string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(temporary,JsonUtility.ToJson(record,true));
            if(File.Exists(file))File.Replace(temporary,file,null);
            else File.Move(temporary,file);
            return file;
        }finally{if(File.Exists(temporary))File.Delete(temporary);}
    }

    public static string CompletedRecordSummary(string directory,LifeGame game){
        const string empty="아직 완료한 인생이 없습니다.";
        if(!Directory.Exists(directory))return empty;
        var rows=new List<string>();
        bool skipped=false;
        var files=new DirectoryInfo(directory).GetFiles("*.json")
            .OrderByDescending(file=>file.LastWriteTimeUtc).ThenByDescending(file=>file.Name,StringComparer.Ordinal);
        foreach(var file in files){
            if(rows.Count==10)break;
            try{
                var record=JsonUtility.FromJson<Session>(File.ReadAllText(file.FullName));
                if(record?.players==null||record.players.Count==0)throw new InvalidDataException("Missing players");
                var archived=record.completedRecord;
                bool hasSnapshot=archived?.version==CompletedRecordVersion&&archived.players?.Length==record.players.Count;
                string names=string.Join("\n",record.players.Select((player,index)=>{
                    var outcome=hasSnapshot?archived.players[index]:null;
                    string title=outcome?.careerEndingTitle??game.GetEnding(player).title;
                    string scene=outcome!=null?(outcome.personalEnding?outcome.endingTitle:""):game.ChosenPersonalEndingScene(player).Title;
                    return player.name+" · "+title+(string.IsNullOrEmpty(scene)?"":" · "+scene);
                }));
                var savedAt=DateTimeOffset.TryParse(archived?.savedAtUtc,out var savedUtc)?savedUtc.LocalDateTime:file.LastWriteTime;
                rows.Add(savedAt.ToString("yyyy.MM.dd HH:mm")+"\n"+names);
            }catch(Exception){skipped=true;}
        }
        string summary=rows.Count==0?empty:string.Join("\n\n",rows);
        return skipped?summary+"\n\n읽을 수 없는 기록은 건너뛰었습니다.":summary;
    }

    void ReadRecords(){
        try{recordText=CompletedRecordSummary(RecordsPath,game);}
        catch(IOException){recordText="지난 인생의 기록 폴더를 읽을 수 없습니다.";}
        catch(UnauthorizedAccessException){recordText="지난 인생의 기록 폴더를 읽을 수 없습니다.";}
    }

    void RecordsScreen(){Fill(new Rect(0,0,1600,900),new Color(0,0,0,.72f));Frame(new Rect(330,105,940,688),true);Txt(new Rect(375,135,850,56),"지난 인생의 기록",33,ink,true,TextAnchor.MiddleCenter);Rule(383,213,834);recordScroll=GUI.BeginScrollView(new Rect(383,244,834,435),recordScroll,new Rect(0,0,800,Math.Max(435,TextBlockHeight(recordText,790,19,false)+12)));Txt(new Rect(0,0,790,TextBlockHeight(recordText,790,19,false)),recordText,19,ink);GUI.EndScrollView();if(Button(new Rect(1003,716,214,48),"닫기",true))showRecords=false;}
}
}
