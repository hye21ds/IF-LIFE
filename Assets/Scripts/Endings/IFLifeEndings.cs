using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 엔딩 회고와 지난 인생 기록 화면
public partial class IFLifeApp {
    Texture2D endingDesignReference, endingOpportunityArt, endingConnectionsArt, endingArtShade;
    float nextRecordSaveAttempt;
    bool endingSelectionInitialized,showEndingHistory,confirmEndingRetry;
    int endingChatSpeaker;
    static readonly Rect EndingHero=new Rect(32,84,1536,259);
    static readonly Rect EndingJournalPanel=new Rect(32,487,942,322);
    static readonly Rect EndingResultsPanel=new Rect(990,487,578,322);
    static readonly Color EndingInk=new Color(.058f,.082f,.125f);
    static readonly Color EndingGold=new Color(.94f,.73f,.39f);
    static readonly Rect[] EndingStatIcons={
        new Rect(879,594,50,50),new Rect(1020,594,50,50),new Rect(1157,594,50,50),
        new Rect(1293,594,50,50),new Rect(1425,594,58,50)
    };

    void EndingDesignCrop(Rect target,Rect source){
        if(endingDesignReference!=null)
            GUI.DrawTextureWithTexCoords(target,endingDesignReference,new Rect(source.x/1608f,1-(source.y+source.height)/978f,source.width/1608f,source.height/978f));
    }

    void InitializeEndingPresentation(int count){
        if(endingSelectionInitialized)return;
        selectedPlayer=network?Mathf.Clamp(me,0,count-1):0;
        historyScroll=Vector2.zero;
        showEndingHistory=false;
        confirmEndingRetry=false;
        chatOpen=false;
        endingChatSpeaker=0;
        endingSelectionInitialized=true;
    }

    void EndingScreen(){
        int count=game.s.players.Count;
        if(count==0)return;
        InitializeEndingPresentation(count);
        selectedPlayer=Mathf.Clamp(selectedPlayer,0,count-1);
        bool enabled=GUI.enabled;
        if(!confirmEndingRetry)HandleEndingKeys(count);
        GUI.enabled=enabled&&!confirmEndingRetry;
        OneLine(new Rect(34,347,1140,24),"플레이어를 선택해 각자의 엔딩 보기",18,cream,true);
        DrawEndingPlayers(count);
        var person=game.s.players[selectedPlayer];
        var outcome=game.GetEnding(person);
        var memories=FinalReviewHighlights(person);
        DrawEndingHero(person,outcome,memories.FirstOrDefault());
        DrawEndingMemories(person,outcome,memories);
        DrawEndingStats(person);

        if(Button(new Rect(1015,825,235,44),chatOpen?"대화 닫기":"함께 대화하기"))ToggleEndingConversation();
        if(Button(new Rect(1262,825,306,44),network&&client?"방장의 새 게임 대기 중":"새 게임 준비  ›",true,!network||!client)){
            if(!network)Send("retry");
            else{
                if(chatOpen)ToggleEndingConversation();
                confirmEndingRetry=true;
            }
        }
        GUI.enabled=enabled;
        if(confirmEndingRetry)DrawEndingRetryConfirmation();
    }

    void DrawEndingRetryConfirmation(){
        if(GUI.enabled&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){
            confirmEndingRetry=false;
            Event.current.Use();
            return;
        }
        Fill(new Rect(0,69,1600,831),new Color(0,0,0,.67f));
        Frame(new Rect(425,304,750,284),true);
        OneLine(new Rect(468,331,664,50),"새 게임 대기실을 열까요?",31,ink,true,TextAnchor.MiddleCenter);
        Rule(481,397,638);
        Txt(new Rect(475,421,650,47),"연결된 참가자 모두가 함께 대기실로 이동합니다.",23,ink,false,TextAnchor.MiddleCenter);
        if(Button(new Rect(476,495,309,55),"엔딩 계속 보기"))confirmEndingRetry=false;
        if(Button(new Rect(815,495,309,55),"함께 대기실로",true))Send("retry");
    }

    void SelectEndingPlayer(int player){
        if(selectedPlayer==player)return;
        selectedPlayer=player;
        showEndingHistory=false;
        historyScroll=Vector2.zero;
    }

