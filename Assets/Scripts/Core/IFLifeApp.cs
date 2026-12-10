using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp : MonoBehaviour {
    LifeGame game; NetworkSessionManager net; bool network,client,started,saved,showRecords,settings,chatOpen=true;
    int me,sequence,selectedPlayer,previewAvatar,previewGoal; float sync,lastChat=-5,lastReaction=-5;
    string playerName="혜나",address="127.0.0.1",chatInput="",notice="",recordText="";
    const string ReduceMotionPreference="IFLife.Visual.ReduceMotion";
    public const int LanProtocolVersion=8;
    bool reduceMotion;
    string[] hostLanAddresses=Array.Empty<string>();
    int hostLanAddressIndex;
    float lanJoinDeadline;
    bool lanWelcomeReceived;
    string[] names={"혜나","종서","하늘","나래"}; Vector2 chatScroll,historyScroll,recordScroll;
    Font font; Texture2D white; GUIStyle label,button,field; float uiScale;
    readonly Color ink=new Color(.15f,.12f,.10f),muted=new Color(.50f,.43f,.32f),paper=new Color(.97f,.94f,.86f),panel=new Color(.96f,.92f,.83f);
    readonly Color[] colors={new Color(.22f,.49f,.43f),new Color(.85f,.57f,.35f),new Color(.48f,.49f,.69f),new Color(.71f,.43f,.47f),new Color(.39f,.59f,.65f),new Color(.58f,.63f,.39f)};
    readonly string[] reactions={"박수","축하","응원","놀람","슬픔","고민"};
    public static bool BootToDemo;
    public LifeGame Game {get{return game;}}
    void Awake(){Input.imeCompositionMode=IMECompositionMode.On;Application.runInBackground=true;Application.targetFrameRate=60;game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Arial"},18);white=Texture2D.whiteTexture;chatOpen=false;reduceMotion=PlayerPrefs.GetInt(ReduceMotionPreference,0)!=0;InitializeLogin();if(BootToDemo){SetupLocal();StartGame();BootToDemo=false;} }
    void OnDestroy(){ReleaseFinalReview();ReleaseEndingArt();ReleaseTurningWheel();ReleaseBoardIcons();if(balancedBoardArt!=null&&balancedBoardArt.name=="IF LIFE natural board")Destroy(balancedBoardArt);net?.Dispose();net=null;ResetPhysicalDice();Input.imeCompositionMode=IMECompositionMode.Auto;}
    void OnApplicationQuit(){SaveExitingEnding();}
    void OnApplicationFocus(bool focused){if(focused)Input.imeCompositionMode=IMECompositionMode.On;}
    void Start(){
        var args=System.Environment.GetCommandLineArgs();
        bool openEnding=args.Contains("-dev-ending");
        developmentToolsRequested=openEnding||args.Contains("-dev-tools");
        if(args.Contains("-qa-ui")){qaMode=true;StartCoroutine(ReviewScreens());}
        else if(args.Contains("-qa-preview")){SetupLocal();StartGame();StartCoroutine(SavePreview());}
        else if(openEnding)OpenDevelopmentEnding(sample:true);
    }
    void SetupLocal(){ResetDevelopmentPreview();ResetCharacterPresentation();net?.Dispose();net=null;ResetOnlineRoom();network=false;client=false;me=0;game.s=new Session();for(int i=0;i<2;i++){game.Add(names[i],i,i);game.s.players[i].ready=true;}started=true;saved=false;notice="한 PC에서 현재 차례의 플레이어가 번갈아 선택합니다.";}
    void StartGame(){if(!network){for(int i=0;i<game.s.players.Count;i++){var p=game.s.players[i];if(string.IsNullOrWhiteSpace(p.name))p.name="플레이어 "+(i+1);while(game.s.players.Take(i).Any(q=>q.name==p.name))p.name+="2";}}if(game.StartPositionGame()){game.s.sequentialFinale=!network;saved=false;notice="";}}
    void Update(){
        if(HandleDevelopmentShortcuts())return;
        UpdatePhysicalDice();
        UpdateGameAudio();
        if(auth!=null&&auth.NeedsRefresh&&!authBusy)StartCoroutine(RefreshAccount());
        if(LoginRequired)return;
        foreach(var p in game.s.players)p.reactionUntil=Math.Max(0,p.reactionUntil-Time.unscaledDeltaTime);
        var activeNetwork=net;
        if(activeNetwork!=null){
            activeNetwork.Pump();
            while(net==activeNetwork&&activeNetwork.inbox.TryDequeue(out var incoming))Receive(incoming);
        }
        if(ConnectingRoom&&Time.realtimeSinceStartup>=lanJoinDeadline)LeavePendingLanRoom(RoomConnectionTimeout());
        UpdateBoardMovement();
        UpdateCharacterPresentation();
        if(!client){
            TryStartReservedRoll(Time.unscaledDeltaTime);
            if(!qaMode&&!LocalDecisionPaused&&!DiceVisible&&!BoardMoving&&!CharacterGrowthVisible)game.Tick(Time.unscaledDeltaTime);
            if(network){sync+=Time.unscaledDeltaTime;if(sync>.2f){sync=0;BroadcastNetworkState();}}
        }
        UpdateCharacterPresentation();
        SaveCompletedRecord();
    }
    public static string RecordsPath {get{return Path.Combine(Application.persistentDataPath,"Records");}}
    void Receive(NetworkSessionManager.Incoming incoming){
        if(incoming.transportEvent&&incoming.text=="CONNECTED"){
            if(JoiningLanRoom){
                lanJoinDeadline=Time.realtimeSinceStartup+(OnlineRoom?10f:4f);
                notice="방장에게 입장을 요청하는 중입니다.";
                net.Send(net.server,JsonUtility.ToJson(new Packet{type="join",text=playerName,value=previewAvatar,goal=previewGoal,protocolVersion=LanProtocolVersion}));
            }
            return;
        }
        if(incoming.transportEvent&&incoming.text=="CONNECT_FAILED"){
            if(JoiningLanRoom)LeavePendingLanRoom("방에 연결하지 못했습니다. "+incoming.error);
            return;
        }
        if(incoming.transportEvent&&incoming.text=="ONLINE_FAILED"){
            LeavePendingLanRoom(incoming.error);
            return;
        }
        if(incoming.transportEvent&&incoming.text=="DISCONNECTED"){HandleNetworkDisconnect(incoming.peer);return;}
        try{var p=JsonUtility.FromJson<Packet>(incoming.text);if(p==null)return;
            if(client){
                if(p.type=="welcome"&&p.player>=0&&p.player<4){
                    if(p.protocolVersion!=LanProtocolVersion){
                        LeavePendingLanRoom("방장과 같은 버전의 IF LIFE를 실행해주세요.");
                        return;
                    }
                    lanWelcomeReceived=true;
                    me=p.player;
                }
                if(p.type=="state"&&p.state!=null){
                    if(!started&&!lanWelcomeReceived)return;
                    int player=p.hasPlayerIndex?p.player:me;
                    if(player<0||player>=p.state.players.Count)return;
                    if(onlineStateSync!=null&&!onlineStateSync.AcceptRevision(p.stateRevision))return;
                    bool joined=!started;
                    bool retry=game.s.phase=="ending"&&p.state.phase=="lobby";
                    me=player;
                    game.s=p.state;started=true;
                    if(joined)notice="";
                    if(retry)ResetMatchViews();
                    SaveCompletedRecord();
                }
                if(p.type=="clocks"&&started)onlineStateSync?.ApplyClocks(game.s,p);
                if(p.type=="error"){
                    if(JoiningLanRoom)LeavePendingLanRoom(p.text);
                    else notice=p.text;
                }
                return;
            }
            if(p.type=="join"){AcceptNetworkPlayer(incoming.peer,p);return;}
            if(incoming.peer.player<0||p.sequence<=incoming.peer.lastSequence)return;incoming.peer.lastSequence=p.sequence;p.player=incoming.peer.player;Execute(p);
        }catch(Exception e){Debug.LogWarning("Invalid packet: "+e.Message);}
    }
    void AcceptNetworkPlayer(NetworkSessionManager.Peer peer,Packet request){
        if(peer.closed||peer.player>=0)return;
        if(request.protocolVersion!=LanProtocolVersion){
            net.Send(peer,JsonUtility.ToJson(new Packet{type="error",text="방장과 같은 버전의 IF LIFE를 실행해주세요."}));
            net.ClosePeer(peer);
            return;
        }
        if(game.s.phase!="lobby"||game.s.players.Count>=4){
            string reason=game.s.phase!="lobby"?"이미 시작한 방입니다. 방장이 다시 대기실을 열면 참가할 수 있습니다.":"방 정원 4명이 찼습니다. 빈 자리가 생기면 다시 참가할 수 있습니다.";
            net.Send(peer,JsonUtility.ToJson(new Packet{type="error",text=reason}));
            net.ClosePeer(peer);
            return;
        }
        string name=(request.text??"친구").Trim();
        if(name.Length>12)name=name.Substring(0,12);
        if(string.IsNullOrEmpty(name))name="친구";
        while(game.s.players.Any(p=>p.name==name))name+="2";
        game.Add(name,Mathf.Clamp(request.value,0,3),Mathf.Clamp(request.goal,0,2));
        peer.player=game.s.players.Count-1;
        net.Send(peer,JsonUtility.ToJson(new Packet{type="welcome",player=peer.player,protocolVersion=LanProtocolVersion}));
        onlineStateSync?.RequireSnapshot();
        BroadcastNetworkState();
    }
    void HandleNetworkDisconnect(NetworkSessionManager.Peer peer){
        if(client){
            if(JoiningLanRoom){
                LeavePendingLanRoom("입장 전에 연결이 끊겼습니다. 방장에게 방 상태를 확인해주세요.");
                return;
            }
            ReturnHome();
            boardOnly=helpOpen=settings=showRecords=false;
            negativeBagTab=false;
            notice="방장과의 연결이 끊겼습니다. 메인 메뉴에서 다시 시작할 수 있습니다.";
            return;
        }
        int index=peer.player;
        peer.player=-1;
        net?.ForgetPeer(peer);
        var players=game.s.players;
        if(index<0||index>=players.Count)return;
        if(game.s.phase=="lobby"){
            notice=players[index].name+" 님이 방을 나갔습니다.";
            int[] newIndices=Enumerable.Range(0,players.Count).Select(i=>i<index?i:i==index?-1:i-1).ToArray();
            players.RemoveAt(index);
            RemapNetworkPlayers(newIndices);
            return;
        }
        players[index].connected=false;
        game.ClearRollReservation(index);
        game.Log(players[index].name+" · 연결 끊김, 기본 선택으로 진행");
    }
    void BroadcastNetworkState(){
        if(net==null)return;
        var state=game.s;
        if(state.phase=="retirement"){
            // Share readiness without revealing the host's pending ballots.
            state=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state));
            state.retirementChoices=Array.Empty<int>();
        }
        if(onlineStateSync!=null)onlineStateSync.Broadcast(net,state);
        else net.SendToPlayers(index=>JsonUtility.ToJson(new Packet{type="state",player=index,hasPlayerIndex=true,state=state}));
    }
    void RemapNetworkPlayers(int[] newIndices){
        net.RemapPlayers(newIndices);
        net.SendToPlayers(index=>JsonUtility.ToJson(new Packet{type="welcome",player=index,protocolVersion=LanProtocolVersion}));
        onlineStateSync?.RequireSnapshot();
        BroadcastNetworkState();
    }
    void RetryCurrentMatch(){
        if(!game.CanRetryCurrentMatch)return;
        SaveCompletedRecord();
        if(network)BroadcastNetworkState();
        int next=0;
        int[] newIndices=game.s.players.Select(p=>p.connected?next++:-1).ToArray();
        if(!game.RetryMatch())return;
        ResetMatchViews();
        if(network)RemapNetworkPlayers(newIndices);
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
        if(p.type=="reserve-roll"){
            if(network&&(p.value==0||p.value==1))game.SetRollReservation(p.player,p.value==1);
            return;
        }
        if(p.type=="festival-intent"){game.ShareFestivalIntent(p.player,p.value);return;}
        if(p.type=="retry"){if(!network||p.player==0)RetryCurrentMatch();return;}
        if(p.type=="jump-stage"){if(!network&&!DiceVisible&&!BoardMoving&&!CharacterGrowthVisible&&game.JumpToStage(p.value)){saved=false;ResetPhysicalDice();boardOnly=false;inventoryOpen=false;inspectedPlayer=-1;notice=(p.value+1)+"단계로 이동했습니다. 능력치·기록 유지 / 자유 진행으로 전환됩니다.";}return;}
        if(p.type=="vote"){game.Vote(p.player,p.value);return;}
        if(p.type=="retire"){game.SubmitRetirement(p.player,p.value);return;}
        if(p.type=="epilogue-open"){game.BeginEpilogue(p.player);return;}
        if(p.type=="epilogue"){game.SubmitEpilogue(p.player,p.value);return;}
        if(p.player!=s.turn)return;
        if(p.type=="dismiss-item"){game.DismissItemCard();return;}
        if(s.itemPopupRemaining>0||BoardMoving||CharacterGrowthVisible)return;
        if(p.type=="item-exchange"){game.ReceiveItemExchange(p.value,p.text);return;}
        if(p.type=="confirm-choice")game.ConfirmChoiceResult();
        if(p.type=="navigation-route")game.SelectNavigationRoute(p.value);
        if(p.type=="career")game.SelectCareer(p.value);if(p.type=="grow")game.Grow(p.value);if(p.type=="review")game.CompleteReview();if(p.type=="roulette")game.SpinTurning();if(p.type=="turning-next")game.NextTurning();
        if(p.type=="roll")BeginPhysicalRoll();if(p.type=="choose")game.Choose(p.value);if(p.type=="next")game.Next();if(p.type=="item")game.UseItem(p.value);if(p.type=="reward")game.ResolveReward(p.value);
    }
    bool JoiningLanRoom=>client&&!started&&net!=null;

    void Host(){
        ReturnHome();
        try{
            net=new NetworkSessionManager();
            net.Host();
            RefreshLanAddresses();
            game.Add(string.IsNullOrWhiteSpace(playerName)?"방장":playerName.Trim(),previewAvatar,previewGoal);
            network=true;
            me=0;
            started=true;
            saved=false;
        }catch(System.Net.Sockets.SocketException){
            ReturnHome();
            notice="방을 열지 못했습니다. 다른 IF LIFE 창에 열린 방이 있는지 확인해주세요.";
        }
    }

    void Join(){BeginLanJoin(address,24740);}

    void BeginLanJoin(string target,int port){
        ReturnHome();
        net=new NetworkSessionManager();
        network=true;
        client=true;
        me=0;
        saved=false;
        address=target.Trim();
        lanWelcomeReceived=false;
        lanJoinDeadline=Time.realtimeSinceStartup+4f;
        notice="방에 연결하는 중입니다.";
        net.BeginConnect(address,port);
    }

    void LeavePendingLanRoom(string message){
        ReturnHome();
        notice=message;
    }

    void RefreshLanAddresses(){
        hostLanAddresses=NetworkSessionManager.GetLanAddresses();
        hostLanAddressIndex=0;
    }

    string LocalIP(){return hostLanAddresses.Length>0?hostLanAddresses[hostLanAddressIndex]:"";}

}
}

