using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    const float OnlineConnectSeconds=25f;
    static Task relayAuthentication;
    OnlineStateSync onlineStateSync;
    string onlineRoomCode="";
    bool OnlineRoom=>net is RelayGameTransport;
    bool ConnectingRoom=>net!=null&&network&&!started;

    public static bool TryOnlineRoomCode(string input,out string code){
        code=(input??"").Trim().ToUpperInvariant();
        if(code.Length>=4&&code.Length<=12&&code.All(c=>
            c>='A'&&c<='Z'||c>='0'&&c<='9'))return true;
        code="";
        return false;
    }

    static Task EnsureRelayAuthentication(){
        if(relayAuthentication==null||relayAuthentication.IsCompleted)
            relayAuthentication=InitializeRelayAuthentication();
        return relayAuthentication;
    }

    static async Task InitializeRelayAuthentication(){
        if(UnityServices.State!=ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if(!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    async void BeginOnlineRoom(bool hosting,string code=""){
        if(ConnectingRoom)return;
        if(!Guid.TryParse(Application.cloudProjectId,out var projectId)||projectId==Guid.Empty){
            notice="이 빌드에서는 온라인 방을 열 수 없습니다. Unity Cloud 프로젝트 연결을 확인해주세요.";
            return;
        }
        ReturnHome();
        var transport=new RelayGameTransport();
        net=transport;
        onlineStateSync=new OnlineStateSync();
        onlineRoomCode=code;
        network=true;
        client=!hosting;
        me=0;
        saved=false;
        sync=0;
        lanJoinDeadline=Time.realtimeSinceStartup+OnlineConnectSeconds;
        notice=hosting?"온라인 방을 여는 중입니다.":"온라인 방에 연결하는 중입니다.";

        try{
            await EnsureRelayAuthentication();
            if(net!=transport)return;
            if(!hosting){
                var joined=await RelayService.Instance.JoinAllocationAsync(code);
                if(net==transport)transport.ConnectRelay(joined.ToRelayServerData("dtls"));
                return;
            }

            var allocation=await RelayService.Instance.CreateAllocationAsync(3);
            if(net!=transport)return;
            transport.OpenRelayHost(allocation.ToRelayServerData("dtls"));
            while(net==transport&&!transport.HostOpen)await Task.Delay(25);
            if(net!=transport)return;
            string assignedCode=await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if(net!=transport)return;
            if(!TryOnlineRoomCode(assignedCode,out onlineRoomCode))
                throw new InvalidOperationException("Relay returned an invalid room code.");
            game.Add(string.IsNullOrWhiteSpace(playerName)?"방장":playerName.Trim(),previewAvatar,previewGoal);
            started=true;
            notice="";
        }catch(RelayServiceException error){
            if(net==transport)LeavePendingLanRoom(DescribeRelayError(error.Reason));
        }catch(Exception error){
            if(net!=transport)return;
            Debug.LogWarning("Online room setup failed ("+error.GetType().Name+").");
            LeavePendingLanRoom("온라인 방을 연결하지 못했습니다. 인터넷 연결을 확인하고 다시 시도해주세요.");
        }
    }

    static string DescribeRelayError(RelayExceptionReason reason){
        switch(reason){
            case RelayExceptionReason.JoinCodeNotFound:
            case RelayExceptionReason.AllocationNotFound:
                return "온라인 방 코드를 찾을 수 없습니다. 방장에게 새 코드를 받아주세요.";
            case RelayExceptionReason.InactiveProject:
            case RelayExceptionReason.PaymentRequired:
            case RelayExceptionReason.Forbidden:
                return "온라인 방을 사용할 수 없습니다. Unity Relay 프로젝트 설정을 확인해주세요.";
            default:
                return "온라인 방 연결에 실패했습니다. 방 코드나 인터넷 연결을 확인해주세요.";
        }
    }

    string RoomConnectionTimeout()=>OnlineRoom?"온라인 방 연결 시간이 초과됐습니다. 방 코드와 인터넷 연결을 확인해주세요.":
        "연결 시간이 초과됐습니다. 방 코드와 Wi-Fi/LAN 연결을 확인해주세요.";

    void ResetOnlineRoom(){
        onlineRoomCode="";
        onlineStateSync=null;
        lanWelcomeReceived=false;
    }
}
}
