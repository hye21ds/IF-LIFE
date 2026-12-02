using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace IFLife
{
    [RequireComponent(typeof(LifeSession))]
    public sealed class PrototypeUI : MonoBehaviour
    {
        static readonly string[] ItemNames={"교재","헬스","취미","모임 초대","생활비","비용 할인"};
        static readonly string[] Routes={"취업","창업","대학원 진학"};
        LifeSession session;string playerName="Player",address="127.0.0.1",chat="",error="";int goal,expanded=-1;
        Vector2 scroll;Font font;bool showRecords;List<MatchRecord> records=new List<MatchRecord>();
        void Awake(){session=GetComponent<LifeSession>();font=Font.CreateDynamicFontFromOSFont("Malgun Gothic",16);}
        void OnGUI()
        {
            GUI.skin.font=font;
            GUILayout.BeginArea(new Rect(20,20,Mathf.Min(Screen.width-40,1050),Screen.height-40),GUI.skin.box);
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.Label("IF LIFE / "+session.Status);
            if(error!="")GUILayout.Label(error);
            if(session.LastError!="")GUILayout.Label(session.LastError);
            try{Draw();}catch(Exception e){error=e.Message;}
            finally{GUI.enabled=true;}
            GUILayout.EndScrollView();GUILayout.EndArea();
        }
        void Draw()
        {
            if(session.View==null){DrawLobby();return;}
            var state=session.View;
            for(int i=0;i<state.players.Count;i++){
                var p=state.players[i];string emote="";
                if(session.Snapshot.emotes!=null){var shown=session.Snapshot.emotes.FirstOrDefault(e=>e.playerId==p.id);if(shown!=null)emote=" / "+shown.text;}
                GUILayout.Label("P"+(i+1)+" "+p.name+(p.id==session.LocalId?" (나)":"")+" / "+(p.connected?(p.ready?"준비 완료":"준비 중"):"연결 끊김")+(p.route>=0?" / "+Routes[p.route]:"")+emote);
                GUILayout.Label("돈 "+p.money+" | 지식 "+p.knowledge+" | 건강 "+p.health+" | 행복 "+p.happiness+" | 관계 "+p.relations);
            }
            if(!state.started){
                GUI.enabled=!session.ConnectionLost;
                if(GUILayout.Button("준비 완료"))session.Command("ready");
                if(session.IsHost&&GUILayout.Button("게임 시작"))session.Command("start");
            }else if(state.finished){
                for(int i=0;i<state.players.Count;i++){
                    var p=state.players[i];
                    if(GUILayout.Button(p.name+" : "+p.ending+" / 목표 "+(LifeGame.GoalMet(p)?"달성":"미달성")))expanded=expanded==i?-1:i;
                    if(expanded==i)foreach(var decision in p.history)GUILayout.Label(session.DescribeDecision(decision));
                }
                GUILayout.Label(session.SavedPath==""?"결과 저장 대기 또는 실패":"이 PC에 결과를 저장했습니다.");
                if(session.SavedPath==""&&GUILayout.Button("결과 저장 다시 시도"))session.RetrySave();
            }else{
                GUILayout.Label("단계 "+state.stage+" / "+(state.round+1)+"라운드 / 주사위 "+state.dice+" / 남은 시간 "+Mathf.CeilToInt(session.SecondsLeft));
                DrawBoard(state);
                if(state.rewardOwner!="")DrawReward(state);
                else DrawChoices(state);
            }
            GUI.enabled=!session.ConnectionLost;
            GUILayout.BeginHorizontal();foreach(var emote in LifeSession.Emotes)if(GUILayout.Button(emote))session.Command("emote",0,emote);GUILayout.EndHorizontal();
            chat=GUILayout.TextField(chat,60);
            if(GUILayout.Button("채팅 보내기")){session.Command("chat",0,chat);chat="";}
            GUI.enabled=true;
            GUILayout.Label("최근 선택");foreach(var entry in state.feed.Skip(Math.Max(0,state.feed.Count-5)))GUILayout.Label(entry);
            GUILayout.Label("방 채팅");if(session.Snapshot.chat!=null)foreach(var entry in session.Snapshot.chat)GUILayout.Label(entry.name+": "+entry.text);
            if(GUILayout.Button("연결 종료")){session.Close();expanded=-1;}
        }
        void DrawChoices(GameState state)
        {
            GUILayout.Label(state.card.title);
            bool owner=!session.ConnectionLost&&(state.community||state.players[state.turn].id==session.LocalId);
            var player=state.players.Find(p=>p.id==session.LocalId);
            if(!state.community){
                var current=state.players[state.turn];GUILayout.Label("현재 차례: "+current.name);
                for(int i=0;i<current.items.Count;i++){
                    int item=current.items[i];GUI.enabled=owner&&!state.itemUsed&&!state.discount;
                    if(GUILayout.Button("아이템 사용: "+ItemNames[item]))session.Command("item",item);
                }
            }
            for(int i=0;i<state.card.choices.Length;i++){
                var choice=state.card.choices[i];int cost=choice.money;
                if(!state.community&&state.discount&&cost<0)cost+=Math.Min(5,-cost);
                GUI.enabled=owner&&player!=null&&player.money+cost>=0;
                string text=choice.text+" | 돈 "+cost+" 지식 "+choice.knowledge+" 건강 "+choice.health+" 행복 "+choice.happiness+" 관계 "+choice.relations;
                if(GUILayout.Button(text))session.Command(state.community?"vote":"choose",i);
            }
            GUI.enabled=true;
            if(state.community)for(int i=0;i<state.players.Count;i++)GUILayout.Label(state.players[i].name+" : "+(state.votes[i]<0?"선택 중":state.votes[i]==0?"참여":"쉬기"));
        }
        void DrawReward(GameState state)
        {
            var p=state.players.Find(x=>x.id==state.rewardOwner);
            GUILayout.Label(p.name+"의 인벤토리가 가득 찼습니다. 새 보상: "+ItemNames[p.pendingRewards[0]]);
            GUI.enabled=!session.ConnectionLost&&p.id==session.LocalId;
            for(int i=0;i<p.items.Count;i++)if(GUILayout.Button(ItemNames[p.items[i]]+" 대신 받기"))session.Command("replaceItem",i);
            if(GUILayout.Button("새 보상 포기"))session.Command("replaceItem",-1);
            GUI.enabled=true;
        }
        static void DrawBoard(GameState state)
        {
            float width=Mathf.Max(35,(Mathf.Min(Screen.width-80,1000)-32)/8);
            for(int row=0;row<5;row++){
                GUILayout.BeginHorizontal();
                for(int col=0;col<8;col++){
                    int tile=row*8+col;string occupants="";
                    for(int i=0;i<state.players.Count;i++)if(state.players[i].position==tile)occupants+="P"+(i+1)+" ";
                    GUILayout.Box((tile+1)+"\n"+occupants,GUILayout.Width(width),GUILayout.Height(45));
                }
                GUILayout.EndHorizontal();
            }
        }
        void DrawLobby()
        {
            GUILayout.Label("이름 (1~20자)");playerName=GUILayout.TextField(playerName,20);
            goal=GUILayout.SelectionGrid(goal,new[]{"경제적 안정","행복한 일상","균형 있는 생활"},3);
            address=GUILayout.TextField(address,100);
            if(GUILayout.Button("방 만들기 (TCP 7777)")){error="";session.Host(playerName,goal,7777);}
            if(GUILayout.Button("IP로 참가")){error="";session.Join(address,7777,playerName,goal);}
            if(GUILayout.Button("이전 결과 보기")){showRecords=!showRecords;if(showRecords)records=LifeSession.LoadRecords(out error);}
            if(showRecords){
                if(records.Count==0)GUILayout.Label("저장된 결과가 없습니다.");
                foreach(var record in records){
                    GUILayout.Label(record.completedUtc);
                    foreach(var p in record.players){GUILayout.Label(p.name+": "+p.ending+" / 목표 "+(p.goalMet?"달성":"미달성"));foreach(var d in p.decisions)GUILayout.Label("  "+d.title+" → "+d.choice);}
                }
            }
        }
    }
}
