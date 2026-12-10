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
    void EndingDesignCrop(Rect target,Rect source){
        if(endingDesignReference!=null)GUI.DrawTextureWithTexCoords(target,endingDesignReference,new Rect(source.x/1608f,1-(source.y+source.height)/978f,source.width/1608f,source.height/978f));
    }
    void EndingScreen(){
        if(endingDesignReference==null)endingDesignReference=Resources.Load<Texture2D>("Endings/ending-design-reference");
        if(game.s.players.Count==0)return;
        Frame(new Rect(18,169,1564,685),true);
        // Only the text-free campus corners are reused; all results remain live text.
        EndingDesignCrop(new Rect(25,177,278,108),new Rect(25,194,278,108));
        EndingDesignCrop(new Rect(1301,177,274,108),new Rect(1301,194,274,108));
        OneLine(new Rect(235,183,1130,62),RaceHeader(),34,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(230,245,1140,30),"6단계 완주 · 최초 100 도달 순서로 승리 판정 · 새로운 인생에 다시 도전하세요",18,muted,false,TextAnchor.MiddleCenter);
        selectedPlayer=Mathf.Clamp(selectedPlayer,0,game.s.players.Count-1);
        float step=1524f/game.s.players.Count;
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];float x=38+i*step,w=step-14;bool winner=game.RaceWinner(p);
            Frame(new Rect(x,289,w,218),false,winner);
            // Navy inset keeps the winner border gold without obscuring the artwork.
            Frame(new Rect(x+5,294,w-10,208));
            DrawCharacterPortrait(new Rect(x+20,306,84,84),p.avatar,5);
            OneLine(new Rect(x+116,306,w-137,37),p.name+" · "+(game.CareerOf(p)?.name??p.route),24,cream,true);
            OneLine(new Rect(x+116,351,w-137,31),game.RaceOutcome(p),17,winner?gold:faint,true);
            EventIcon(15,new Rect(x+22,404,43,40));
            OneLine(new Rect(x+79,398,w-100,48),game.GetEnding(p).title,game.s.players.Count>2?20:29,gold,true);
            if(Button(new Rect(x+22,452,w-44,39),(winner?"승리한 인생의 기록 보기":"다음 도전을 위한 기록 보기")+"  ›",selectedPlayer==i)){selectedPlayer=i;historyScroll=Vector2.zero;}
        }
        var person=game.s.players[selectedPlayer];
        Frame(new Rect(38,520,770,312),true);
        Txt(new Rect(67,539,709,63),game.GetEnding(person).description+"\n"+(LifeGame.GoalMet(person)?"인생 목표 · 달성했습니다":"인생 목표 · 다음 도전에서 다시 도전"),20,ink,true);
        Rule(68,610,706);
        var important=person.history.Where(h=>h.tags!=null&&h.tags.Length>0).Reverse().Take(3).ToArray();
        OneLine(new Rect(68,619,706,32),"성장도 "+LifeGame.Growth(person)+"/100 · 중요 선택 "+important.Length+"개 · 전체 기록 "+person.history.Count+"개",19,ink,true);
        historyScroll=GUI.BeginScrollView(new Rect(65,659,714,154),historyScroll,new Rect(0,0,688,Math.Max(154,person.history.Count*76)));
        for(int n=0;n<person.history.Count;n++){
            var h=person.history[person.history.Count-1-n];float y=n*76;
            Txt(new Rect(2,y,677,39),"▸ "+h.title+" / "+h.choice,18,ink,true);
            Txt(new Rect(23,y+40,648,31),string.IsNullOrEmpty(h.effect)?"능력치 변화 없음":h.effect,16,muted);
        }
        GUI.EndScrollView();
        Frame(new Rect(828,528,727,220),true);
        Rect[] icons={new Rect(879,594,50,50),new Rect(1020,594,50,50),new Rect(1157,594,50,50),new Rect(1293,594,50,50),new Rect(1425,594,58,50)};
        Color[] colors={new Color(.91f,.65f,.13f),new Color(.18f,.48f,.82f),new Color(.77f,.18f,.21f),new Color(.58f,.26f,.73f),new Color(.35f,.60f,.24f)};
        for(int j=0;j<5;j++){
            float x=846+j*138;
            EndingDesignCrop(new Rect(x+40,551,48,48),icons[j]);
            OneLine(new Rect(x,605,128,30),LifeGame.StatNames[j],23,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x,646,128,43),person.stats[j].ToString(),35,ink,true,TextAnchor.MiddleCenter);
            Fill(new Rect(x+9,711,110,9),new Color(.79f,.75f,.68f));
            Fill(new Rect(x+9,711,110*Mathf.Clamp01(person.stats[j]/100f),9),colors[j]);
        }
        OneLine(new Rect(851,770,680,37),person.name+"의 인생 성장도  "+LifeGame.Growth(person)+" / 100",23,muted,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(1036,105,266,45),network&&client?"방장의 재도전 대기":"↻ 새 인생 다시 도전",true,!network||!client))Send("retry");
        if(Button(new Rect(1315,105,264,45),"함께 대화하기"))chatOpen=!chatOpen;
    }

    void ReadRecords(){try{recordText=Directory.Exists(RecordsPath)?string.Join("\n\n",Directory.GetFiles(RecordsPath,"*.json").OrderByDescending(f=>f).Take(10).Select(f=>{var s=JsonUtility.FromJson<Session>(File.ReadAllText(f));return Path.GetFileNameWithoutExtension(f)+"\n"+string.Join("\n",s.players.Select(p=>p.name+" · "+game.GetEnding(p).title));})):"아직 완료한 인생이 없습니다.";if(string.IsNullOrEmpty(recordText))recordText="아직 완료한 인생이 없습니다.";}catch(Exception e){recordText=e.Message;}}

    void RecordsScreen(){Fill(new Rect(0,0,1600,900),new Color(0,0,0,.72f));Frame(new Rect(330,105,940,688),true);Txt(new Rect(375,135,850,56),"지난 인생의 기록",33,ink,true,TextAnchor.MiddleCenter);Rule(383,213,834);recordScroll=GUI.BeginScrollView(new Rect(383,244,834,435),recordScroll,new Rect(0,0,800,Math.Max(435,recordText.Split('\n').Length*32)));Txt(new Rect(0,0,790,2500),recordText,19,ink);GUI.EndScrollView();if(Button(new Rect(1003,716,214,48),"닫기",true))showRecords=false;}
}
}
