using System;
using UnityEngine;
namespace IFLife
{
    [RequireComponent(typeof(LifeSession))]
    public sealed class PrototypeUI : MonoBehaviour
    {
        LifeSession session;string playerName="Player",address="127.0.0.1",chat="";int goal;
        Vector2 scroll;Font font;
        void Awake(){session=GetComponent<LifeSession>();font=Font.CreateDynamicFontFromOSFont("Malgun Gothic",16);}
        void OnGUI()
        {
            GUI.skin.font=font;GUILayout.BeginArea(new Rect(20,20,Mathf.Min(Screen.width-40,1050),Screen.height-40),GUI.skin.box);
            scroll=GUILayout.BeginScrollView(scroll);GUILayout.Label("IF LIFE / JONGSEO prototype — "+session.Status);
            try{Draw();}catch(Exception e){GUILayout.Label(e.Message);}
            GUILayout.EndScrollView();GUILayout.EndArea();
        }
        void Draw()
        {
            if(session.View==null){
                GUILayout.Label("이름 (1~20자)");playerName=GUILayout.TextField(playerName,20);
                goal=GUILayout.SelectionGrid(goal,new[]{"경제적 안정","행복한 일상","균형 있는 생활"},3);
                address=GUILayout.TextField(address,100);
                if(GUILayout.Button("방 만들기 (TCP 7777)"))session.Host(playerName,goal,7777);
                if(GUILayout.Button("IP로 참가"))session.Join(address,7777,playerName,goal);return;
            }
            var s=session.View;
            foreach(var p in s.players)GUILayout.Label(p.name+(p.id==session.LocalId?" (나)":"")+" | "+(p.connected?"접속":"연결 끊김")+" | 돈 "+p.money+" 지식 "+p.knowledge+" 건강 "+p.health+" 행복 "+p.happiness+" 관계 "+p.relations+" | 보유 아이템 "+p.items.Count);
            if(!s.started){if(GUILayout.Button("준비 완료"))session.Command("ready");if(session.IsHost&&GUILayout.Button("게임 시작"))session.Command("start");}
            else if(s.finished){foreach(var p in s.players){GUILayout.Label(p.name+" : "+p.ending+" / 목표 "+(LifeGame.GoalMet(p)?"달성":"미달성"));GUILayout.Label(string.Join(" → ",p.history.ToArray()));}}
            else {
                GUILayout.Label("단계 "+s.stage+" / "+(s.round+1)+"라운드 / 주사위 "+s.dice);
                GUILayout.Label(s.card.title);
                bool allowed=!session.ConnectionLost&&(s.community||s.players[s.turn].id==session.LocalId);
                GUI.enabled=allowed;
                if(!s.community){var owner=s.players[s.turn];foreach(int item in owner.items.ToArray())if(GUILayout.Button("아이템 사용: "+new[]{"교재","헬스","취미","모임 초대","생활비","비용 할인"}[item]))session.Command("item",item);}
                for(int i=0;i<s.card.choices.Length;i++){
                    var c=s.card.choices[i];
                    if(GUILayout.Button(c.text+" | 돈 "+c.money+" 지식 "+c.knowledge+" 건강 "+c.health+" 행복 "+c.happiness+" 관계 "+c.relations))session.Command(s.community?"vote":"choose",i);
                }
                GUI.enabled=true;
                if(s.community)for(int i=0;i<s.players.Count;i++)GUILayout.Label(s.players[i].name+" : "+(s.votes[i]<0?"선택 중":s.votes[i]==0?"참여":"쉬기"));
                GUILayout.Label("남은 시간 "+Mathf.CeilToInt(session.SecondsLeft));
            }
            GUILayout.BeginHorizontal();foreach(var emote in LifeSession.Emotes)if(GUILayout.Button(emote))session.Command("emote",0,emote);GUILayout.EndHorizontal();
            chat=GUILayout.TextField(chat,60);if(GUILayout.Button("채팅 보내기")){session.Command("chat",0,chat);chat="";}
            foreach(var entry in s.feed)GUILayout.Label(entry);
            if(session.Snapshot.chat!=null)foreach(var entry in session.Snapshot.chat)GUILayout.Label(entry.name+": "+entry.text);
            if(session.Snapshot.emotes!=null)foreach(var emote in session.Snapshot.emotes)GUILayout.Label(emote.playerId+": "+emote.text+" ("+Mathf.CeilToInt(emote.secondsLeft)+"초)");
            if(GUILayout.Button("연결 종료"))session.Close();
        }
    }
}
