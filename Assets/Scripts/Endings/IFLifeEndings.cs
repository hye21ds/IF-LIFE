using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 엔딩 회고와 지난 인생 기록 화면
public partial class IFLifeApp {
    Texture2D endingDesignReference;
    float nextRecordSaveAttempt;
    void EndingDesignCrop(Rect target,Rect source){
        if(endingDesignReference!=null)GUI.DrawTextureWithTexCoords(target,endingDesignReference,new Rect(source.x/1608f,1-(source.y+source.height)/978f,source.width/1608f,source.height/978f));
    }
    bool endingSelectionInitialized,showEndingHistory;

    void EndingScreen() {
        if(endingDesignReference==null)endingDesignReference=Resources.Load<Texture2D>("Endings/ending-design-reference");
        int count=game.s.players.Count;
        if(count==0)return;

        if(!endingSelectionInitialized) {
            selectedPlayer=network?Mathf.Clamp(me,0,count-1):0;
            historyScroll=Vector2.zero;
            showEndingHistory=false;
            endingSelectionInitialized=true;
        }
        selectedPlayer=Mathf.Clamp(selectedPlayer,0,count-1);

        Frame(new Rect(18,158,1564,696),true);
        EndingDesignCrop(new Rect(25,166,278,96),new Rect(25,194,278,108));
        EndingDesignCrop(new Rect(1301,166,274,96),new Rect(1301,194,274,108));
        OneLine(new Rect(235,172,1130,50),RaceHeader(),34,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(230,226,1140,32),game.s.freeStageNavigation?"각자의 엔딩과 기록을 확인하세요":"같은 라운드에 성장도 100을 기록하면 공동 순위입니다.",18,muted,false,TextAnchor.MiddleCenter);

        float step=1524f/count;
        for(int i=0;i<count;i++) {
            var player=game.s.players[i];
            float x=38+i*step,w=step-12;
            bool active=selectedPlayer==i;
            Frame(new Rect(x,267,w,151),false,active);
            DrawCharacterPortrait(new Rect(x+17,283,57,57),player.avatar,5);
            string owner=network&&i==me?" · 나":"";
            OneLine(new Rect(x+87,278,w-103,31),player.name+owner,24,cream,true);
            string career=game.CareerOf(player)?.name??player.route;
            OneLine(new Rect(x+87,310,w-103,27),career+" · "+EndingRankLabel(player),18,game.RaceWinner(player)?gold:faint,true);
            OneLine(new Rect(x+20,341,w-40,27),game.GetEnding(player).title,20,gold,true);
            if(Button(new Rect(x+18,373,w-36,32),active?"선택한 인생":"이 인생 보기",active)&&!active) {
                selectedPlayer=i;
                historyScroll=Vector2.zero;
                showEndingHistory=false;
            }
        }

        var person=game.s.players[selectedPlayer];
        var ending=game.GetEnding(person);
        DrawEndingMemories(person,ending);
        DrawEndingStats(person);

        if(Button(new Rect(1036,105,266,45),network&&client?"방장의 재도전 대기":"↻ 새 인생 다시 도전",true,!network||!client))Send("retry");
        if(Button(new Rect(1315,105,264,45),"함께 대화하기"))chatOpen=!chatOpen;
    }

    string EndingRankLabel(Player person) {
        if(game.s.freeStageNavigation)return "자유 진행";
        if(person.growthFinishStep==0)return "도달 기록 없음";
        int rank=game.RaceRank(person);
        bool tied=game.s.players.Count(player=>game.RaceRank(player)==rank)>1;
        return (tied?"공동 ":"")+rank+"위";
    }

