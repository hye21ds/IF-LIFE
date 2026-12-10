using System;
using System.Collections.Generic;
using System.Linq;

namespace IFLife
{
    [Serializable] public class ChatEntry { public int sequence; public string playerId,name,text; }
    [Serializable] public class EmoteView { public string playerId,text; public float secondsLeft; }
    [Serializable] public class RoomMessage
    {
        public string kind,id,name,text,roomId,matchId,contentVersion;
        public int protocol,goal,avatar,revision,choice;
        public float secondsLeft;
        public GameState state;
        public ChatEntry[] chat;
        public EmoteView[] emotes;
    }

    /// <summary>Single-threaded host authority. Supply a monotonic clock for timers and repeatable tests.</summary>
    public sealed class RoomAuthority
    {
        public const int Protocol=3;
        public static readonly string[] Emotes={"박수","축하","응원","놀람","슬픔","고민"};
        public LifeGame Game { get; private set; }
        public readonly string RoomId=Guid.NewGuid().ToString("N");
        public string MatchId { get; private set; }
        public Action<string,RoomMessage> Reply;
        readonly Catalog catalog;
        readonly Random random;
        readonly string contentVersion;
        readonly Func<double> clock;
        readonly HashSet<string> connections=new HashSet<string>();
        readonly Dictionary<string,double> handshakes=new Dictionary<string,double>();
        readonly Dictionary<string,double> socialTimes=new Dictionary<string,double>();
        readonly Dictionary<string,EmoteView> activeEmotes=new Dictionary<string,EmoteView>();
        readonly Dictionary<string,double> emoteExpiry=new Dictionary<string,double>();
        readonly List<ChatEntry> chat=new List<ChatEntry>();
        string phase="";double deadline;int chatSequence;
        public RoomAuthority(Catalog catalog,string version,Func<double> clock,string hostName,int goal,int seed,int avatar=0)
        {
            this.clock=clock??throw new ArgumentNullException(nameof(clock));contentVersion=version;
            this.catalog = catalog;
            random = new Random(seed);
            MatchId = RoomId;
            Game=new LifeGame(catalog,seed);Game.Join("host",hostName,goal,avatar);
        }
        public void Connected(string peer)
        {
            connections.Add(peer);handshakes[peer]=clock()+8;
            Send(peer,new RoomMessage{kind="welcome",id=peer,protocol=Protocol,roomId=RoomId,matchId=MatchId,contentVersion=contentVersion});
        }
        public void Disconnected(string peer)
        {
            connections.Remove(peer);handshakes.Remove(peer);Game.Disconnect(peer);
            socialTimes.Remove(peer);activeEmotes.Remove(peer);emoteExpiry.Remove(peer);
        }
        public bool Handle(string peer,RoomMessage message)
        {
            if(message==null||string.IsNullOrEmpty(message.kind))return false;
            if(peer!="host"&&!connections.Contains(peer))return false;
            if(peer!="host"&&(message.protocol!=Protocol||message.roomId!=RoomId))return Reject(peer,"접속 버전 또는 방 정보가 일치하지 않습니다.");
            try {
                if(message.kind=="join"){
                    if(peer=="host"||message.contentVersion!=contentVersion)return Reject(peer,"사건 데이터 버전이 다릅니다. 같은 커밋으로 맞춰 주세요.");
                    Game.Join(peer,message.name,message.goal,message.avatar);handshakes.Remove(peer);return true;
                }
                var player=Game.State.players.Find(p=>p.id==peer);
                if(player==null||!player.connected)return Reject(peer,"참가 등록이 필요합니다.");
                bool success;
                switch(message.kind){
                    case "ready":Game.Ready(peer);success=true;break;
                    case "avatar":
                        if (!AvatarCatalog.IsValid(message.choice)) return Reject(peer,"선택할 수 없는 캐릭터입니다.");
                        if (!Game.SelectAvatar(peer,message.choice)) return Reject(peer,"캐릭터는 게임 시작 전에 고를 수 있습니다.");
                        success=true;break;
                    case "start":if(peer!="host")return Reject(peer,"방장만 시작할 수 있습니다.");Game.Start();success=true;break;
                    case "rematch":
                        if (peer != "host") return Reject(peer, "방장만 다시 시작할 수 있습니다.");
                        if (!Game.State.finished) return Reject(peer, "게임이 끝난 뒤 다시 시작할 수 있습니다.");
                        PrepareRematch();
                        success = true;
                        break;
                    case "choose":success=Game.Choose(peer,message.revision,message.choice);break;
                    case "vote":success=Game.Vote(peer,message.revision,message.choice);break;
                    case "item":success=Game.UseItem(peer,message.revision,message.choice);break;
                    case "replaceItem":success=Game.ResolveReward(peer,message.revision,message.choice);break;
                    
                    case "chat":case "emote":success=Social(peer,player,message);break;
                    default:return Reject(peer,"알 수 없는 요청입니다.");
                }
                if(!success)return Reject(peer,"지금 사용할 수 없는 선택입니다. 현재 차례와 비용을 확인하세요.");
                RefreshPhase();return true;
            }catch(ArgumentException e){return Reject(peer,e.Message);}catch(InvalidOperationException e){return Reject(peer,e.Message);}
        }
        void PrepareRematch()
        {
            var previous = Game.State;
            var next = new LifeGame(catalog, random.Next());
            foreach (var player in previous.players)
                if (player.connected && (player.id == "host" || connections.Contains(player.id)))
                    next.Join(player.id, player.name, player.goal, player.avatar);

            next.State.revision = previous.revision + 1;
            Game = next;
            MatchId = Guid.NewGuid().ToString("N");
            phase = "";
            deadline = 0;
            socialTimes.Clear();
            activeEmotes.Clear();
            emoteExpiry.Clear();
        }
        bool Social(string peer,Player player,RoomMessage message)
        {
            string text=(message.text??"").Trim();
            if(text.Length==0||text.Length>60||text.Any(char.IsControl))return false;
            if(message.kind=="emote"&&Array.IndexOf(Emotes,text)<0)return false;
            double previous;if(socialTimes.TryGetValue(peer,out previous)&&clock()-previous<2)return false;
            socialTimes[peer]=clock();
            if(message.kind=="emote"){
                activeEmotes[peer]=new EmoteView{playerId=peer,text=text};emoteExpiry[peer]=clock()+3;
            }else{
                chat.Add(new ChatEntry{sequence=++chatSequence,playerId=peer,name=player.name,text=text});
                if(chat.Count>30)chat.RemoveAt(0);
            }
            return true;
        }
        void RefreshPhase()
        {
            var s=Game.State;if(!s.started||s.finished)return;
            var owner=s.players.Find(p=>p.id==s.rewardOwner);
            string next=s.stage+":"+s.round+":"+s.turn+":"+s.community+":"+s.rewardOwner+":"+(owner==null?0:owner.pendingRewards.Count);
            if(next!=phase){phase=next;deadline=clock()+(s.community||owner!=null?15:20);}
        }
        public void Tick()
        {
            RefreshPhase();var s=Game.State;
            if(s.started&&!s.finished){
                if(s.rewardOwner!=""){
                    if(clock()>=deadline||!s.players.Find(p=>p.id==s.rewardOwner).connected)Game.Timeout();
                }
                else if(s.community&&s.players.Select((p,i)=>!p.connected||s.votes[i]>=0).All(x=>x))Game.FinishCommunity();
                else if(clock()>=deadline||(!s.community&&!s.players[s.turn].connected))Game.Timeout();
                RefreshPhase();
            }
        }
        public string[] ExpiredHandshakes(){return handshakes.Where(p=>clock()>=p.Value).Select(p=>p.Key).ToArray();}
        public RoomMessage Snapshot()
        {
            RefreshPhase();var s=Game.State;
            return new RoomMessage{kind="state",protocol=Protocol,roomId=RoomId,matchId=MatchId,contentVersion=contentVersion,state=s,
                secondsLeft=!s.started||s.finished?0:(float)Math.Max(0,deadline-clock()),chat=chat.ToArray(),
                emotes=activeEmotes.Where(p=>emoteExpiry[p.Key]>clock()).Select(p=>new EmoteView{playerId=p.Key,text=p.Value.text,secondsLeft=(float)(emoteExpiry[p.Key]-clock())}).ToArray()};
        }
        bool Reject(string peer,string reason){Send(peer,new RoomMessage{kind="error",text=reason});return false;}
        void Send(string peer,RoomMessage message){if(Reply!=null)Reply(peer,message);}
    }
}
