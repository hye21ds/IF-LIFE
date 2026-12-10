using System;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace IFLife
{
    public sealed class LifeSession : MonoBehaviour
    {
        public GameState View { get { return Snapshot==null?null:Snapshot.state; } }
        public RoomMessage Snapshot {get;private set;}
        public string LocalId {get;private set;}="";
        public string Status {get;private set;}="연결 안 됨";
        public bool IsHost {get;private set;}
        public bool IsPractice => practice != null;
        public bool ConnectionLost {get;private set;}
        public bool IsConnecting => transport != null && !IsHost && View == null && !ConnectionLost;
        public string LastError {get;private set;}="";
        public string SavedPath {get;private set;}="";
        public Catalog Content {get;private set;}
        public float SecondsLeft {get{return Mathf.Max(0,deadline-Time.realtimeSinceStartup);}}
        public static readonly string[] Emotes=RoomAuthority.Emotes;
        RoomTransport transport;RoomAuthority authority;PracticeMatch practice;
        float deadline,nextBroadcast;string pendingName,version,roomId,matchId;int pendingGoal,pendingAvatar;bool saveAttempted;
        static Catalog LoadCatalog(out string version)
        {
            var asset=Resources.Load<TextAsset>("IFLife/Cards");
            if(asset==null)throw new InvalidOperationException("IFLife/Cards.json is missing.");
            string text=asset.text.Replace("\r\n","\n");
            using(var hash=SHA256.Create())version=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");
            return new Catalog(JsonUtility.FromJson<CatalogData>(text));
        }
        public void Host(string name,int goal,int port,int avatar=0)
        {
            if (!AvatarCatalog.IsValid(avatar)) throw new ArgumentException("선택할 수 없는 캐릭터입니다.");
            Close();Content=LoadCatalog(out version);
            authority=new RoomAuthority(Content,version,()=>Time.realtimeSinceStartup,name,goal,Environment.TickCount,avatar);
            transport=new RoomTransport();
            try{transport.Host(port);}catch{Close();throw;}
            ActivateHost("방 생성 완료 / TCP "+port);
        }
        public void StartPractice(string name, int goal, int avatar=0)
        {
            Close();
            Content = LoadCatalog(out version);
            practice = new PracticeMatch(Content, version, () => Time.realtimeSinceStartup, name, goal, Environment.TickCount, avatar);
            authority = practice.Room;
            ActivateHost("혼자 연습");
        }
        void ActivateHost(string status)
        {
            IsHost = true;
            LocalId = "host";
            roomId = authority.RoomId;
            authority.Reply = (peer, message) =>
            {
                if (peer == LocalId)
                    LastError = message.text;
                else
                    transport?.Send(peer, JsonUtility.ToJson(message));
            };
            CaptureAuthorityState();
            Status = status;
        }
        void CaptureAuthorityState()
        {
            AcceptSnapshot(authority.Snapshot());
        }
        void AcceptSnapshot(RoomMessage message)
        {
            if (message.state == null || string.IsNullOrEmpty(message.matchId) ||
                (View != null && message.state.revision < View.revision))
                return;
            if (matchId != message.matchId)
            {
                TrySaveCompleted();
                matchId = message.matchId;
                saveAttempted = false;
                SavedPath = "";
            }
            Snapshot = message;
            deadline = Time.realtimeSinceStartup + message.secondsLeft;
            TrySaveCompleted();
        }
        public void Join(string address,int port,string name,int goal,int avatar=0)
        {
            if (!AvatarCatalog.IsValid(avatar)) throw new ArgumentException("선택할 수 없는 캐릭터입니다.");
            address = (address ?? "").Trim();
            if (address.Length == 0) throw new ArgumentException("방 코드나 호스트 주소를 입력하세요.");
            if (address.StartsWith("IF-", StringComparison.OrdinalIgnoreCase))
            {
                if (!LanRoomCode.TryDecode(address, out string ipv4))
                    throw new ArgumentException("방 코드는 IF- 뒤에 16진수 8자리를 입력하세요.");
                address = ipv4;
            }
            Close();Content=LoadCatalog(out version);pendingName=name;pendingGoal=goal;pendingAvatar=avatar;
            transport=new RoomTransport();transport.Connect(address,port);Status="접속 중";
        }
        public void Command(string kind,int choice=0,string text="")
        {
            if((transport==null&&!IsPractice)||ConnectionLost)return;
            LastError="";
            var message=new RoomMessage{kind=kind,choice=choice,text=text,revision=View==null?0:View.revision,protocol=RoomAuthority.Protocol,roomId=roomId};
            if (!IsHost)
            {
                transport.Send("server", JsonUtility.ToJson(message));
                return;
            }
            if (kind != "rematch")
            {
                authority.Handle("host", message);
                return;
            }
            if (IsPractice) return;
            if (View?.finished == true)
            {
                // Send the completed state before switching matches, even between normal broadcasts.
                CaptureAuthorityState();
                BroadcastSnapshot();
            }
            if (authority.Handle("host", message))
            {
                CaptureAuthorityState();
                BroadcastSnapshot();
            }
        }
        void Update(){Pump();}
        public void Pump()
        {
            if (IsPractice)
            {
                practice.Tick();
                CaptureAuthorityState();
                return;
            }
            if(transport==null)return;
            RoomTransport.Incoming incoming;int count=0;
            while(count++<64&&transport.Inbox.TryDequeue(out incoming)){
                if(incoming.kind==IncomingKind.Connected){authority.Connected(incoming.peer);continue;}
                if(incoming.kind!=IncomingKind.Message){
                    if(IsHost)authority.Disconnected(incoming.peer);
                    else {Status=incoming.kind==IncomingKind.Error?incoming.text:"호스트와 연결이 종료됐습니다.";ConnectionLost=true;transport.Dispose();transport=null;return;}
                    continue;
                }
                try{
                    var message=JsonUtility.FromJson<RoomMessage>(incoming.text);if(message==null)continue;
                    if(IsHost)authority.Handle(incoming.peer,message);
                    else if(message.kind=="welcome"){
                        if(message.protocol!=RoomAuthority.Protocol||message.contentVersion!=version)throw new InvalidOperationException("호스트와 프로그램/사건 데이터 버전이 다릅니다.");
                        LocalId=message.id;roomId=message.roomId;
                        transport.Send("server",JsonUtility.ToJson(new RoomMessage{kind="join",name=pendingName,goal=pendingGoal,avatar=pendingAvatar,protocol=RoomAuthority.Protocol,roomId=roomId,contentVersion=version}));
                    }else if(message.kind=="state"&&message.protocol==RoomAuthority.Protocol&&message.roomId==roomId){
                        AcceptSnapshot(message);Status="연결됨";
                    }else if(message.kind=="error")LastError=message.text;
                }catch(Exception e){
                    Status="메시지 처리 오류: "+e.Message;
                    if(!IsHost){ConnectionLost=true;transport.Dispose();transport=null;return;}
                }
            }
            if(!IsHost)return;
            foreach(var peer in authority.ExpiredHandshakes()){transport.Disconnect(peer);authority.Disconnected(peer);}
            authority.Tick();CaptureAuthorityState();
            if(Time.realtimeSinceStartup>=nextBroadcast)BroadcastSnapshot();
        }
        void BroadcastSnapshot()
        {
            nextBroadcast = Time.realtimeSinceStartup + 0.1f;
            string frame = JsonUtility.ToJson(Snapshot);
            foreach (var player in View.players)
                if (player.id != LocalId && player.connected)
                    transport.Send(player.id, frame);
        }
        void TrySaveCompleted()
        {
            if(saveAttempted||View==null||!View.finished)return;
            saveAttempted=true;
            try{var record=MatchRecord.Capture(matchId,version,View,Content,IsPractice);SavedPath=MatchFiles.Save(ResultsDirectory,record,r=>JsonUtility.ToJson(r,true));}
            catch(Exception e){LastError="결과 저장 실패: "+e.Message;}
        }
        public void RetrySave(){saveAttempted=false;TrySaveCompleted();}
        public static string ResultsDirectory {get{return Path.Combine(Application.persistentDataPath,"IFLife","Results");}}
        public static List<MatchRecord> LoadRecords(out string error)
        {
            error="";var records=new List<MatchRecord>();if(!Directory.Exists(ResultsDirectory))return records;
            foreach(var file in new DirectoryInfo(ResultsDirectory).GetFiles("*.json").OrderByDescending(f=>f.LastWriteTimeUtc).Take(20))
                try{records.Add(MatchFiles.Load(file.FullName,json=>JsonUtility.FromJson<MatchRecord>(json)));}
                catch(Exception){error="형식이 맞지 않는 기록은 표시하지 않았습니다.";}
            return records;
        }
        public string DescribeDecision(string history)
        {
            var parts=history.Split(':');int index;var card=Content==null?null:Content.Cards.FirstOrDefault(c=>c.id==parts[0]);
            return card!=null&&parts.Length==2&&int.TryParse(parts[1],out index)&&index>=0&&index<card.choices.Length?card.title+" → "+card.choices[index].text:history;
        }
        public void Close()
        {
            if(transport!=null)transport.Dispose();transport=null;authority=null;practice=null;Snapshot=null;
            IsHost=false;ConnectionLost=false;LocalId="";roomId="";matchId=null;deadline=0;nextBroadcast=0;Status="연결 안 됨";
            LastError="";SavedPath="";Content=null;saveAttempted=false;
        }
        void OnDestroy(){Close();}
    }
}