    void HandleEndingKeys(int count){
        if(!GUI.enabled||Event.current.type!=EventType.KeyDown)return;
        if(Event.current.keyCode==KeyCode.Escape){
            if(chatOpen)ToggleEndingConversation();
            else if(showEndingHistory){showEndingHistory=false;historyScroll=Vector2.zero;}
            else return;
        }else{
            if(chatOpen)return;
            int step=Event.current.keyCode==KeyCode.LeftArrow?-1:Event.current.keyCode==KeyCode.RightArrow?1:0;
            if(step==0)return;
            SelectEndingPlayer((selectedPlayer+step+count)%count);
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
        const float gap=12;
        float width=(EndingHero.width-gap*(count-1))/count;
        for(int i=0;i<count;i++){
            var person=game.s.players[i];
            var card=new Rect(EndingHero.x+i*(width+gap),376,width,95);
            bool selected=i==selectedPlayer;
            string control="ending.player."+i;
            bool hover=GUI.enabled&&card.Contains(Event.current.mousePosition);
            Fill(card,selected?new Color(.18f,.17f,.17f):hover?new Color(.12f,.17f,.24f):EndingInk);
            Outline(card,selected||GUI.GetNameOfFocusedControl()==control?2:1,selected?EndingGold:new Color(.38f,.32f,.23f));
            if(selected)Fill(new Rect(card.x+1,card.y+1,3,card.height-2),EndingGold);
            DrawCharacterPortrait(new Rect(card.x+15,card.y+16,59,59),person.avatar,5);
            float left=card.x+88;
            bool self=network&&i==me;
            OneLine(new Rect(left,card.y+13,width-104,30),person.name+(self?"  ·  나":""),24,cream,true);
            string career=game.CareerOf(person)?.name??person.route;
            string rank=EndingRankLabel(person);
            string detail=string.IsNullOrEmpty(career)?rank:career+"  ·  "+rank;
            OneLine(new Rect(left,card.y+51,width-104,26),detail,17,game.RaceWinner(person)?EndingGold:faint);
            GUI.SetNextControlName(control);
            if(GUI.Button(card,new GUIContent("",person.name+"의 엔딩 보기"),GUIStyle.none))SelectEndingPlayer(i);
        }
    }

    void DrawEndingHero(Player person,Ending ending,History memory){
        if(endingOpportunityArt==null)endingOpportunityArt=Resources.Load<Texture2D>("Endings/ending-city-opportunity");
        if(endingConnectionsArt==null)endingConnectionsArt=Resources.Load<Texture2D>("Endings/ending-city-connections");
        bool connections=person.review=="사람"||(person.review!="기회"&&ending.requiredTag=="relations");
        var artwork=connections?endingConnectionsArt:endingOpportunityArt;
        Fill(EndingHero,EndingInk);
        if(artwork!=null){
            var artRect=new Rect(EndingHero.x+476,EndingHero.y+1,EndingHero.width-477,EndingHero.height-2);
            GUI.DrawTexture(artRect,artwork,ScaleMode.ScaleAndCrop,false);
            DrawEndingArtShade(new Rect(artRect.x,artRect.y,731,artRect.height));
        }
        Outline(EndingHero,1,new Color(.59f,.47f,.29f));
        Fill(new Rect(48,EndingHero.y+23,43,2),EndingGold);
        DrawCharacterPortrait(new Rect(62,145,97,97),person.avatar,5);
        string career=game.CareerOf(person)?.name??person.route;
        string attribution=string.IsNullOrEmpty(career)?person.name+"의 인생":person.name+"  ·  "+career;
        OneLine(new Rect(184,113,713,35),attribution,24,EndingGold,true);
        OneLine(new Rect(182,157,870,83),ending.title,52,cream,true);
        string description=ending.id!=null&&ending.id.EndsWith("_GENERAL",StringComparison.Ordinal)&&memory!=null
            ? "기억에 남은 순간 · "+(string.IsNullOrEmpty(memory.title)?memory.choice:memory.title)
            : ending.description;
        Txt(new Rect(184,251,651,75),description,21,cream);
    }

    void DrawEndingArtShade(Rect area){
        if(endingArtShade==null){
            endingArtShade=new Texture2D(64,1,TextureFormat.RGBA32,false);
            endingArtShade.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color[64];
            for(int i=0;i<pixels.Length;i++){
                pixels[i]=EndingInk;
                pixels[i].a=1-Mathf.SmoothStep(0,1,i/(float)(pixels.Length-1));
            }
            endingArtShade.SetPixels(pixels);
            endingArtShade.Apply(false,true);
        }
        GUI.DrawTexture(area,endingArtShade);
    }

    void ReleaseEndingArt(){if(endingArtShade!=null)Destroy(endingArtShade);}

    string EndingRankLabel(Player person){
        if(game.s.freeStageNavigation)return "자유 진행";
        if(person.growthFinishStep==0)return "도달 기록 없음";
        int rank=game.RaceRank(person);
        bool tied=game.s.players.Count(player=>game.RaceRank(player)==rank)>1;
        return (tied?"공동 ":"")+rank+"위";
    }

    void DrawEndingMemories(Player person,Ending ending,History[] memories){
        Frame(EndingJournalPanel,true);
        var evidence=game.EndingEvidence(person,ending);
        string title=showEndingHistory?"이 인생의 전체 기록":evidence.Length>0?"직업 엔딩과 선택 기록":"이 인생에 남은 선택";
        OneLine(new Rect(55,504,560,35),title,25,ink,true);
        if(Button(new Rect(710,501,240,40),showEndingHistory?"대표 기록으로 돌아가기":"전체 기록 보기  ›",showEndingHistory)){
            showEndingHistory=!showEndingHistory;
            historyScroll=Vector2.zero;
        }
        if(showEndingHistory){
            DrawFullEndingHistory(person);
            return;
        }

        var featured=memories.FirstOrDefault();
        var community=person.history.LastOrDefault(IsSharedCommunityMemory);
        var shared=community==null?Array.Empty<History>():new[]{community};
        var rows=evidence.Concat(shared).Concat(memories).Distinct().Take(3).ToArray();
        for(int i=0;i<rows.Length;i++){
            var entry=rows[i];
            float y=550+i*81;
            var row=new Rect(55,y,896,73);
            Fill(row,i%2==0?new Color(.92f,.875f,.785f):new Color(.95f,.91f,.83f));
            bool isEvidence=evidence.Contains(entry);
            Fill(new Rect(row.x,row.y+4,3,row.height-8),isEvidence?new Color(.73f,.48f,.17f):new Color(.66f,.59f,.45f));
            string feature=person.review=="사람"?"함께한 사람":person.review=="기회"?"기억에 남은 기회":"대표 기억";
            bool groupMemory=IsSharedCommunityMemory(entry);
            string role=isEvidence?"엔딩에 반영":groupMemory?"함께한 모임":entry==featured?feature:"선택 기록";
            OneLine(new Rect(71,y+9,164,23),role,15,new Color(.36f,.25f,.14f),true);
            OneLine(new Rect(245,y+4,677,28),string.IsNullOrEmpty(entry.title)?entry.choice:entry.title,21,ink,true);
            string detail=groupMemory?entry.cause+"\n"+entry.effect:string.IsNullOrEmpty(entry.title)?entry.effect:entry.choice;
            Txt(new Rect(245,y+32,677,39),detail,18,ink);
        }
        if(rows.Length==0)OneLine(new Rect(55,567,896,36),"이번 인생의 선택 기록이 없습니다.",19,muted);
    }

    void DrawFullEndingHistory(Player person){
        var records=person.history.Where(record=>record!=null).Reverse().ToArray();
        if(records.Length==0){
            OneLine(new Rect(55,567,896,36),"이번 인생의 선택 기록이 없습니다.",19,muted);
            return;
        }
        const float width=850;
        var notes=records.Select(record=>(string.IsNullOrEmpty(record.cause)?"":record.cause+"\n")+
            (string.IsNullOrEmpty(record.effect)?"능력치 변화 없음":record.effect)).ToArray();
        var titleHeights=records.Select(record=>TextBlockHeight(HistoryCaption(record),width,19,true)).ToArray();
        var noteHeights=notes.Select(note=>TextBlockHeight(note,width-18,17,false)).ToArray();
        float total=titleHeights.Sum()+noteHeights.Sum()+records.Length*16;
        historyScroll=GUI.BeginScrollView(new Rect(55,552,896,232),historyScroll,new Rect(0,0,872,Mathf.Max(total,232)));
        float rowY=0;
        for(int i=0;i<records.Length;i++){
            Txt(new Rect(0,rowY,width,titleHeights[i]),HistoryCaption(records[i]),19,ink,true);
            Txt(new Rect(17,rowY+titleHeights[i]+4,width-18,noteHeights[i]),notes[i],17,muted);
            rowY+=titleHeights[i]+noteHeights[i]+16;
        }
        GUI.EndScrollView();
    }

    static string HistoryCaption(History record){
        if(string.IsNullOrEmpty(record.title))return record.choice;
        if(string.IsNullOrEmpty(record.choice))return record.title;
        return record.title+"  /  "+record.choice;
    }

    void DrawEndingStats(Player person){
        if(endingDesignReference==null)endingDesignReference=Resources.Load<Texture2D>("Endings/ending-design-reference");
        Frame(EndingResultsPanel,true);
        OneLine(new Rect(1015,506,233,29),"성장도 100 도달 순위",18,ink,true);
        string rank=EndingRankLabel(person);
        string rankOutcome=game.RaceWinner(person)?(rank.StartsWith("공동",StringComparison.Ordinal)?"공동 우승":"우승"):rank;
        OneLine(new Rect(1015,535,247,49),rankOutcome,32,ink,true);
        if(game.s.freeStageNavigation)
            OneLine(new Rect(1015,586,230,24),"단계 이동을 사용한 판",17,muted);
        else if(person.growthFinishRound>0){
            OneLine(new Rect(1015,586,236,23),person.growthFinishRound+"라운드에 처음 100 도달",17,muted);
            OneLine(new Rect(1015,608,236,23),"같은 라운드는 공동 순위",17,muted);
        }
        Fill(new Rect(1260,508,1,122),new Color(.68f,.52f,.29f,.55f));
        int goal=Mathf.Clamp(person.goal,0,LifeGame.Goals.Length-1);
        bool reached=LifeGame.GoalMet(person);
        var statusInk=reached?new Color(.12f,.34f,.24f):new Color(.51f,.25f,.13f);
        OneLine(new Rect(1280,506,267,29),"개인 인생 목표",18,ink,true);
        OneLine(new Rect(1280,535,267,31),LifeGame.Goals[goal],23,ink,true);
        OneLine(new Rect(1280,572,267,28),reached?"목표 달성":"목표 미달성",19,statusInk,true);
        OneLine(new Rect(1280,601,267,25),"엔딩 시점의 능력치 기준",17,muted);
        Txt(new Rect(1015,639,525,31),LifeGame.GoalProgress(person,true),18,ink);
        Rule(1015,673,527);
        OneLine(new Rect(1015,684,524,25),"최종 성장도  "+LifeGame.Growth(person)+" / 100",19,ink,true);
        for(int i=0;i<5;i++){
            float x=1015+i*105;
            EndingDesignCrop(new Rect(x+35,719,29,29),EndingStatIcons[i]);
            OneLine(new Rect(x,751,99,20),LifeGame.StatNames[i],15,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x,770,99,28),person.stats[i].ToString(),23,ink,true,TextAnchor.MiddleCenter);
        }
    }

