using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp : MonoBehaviour {
    LifeGame game; NetworkSessionManager net; bool network,client,started,saved,showRecords,settings,chatOpen=true;
    int me,sequence,selectedPlayer,previewAvatar,previewGoal; float sync,lastChat=-5,lastReaction=-5;
    string playerName="혜나",address="127.0.0.1",chatInput="",notice="",recordText="";
    string[] names={"혜나","종서","하늘","나래"}; Vector2 chatScroll,historyScroll,recordScroll;
    Font font; Texture2D white; GUIStyle label,button,field; float uiScale;
    readonly Color ink=new Color(.15f,.12f,.10f),muted=new Color(.50f,.43f,.32f),paper=new Color(.97f,.94f,.86f),panel=new Color(.96f,.92f,.83f);
    readonly Color[] colors={new Color(.22f,.49f,.43f),new Color(.85f,.57f,.35f),new Color(.48f,.49f,.69f),new Color(.71f,.43f,.47f),new Color(.39f,.59f,.65f),new Color(.58f,.63f,.39f)};
    readonly string[] reactions={"박수","축하","응원","놀람","슬픔","고민"};
    public static bool BootToDemo;
    public LifeGame Game {get{return game;}}
    void Awake(){Input.imeCompositionMode=IMECompositionMode.On;Application.runInBackground=true;Application.targetFrameRate=60;game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Arial"},18);white=Texture2D.whiteTexture;chatOpen=false;InitializeLogin();if(BootToDemo){SetupLocal();StartGame();BootToDemo=false;} }
    void OnDestroy(){ReleaseFinalReview();ReleaseTurningWheel();ReleaseBoardIcons();if(balancedBoardArt!=null&&balancedBoardArt.name=="IF LIFE natural board")Destroy(balancedBoardArt);net?.Dispose();ResetPhysicalDice();Input.imeCompositionMode=IMECompositionMode.Auto;}
    void OnApplicationFocus(bool focused){if(focused)Input.imeCompositionMode=IMECompositionMode.On;}
    void Start(){if(System.Environment.GetCommandLineArgs().Contains("-qa-ui")){qaMode=true;StartCoroutine(ReviewScreens());}else if(System.Environment.GetCommandLineArgs().Contains("-qa-preview")){SetupLocal();StartGame();StartCoroutine(SavePreview());}}
    void SetupLocal(){ResetCharacterPresentation();net?.Dispose();net=null;network=false;client=false;me=0;game.s=new Session();for(int i=0;i<2;i++){game.Add(names[i],i,i);game.s.players[i].ready=true;}started=true;saved=false;notice="한 PC에서 현재 차례의 플레이어가 번갈아 선택합니다.";}
    void StartGame(){if(!network){for(int i=0;i<game.s.players.Count;i++){var p=game.s.players[i];if(string.IsNullOrWhiteSpace(p.name))p.name="플레이어 "+(i+1);while(game.s.players.Take(i).Any(q=>q.name==p.name))p.name+="2";}}if(game.StartPositionGame()){saved=false;notice="";}}
    void Update(){
        UpdatePhysicalDice();
        UpdateGameAudio();
        if(auth!=null&&auth.NeedsRefresh&&!authBusy)StartCoroutine(RefreshAccount());
        if(LoginRequired)return;
        foreach(var p in game.s.players)p.reactionUntil=Math.Max(0,p.reactionUntil-Time.unscaledDeltaTime);
        if(net!=null){while(net.inbox.TryDequeue(out var incoming))Receive(incoming);}
        UpdateBoardMovement();
        UpdateCharacterPresentation();
        if(!client){if(!qaMode&&!DiceVisible&&!BoardMoving&&!CharacterGrowthVisible)game.Tick(Time.unscaledDeltaTime);if(network){sync+=Time.unscaledDeltaTime;if(sync>.2f){sync=0;net.Broadcast(JsonUtility.ToJson(new Packet{type="state",state=game.s}));}}}
        UpdateCharacterPresentation();
        if(game.s.phase=="ending"&&!saved&&!qaMode){saved=true;try{Directory.CreateDirectory(RecordsPath);var record=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));record.chat.Clear();record.conversation?.Clear();File.WriteAllText(Path.Combine(RecordsPath,DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json"),JsonUtility.ToJson(record,true));notice="이번 인생의 기록을 저장했습니다.";}catch(Exception e){notice="기록 저장 실패: "+e.Message;}}
    }
    public static string RecordsPath {get{return Path.Combine(Application.persistentDataPath,"Records");}}
    void Receive(NetworkSessionManager.Incoming incoming){
        if(incoming.text=="CONNECTED")return;
        if(incoming.text=="DISCONNECTED"){if(client){notice="방장과의 연결이 끊겼습니다. 메인으로 돌아가 새로 시작하세요.";game.s.running=false;game.DismissItemCard();}else if(incoming.peer.player>=0){game.s.players[incoming.peer.player].connected=false;game.Log(game.s.players[incoming.peer.player].name+" · 연결 끊김, 기본 선택으로 진행");}return;}
        try{var p=JsonUtility.FromJson<Packet>(incoming.text);if(client){if(p.type=="welcome")me=p.player;if(p.type=="state"){bool retry=game.s.phase=="ending"&&p.state.phase=="lobby";game.s=p.state;started=true;if(retry)ResetMatchViews();}if(p.type=="error")notice=p.text;return;}
            if(p.type=="join"){if(game.s.phase!="lobby"||game.s.players.Count>=4||incoming.peer.player>=0){net.Send(incoming.peer,JsonUtility.ToJson(new Packet{type="error",text="시작한 방이거나 정원 4명이 찼습니다."}));return;}string n=(p.text??"친구").Trim();if(n.Length>12)n=n.Substring(0,12);if(string.IsNullOrEmpty(n))n="친구";while(game.s.players.Any(x=>x.name==n))n+="2";game.Add(n,p.value%4,0);incoming.peer.player=game.s.players.Count-1;net.Send(incoming.peer,JsonUtility.ToJson(new Packet{type="welcome",player=incoming.peer.player}));return;}
            if(incoming.peer.player<0||p.sequence<=incoming.peer.lastSequence)return;incoming.peer.lastSequence=p.sequence;p.player=incoming.peer.player;Execute(p);
        }catch(Exception e){Debug.LogWarning("Invalid packet: "+e.Message);}
    }
    void Send(string type,int value=0,string text="",int player=-1){var p=new Packet{type=type,value=value,text=text,player=player<0?(network?me:game.s.turn):player,serial=game.s.serial,sequence=++sequence};if(client)net.Send(net.server,JsonUtility.ToJson(p));else Execute(p);}
    void Execute(Packet p){
        var s=game.s;if(p.player<0||p.player>=s.players.Count)return;var who=s.players[p.player];
        if(p.type=="ready"&&s.phase=="lobby"){who.ready=!who.ready;return;}
        if(p.type=="goal"&&s.phase=="lobby"){who.goal=Mathf.Clamp(p.value,0,2);return;}
        if(p.type=="avatar"&&s.phase=="lobby"){who.avatar=Mathf.Clamp(p.value,0,3);return;}
        if(p.type=="chat"){if(string.IsNullOrWhiteSpace(p.text))return;s.chat.Add(who.name+"  "+p.text.Substring(0,Math.Min(60,p.text.Length)));if(s.chat.Count>30)s.chat.RemoveAt(0);game.RecordConversation("chat",who,p.text.Substring(0,Math.Min(60,p.text.Length)));return;}
        if(p.type=="reaction"){who.reaction=reactions[Mathf.Clamp(p.value,0,5)];who.reactionUntil=3;game.RecordConversation("reaction",who,who.reaction);return;}
        if(p.serial!=s.serial)return;
        if(p.type=="retry"){if((!network||p.player==0)&&game.RetryMatch())ResetMatchViews();return;}
        if(p.type=="jump-stage"){if((!network||p.player==0)&&!DiceVisible&&!BoardMoving&&!CharacterGrowthVisible&&game.JumpToStage(p.value)){saved=false;ResetPhysicalDice();boardOnly=false;inventoryOpen=false;inspectedPlayer=-1;notice=(p.value+1)+"단계로 이동했습니다. 능력치·기록 유지 / 자유 진행으로 전환됩니다.";}return;}
        if(p.type=="vote"){game.Vote(p.player,p.value);return;}
        if(p.player!=s.turn)return;
        if(p.type=="dismiss-item"){game.DismissItemCard();return;}
        if(s.itemPopupRemaining>0||BoardMoving||CharacterGrowthVisible)return;
        if(p.type=="confirm-choice")game.ConfirmChoiceResult();
        if(p.type=="navigation-route")game.SelectNavigationRoute(p.value);
        if(p.type=="career")game.SelectCareer(p.value);if(p.type=="grow")game.Grow(p.value);if(p.type=="review")game.CompleteReview();if(p.type=="roulette")game.SpinTurning();if(p.type=="turning-next")game.NextTurning();
        if(p.type=="roll")BeginPhysicalRoll();if(p.type=="choose")game.Choose(p.value);if(p.type=="next")game.Next();if(p.type=="item")game.UseItem(p.value);if(p.type=="reward")game.ResolveReward(p.value);
    }
    void Host(){try{net?.Dispose();net=new NetworkSessionManager();net.Host();game.s=new Session();game.Add(playerName,previewAvatar,previewGoal);network=true;client=false;me=0;started=true;notice="같은 Wi-Fi / LAN에서 접속할 수 있습니다. 방 주소: "+LocalIP()+":24740";}catch(Exception e){notice="방 생성 실패: "+e.Message;}}
    void Join(){try{net?.Dispose();net=new NetworkSessionManager();net.Connect(address.Trim());network=true;client=true;me=0;net.Send(net.server,JsonUtility.ToJson(new Packet{type="join",text=playerName,value=previewAvatar}));notice="방에 연결 중입니다.";}catch(Exception e){notice="연결 실패: "+e.Message;net?.Dispose();net=null;client=false;network=false;}}
    string LocalIP(){try{return System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()).First(x=>x.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&!System.Net.IPAddress.IsLoopback(x)).ToString();}catch{return "127.0.0.1";}}

}
}