    void DrawEndingMemories(Player person,Ending ending) {
        Frame(new Rect(38,432,903,403),true);
        OneLine(new Rect(60,445,600,35),person.name+" · "+ending.title,25,ink,true);
        if(Button(new Rect(692,443,226,40),showEndingHistory?"대표 기록으로 돌아가기":"전체 기록 보기  ›",showEndingHistory)) {
            showEndingHistory=!showEndingHistory;
            historyScroll=Vector2.zero;
        }
        const float width=828;
        if(!showEndingHistory) {
            float descriptionHeight=TextBlockHeight(ending.description,width,19,false);
            Txt(new Rect(60,491,width,descriptionHeight),ending.description,19,ink);
            float y=503+descriptionHeight;
            var memories=FinalReviewHighlights(person);
            var evidence=game.EndingEvidence(person,ending);
            if(memories.Length>0) {
                string theme=person.review=="기회"?"기억에 남는 기회":person.review=="사람"?"함께한 사람":"대표 기억";
                OneLine(new Rect(60,y,width,27),theme+"  ·  "+HistoryCaption(memories[0]),19,ink,true);
                y+=39;
            }
            var rows=evidence.Length>0?evidence:memories.Skip(1).Take(2).ToArray();
            if(rows.Length>0) {
                Rule(60,y+5,width);
                y+=16;
                OneLine(new Rect(60,y,width,27),evidence.Length>0?"엔딩에 반영된 선택":"이번 삶의 다른 선택",19,ink,true);
                y+=29;
                foreach(var row in rows) {
                    OneLine(new Rect(60,y,width,28),HistoryCaption(row),19,ink);
                    y+=34;
                }
            }
            return;
        }

        var records=person.history.Where(record=>record!=null).Reverse().ToArray();
        if(records.Length==0) {
            OneLine(new Rect(60,504,width,36),"기록된 선택이 없습니다.",19,muted);
            return;
        }
        var notes=records.Select(record=>(string.IsNullOrEmpty(record.cause)?"":record.cause+"\n")+
            (string.IsNullOrEmpty(record.effect)?"능력치 변화 없음":record.effect)).ToArray();
        var titleHeights=records.Select(record=>TextBlockHeight(HistoryCaption(record),width,19,true)).ToArray();
        var noteHeights=notes.Select(note=>TextBlockHeight(note,width-18,17,false)).ToArray();
        float total=titleHeights.Sum()+noteHeights.Sum()+records.Length*16;
        historyScroll=GUI.BeginScrollView(new Rect(60,495,858,320),historyScroll,new Rect(0,0,836,Mathf.Max(total,320)));
        float rowY=0;
        for(int i=0;i<records.Length;i++) {
            Txt(new Rect(0,rowY,width,titleHeights[i]),HistoryCaption(records[i]),19,ink,true);
            Txt(new Rect(17,rowY+titleHeights[i]+4,width-18,noteHeights[i]),notes[i],17,muted);
            rowY+=titleHeights[i]+noteHeights[i]+16;
        }
        GUI.EndScrollView();
    }

    static string HistoryCaption(History record) {
        if(string.IsNullOrEmpty(record.title))return record.choice;
        if(string.IsNullOrEmpty(record.choice))return record.title;
        return record.title+"  /  "+record.choice;
    }

    void DrawEndingStats(Player person) {
        Frame(new Rect(956,432,605,403),true);
        OneLine(new Rect(978,446,561,35),"이번 판 순위 · "+EndingRankLabel(person),24,ink,true);
        Rule(978,493,561);
        int goal=Mathf.Clamp(person.goal,0,LifeGame.Goals.Length-1);
        OneLine(new Rect(978,505,561,32),"인생 목표 · "+LifeGame.Goals[goal],22,ink,true);
        Txt(new Rect(978,540,561,54),LifeGame.GoalProgress(person,true),18,ink,false);
        OneLine(new Rect(978,595,561,27),LifeGame.GoalMet(person)?"목표 달성":"목표 미달성",19,ink,true);
        Rule(978,635,561);
        OneLine(new Rect(978,647,561,32),"인생 성장도  "+LifeGame.Growth(person)+" / 100",22,ink,true);

        Rect[] icons={new Rect(879,594,50,50),new Rect(1020,594,50,50),new Rect(1157,594,50,50),new Rect(1293,594,50,50),new Rect(1425,594,58,50)};
        for(int i=0;i<5;i++) {
            float x=977+i*113;
            EndingDesignCrop(new Rect(x+35,696,40,40),icons[i]);
            OneLine(new Rect(x,743,108,26),LifeGame.StatNames[i],17,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x,773,108,37),person.stats[i].ToString(),27,ink,true,TextAnchor.MiddleCenter);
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
