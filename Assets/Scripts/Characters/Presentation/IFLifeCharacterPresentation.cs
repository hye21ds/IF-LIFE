using System;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    public const float CharacterGrowthDuration=2.4f;
    int growthFromStage=-1,growthToStage=-1;
    public static bool IsCharacterStageAdvance(int previous,int current){return previous>=0&&previous<6&&current>previous&&current<6;}
    int[] observedPlayerStages={-1,-1,-1,-1};
    int observedCharacterStage=-1,communityStage,observedCommunitySerial=-1;
    float growthStarted=-100,communityUntil=-100;
    bool wasCommunity;
    int[] communityPlayers=new int[0];
    bool CharacterGrowthVisible {get{return started&&game.s.phase!="lobby"&&Time.unscaledTime-growthStarted<CharacterGrowthDuration;}}
    int CharacterStage {get{return started&&game.s.players.Count>0&&game.s.phase!="lobby"?CharacterStageFor(game.Current):0;}}
    int CharacterStageFor(Player p){
        if(!game.s.positionProgress)return Mathf.Clamp(game.s.stage,0,5);
        if(BoardMoving&&game.s.players[game.s.boardMovePlayer]==p){
            int steps=Mathf.FloorToInt(Mathf.Clamp((boardWalkStarted<0?0:Time.unscaledTime-boardWalkStarted)/BoardStepSeconds,0,game.s.boardMoveTo-game.s.boardMoveFrom));
            return BoardLayout.StageAt(Mathf.Min(VisibleMoveDestination,game.s.boardMoveFrom+steps));
        }
        return game.StageOf(p);
    }
    void ResetCharacterPresentation(){observedBoardMove=-1;boardWalkActive=false;boardWalkStarted=-1;observedCharacterStage=-1;for(int i=0;i<observedPlayerStages.Length;i++)observedPlayerStages[i]=-1;growthFromStage=growthToStage=-1;observedCommunitySerial=-1;growthStarted=communityUntil=-100;wasCommunity=false;communityPlayers=new int[0];inspectedBoardTile=-1;careerCatalogSerial=-1;}
    void UpdateCharacterPresentation(){
        if(game==null||!started||game.s.phase=="lobby"){ResetCharacterPresentation();return;}
        if(BoardMoving||DiceVisible)return;
        int stage=CharacterStage;
        int player=game.s.turn;
        int previous=game.s.positionProgress?observedPlayerStages[player]:observedCharacterStage;
        if(IsCharacterStageAdvance(previous,stage)){growthFromStage=previous;growthToStage=stage;growthStarted=Time.unscaledTime;}
        observedPlayerStages[player]=stage;observedCharacterStage=stage;
        bool social=game.s.phase=="social";
        if(social){communityStage=stage;communityPlayers=Enumerable.Range(0,game.s.players.Count).Where(i=>game.s.votes!=null&&i<game.s.votes.Length&&game.s.votes[i]==0).ToArray();}
        if(observedCommunitySerial>=0&&game.s.communitySerial!=observedCommunitySerial){communityPlayers=game.s.communityParticipants??new int[0];communityStage=game.s.communityStage;communityUntil=Time.unscaledTime+2.4f;}
        observedCommunitySerial=game.s.communitySerial;
        wasCommunity=social;
    }
    void CharacterImage(Rect r,Texture2D texture){if(texture!=null)GUI.DrawTexture(r,texture,ScaleMode.ScaleToFit,true);}
    void DrawCharacterPortrait(Rect r,int avatar,int stage){
        float radius=Math.Min(r.width,r.height)/2;Circle(r.center.x+1,r.center.y+2,radius,new Color(0,0,0,.3f));Circle(r.center.x,r.center.y,radius,gold);Circle(r.center.x,r.center.y,radius-2,navy);Circle(r.center.x,r.center.y,radius-5,itemTints[Mathf.Clamp(avatar,0,3)]);
        CharacterImage(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),CharacterArtwork.Portrait(avatar,stage));
    }
    void DrawBoardCharacter(Player p,int index,Vector2 foot,Rect area){
        bool active=game.s.turn==index&&game.s.phase!="social";
        float w=active?77:61;
        float h=Mathf.Min(w*1.5f,Mathf.Max(28,(foot.y-area.yMin-5)*384/352f));
        Rect body=new Rect(Mathf.Clamp(foot.x-w/2,area.xMin+3,area.xMax-w-3),foot.y-h*352/384f,w,h);
        bool identify=active||body.Contains(Event.current.mousePosition);
        CharacterImage(new Rect(foot.x-24,foot.y-5,48,22),CharacterArtwork.Load("Effects/character_shadow"));
        if(active)Circle(foot.x,foot.y,23+Mathf.Sin(Time.unscaledTime*3)*2,new Color(1,.78f,.30f,.34f));
        CharacterImage(body,CharacterArtwork.Body(p.avatar,CharacterStageFor(p)));
        Circle(foot.x,foot.y+5,11,gold);
        Circle(foot.x,foot.y+5,9,navy);
        OneLine(new Rect(foot.x-8,foot.y-4,16,18),(index+1).ToString(),14,cream,true,TextAnchor.MiddleCenter);
        if(identify){
            float x=Mathf.Clamp(foot.x-52,area.xMin+3,area.xMax-107);
            float y=body.y>area.yMin+32?body.y-27:Mathf.Min(foot.y+18,area.yMax-27);
            Frame(new Rect(x,y,104,25));
            OneLine(new Rect(x+4,y+2,96,21),p.name,17,cream,true,TextAnchor.MiddleCenter);
        }
        if(p.reactionUntil>0){
            float x=Mathf.Clamp(body.xMax-9,area.xMin+2,area.xMax-35);
            float y=Mathf.Max(area.yMin+3,body.y);
            Frame(new Rect(x,y,33,33),true);
            CharacterImage(new Rect(x+3,y+3,27,27),CharacterArtwork.Reaction(p.reaction));
        }
        if(GUI.Button(body,new GUIContent("",p.name+"의 인생 카드"),GUIStyle.none))inspectedPlayer=index;
    }
    void DrawGrowthEffect(Rect r){
        float elapsed=Time.unscaledTime-growthStarted;
        if(elapsed<0||elapsed>=1)return;
        var texture=CharacterArtwork.Load("Effects/stage_up_8frames");
        if(texture==null)return;
        int frame=Mathf.Min(7,Mathf.FloorToInt(elapsed*8));
        GUI.DrawTextureWithTexCoords(r,texture,new Rect(frame/8f,0,1f/8,1));
    }
    void CharacterSceneOverlay(){
        if(BoardMoving||NegativeEventVisible||chatOpen||settings||showRecords||showAchievements||boardOnly||inventoryOpen||helpOpen||inspectedPlayer>=0)return;
        bool social=game.s.phase=="social";
        if((social||Time.unscaledTime<communityUntil)&&!inventoryOpen&&!helpOpen&&inspectedPlayer<0&&communityPlayers.Length>0){
            Frame(new Rect(350,422,620,224));OneLine(new Rect(370,434,580,30),social?"광장에 함께 모이는 중":"함께한 모임의 기억",21,gold,true,TextAnchor.MiddleCenter);
            float step=135,total=communityPlayers.Length*step;
            for(int j=0;j<communityPlayers.Length;j++){int i=communityPlayers[j];if(i>=game.s.players.Count)continue;var p=game.s.players[i];float x=660-total/2+j*step;CharacterImage(new Rect(x+20,468,64,96),CharacterArtwork.Body(p.avatar,game.s.positionProgress?CharacterStageFor(p):communityStage));OneLine(new Rect(x-5,570,130,27),p.name,16,cream,true,TextAnchor.MiddleCenter);}
            OneLine(new Rect(375,611,570,23),"참여를 선택한 플레이어만 표시합니다",13,faint,false,TextAnchor.MiddleCenter);
        }
    }
}
}

