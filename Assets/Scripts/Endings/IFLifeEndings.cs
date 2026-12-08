using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 엔딩 회고와 지난 인생 기록 화면
public partial class IFLifeApp {
    void EndingScreen(){
        Frame(new Rect(19,161,1558,696),true);Txt(new Rect(55,181,1490,55),"우리의 인생 회고 게시판",34,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(55,242,1490,28),"인생 성장도 100/100 · 직업별 3가지, 총 36가지 엔딩",17,muted,false,TextAnchor.MiddleCenter);
        float step=1490f/game.s.players.Count;for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];float x=55+i*step;Frame(new Rect(x,293,step-16,226));DrawCharacterPortrait(new Rect(x+15,308,70,70),p.avatar,5);if(game.CareerOf(p)!=null)EventIcon(game.CareerOf(p).icon,new Rect(x+30,406,42,40));Txt(new Rect(x+86,316,step-110,45),p.name+" · "+(game.CareerOf(p)?.name??p.route),21,cream,true);Txt(new Rect(x+21,379,step-57,72),game.GetEnding(p).title,25,gold,true,TextAnchor.MiddleCenter);if(Button(new Rect(x+21,467,step-57,36),LifeGame.GoalMet(p)?"✓ 목표 달성 · 이야기 보기":"나의 선택과 이야기 보기",selectedPlayer==i))selectedPlayer=i;
        }
        selectedPlayer=Mathf.Clamp(selectedPlayer,0,game.s.players.Count-1);var person=game.s.players[selectedPlayer];Txt(new Rect(57,545,850,53),game.GetEnding(person).description,20,ink,true);Stats(person,new Rect(975,546,526,78));
        string follow=string.Join("\n",person.history.Where(h=>h.tags!=null&&h.tags.Length>0).Reverse().Take(3).Select(h=>h.title+" · "+h.choice));
        Txt(new Rect(57,609,850,80),"성장도 "+LifeGame.Growth(person)+"/100 · 중요 선택 3개\n"+follow,16,muted);
        historyScroll=GUI.BeginScrollView(new Rect(57,691,1447,122),historyScroll,new Rect(0,0,1417,person.history.Count*59));for(int i=0;i<person.history.Count;i++){var h=person.history[i];Txt(new Rect(0,i*59,1400,53),h.title+"  /  "+h.choice+"\n"+h.effect,16,ink);}GUI.EndScrollView();
        if(Button(new Rect(1167,105,195,39),"다시 시작하기",true)){SetupLocal();}if(Button(new Rect(1373,105,200,39),"함께 대화하기"))chatOpen=true;
    }

    void ReadRecords(){try{recordText=Directory.Exists(RecordsPath)?string.Join("\n\n",Directory.GetFiles(RecordsPath,"*.json").OrderByDescending(f=>f).Take(10).Select(f=>{var s=JsonUtility.FromJson<Session>(File.ReadAllText(f));return Path.GetFileNameWithoutExtension(f)+"\n"+string.Join("\n",s.players.Select(p=>p.name+" · "+game.GetEnding(p).title));})):"아직 완료한 인생이 없습니다.";if(string.IsNullOrEmpty(recordText))recordText="아직 완료한 인생이 없습니다.";}catch(Exception e){recordText=e.Message;}}

    void RecordsScreen(){Fill(new Rect(0,0,1600,900),new Color(0,0,0,.72f));Frame(new Rect(330,105,940,688),true);Txt(new Rect(375,135,850,56),"지난 인생의 기록",33,ink,true,TextAnchor.MiddleCenter);Rule(383,213,834);recordScroll=GUI.BeginScrollView(new Rect(383,244,834,435),recordScroll,new Rect(0,0,800,Math.Max(435,recordText.Split('\n').Length*32)));Txt(new Rect(0,0,790,2500),recordText,19,ink);GUI.EndScrollView();if(Button(new Rect(1003,716,214,48),"닫기",true))showRecords=false;}
}
}