    void SaveCompletedRecord(){
        if(game?.s.phase!="ending"){
            endingSelectionInitialized=false;
            return;
        }
        if(saved||qaMode||Time.unscaledTime<nextRecordSaveAttempt)return;
        try{
            WriteCompletedRecord(RecordsPath,game.s);
            saved=true;
            nextRecordSaveAttempt=0;
            notice="이번 인생의 기록을 저장했습니다.";
        }catch(Exception e){
            nextRecordSaveAttempt=Time.unscaledTime+2;
            notice="기록을 저장하지 못했습니다. 잠시 후 다시 시도합니다.";
            Debug.LogWarning("IF LIFE result save failed: "+e.Message);
        }
    }

    public static string WriteCompletedRecord(string directory,Session session){
        var record=JsonUtility.FromJson<Session>(JsonUtility.ToJson(session));
        record.chat?.Clear();
        record.conversation?.RemoveAll(entry=>entry.kind=="chat");
        Directory.CreateDirectory(directory);
        string file=Path.Combine(directory,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N")+".json");
        string temporary=file+".tmp";
        try{
            File.WriteAllText(temporary,JsonUtility.ToJson(record,true));
            File.Move(temporary,file);
            return file;
        }finally{if(File.Exists(temporary))File.Delete(temporary);}
    }

    public static string CompletedRecordSummary(string directory,LifeGame game){
        const string empty="아직 완료한 인생이 없습니다.";
        if(!Directory.Exists(directory))return empty;
        var rows=new List<string>();
        bool skipped=false;
        foreach(string file in Directory.GetFiles(directory,"*.json").OrderByDescending(f=>f,StringComparer.Ordinal)){
            if(rows.Count==10)break;
            try{
                var record=JsonUtility.FromJson<Session>(File.ReadAllText(file));
                if(record?.players==null||record.players.Count==0)throw new InvalidDataException("Missing players");
                string names=string.Join("\n",record.players.Select(p=>p.name+" · "+game.GetEnding(p).title));
                rows.Add(File.GetLastWriteTime(file).ToString("yyyy.MM.dd HH:mm")+"\n"+names);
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
