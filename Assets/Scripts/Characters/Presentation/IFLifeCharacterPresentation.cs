using System;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    public const float CharacterGrowthDuration=5.5f;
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
            return BoardLayout.StageAt(Mathf.Min(31,game.s.boardMoveFrom+steps));
        }
        return game.StageOf(p);
    }
    void ResetCharacterPresentation(){observedBoardMove=-1;boardWalkActive=false;boardWalkStarted=-1;observedCharacterStage=-1;for(int i=0;i<observedPlayerStages.Length;i++)observedPlayerStages[i]=-1;growthFromStage=growthToStage=-1;observedCommunitySerial=-1;growthStarted=communityUntil=-100;wasCommunity=false;communityPlayers=new int[0];for(int i=0;i<displayedPositions.Length;i++)displayedPositions[i]=Vector2.zero;}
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
    void DrawBoardCharacter(Player p,int index,Vector2 foot,bool crowded){
        float w=crowded?78:96,h=w*1.5f;
        CharacterImage(new Rect(foot.x-w*.48f,foot.y-5,w*.96f,w*.48f),CharacterArtwork.Load("Effects/character_shadow"));
        bool active=game.s.turn==index&&game.s.phase!="social";
        if(active)Circle(foot.x,foot.y,32+Mathf.Sin(Time.unscaledTime*3)*2,new Color(1,.78f,.30f,.25f));
        Rect body=new Rect(foot.x-w/2,foot.y-h*352/384f,w,h);CharacterImage(body,CharacterArtwork.Body(p.avatar,CharacterStageFor(p)));
        Circle(foot.x+w*.39f,foot.y-8,10,gold);Circle(foot.x+w*.39f,foot.y-8,8,navy);Txt(new Rect(foot.x+w*.39f-9,foot.y-18,18,20),(index+1).ToString(),12,cream,true,TextAnchor.MiddleCenter);
        if(CharacterStageFor(p)>=2)CharacterImage(new Rect(body.xMax-6,body.y+30,26,26),CharacterArtwork.Career(p.route));
        if(CharacterGrowthVisible)DrawGrowthEffect(new Rect(foot.x-57,foot.y-100,114,114));
        if(p.reactionUntil>0){float bubbleY=Mathf.Max(195,body.y-43);Frame(new Rect(foot.x-22,bubbleY,44,40),true);CharacterImage(new Rect(foot.x-18,bubbleY+3,36,34),CharacterArtwork.Reaction(p.reaction));}
        float nameY=body.y<180?foot.y+13:body.y-24,nameWidth=crowded?94:122;Frame(new Rect(foot.x-nameWidth/2,nameY,nameWidth,25));OneLine(new Rect(foot.x-nameWidth/2+3,nameY+3,nameWidth-6,19),p.name,16,cream,true,TextAnchor.MiddleCenter);
        // 같은 칸에서는 몸 그림보다 발 근처를 눌러 각각 구분할 수 있게 합니다.
        Rect hit=crowded?new Rect(foot.x-18,foot.y-16,36,32):new Rect(body.x-3,body.y,w+6,h+10);
        if(GUI.Button(hit,new GUIContent("",p.name+"의 인생 카드"),GUIStyle.none))inspectedPlayer=index;
    }
    void DrawGrowthEffect(Rect r){var texture=CharacterArtwork.Load("Effects/stage_up_8frames");if(texture==null)return;int frame=Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-growthStarted)*8),0,7);GUI.DrawTextureWithTexCoords(r,texture,new Rect(frame/8f,0,1f/8,1));}
    void CharacterSceneOverlay(){
        if(BoardMoving||NegativeEventVisible||chatOpen||settings||showRecords||showAchievements||boardOnly||inventoryOpen||helpOpen||inspectedPlayer>=0)return;
        bool social=game.s.phase=="social";
        if((social||Time.unscaledTime<communityUntil)&&!inventoryOpen&&!helpOpen&&inspectedPlayer<0&&communityPlayers.Length>0){
            Frame(new Rect(350,422,620,224));OneLine(new Rect(370,434,580,30),social?"광장에 함께 모이는 중":"함께한 모임의 기억",21,gold,true,TextAnchor.MiddleCenter);
            float step=135,total=communityPlayers.Length*step;
            for(int j=0;j<communityPlayers.Length;j++){int i=communityPlayers[j];if(i>=game.s.players.Count)continue;var p=game.s.players[i];float x=660-total/2+j*step;CharacterImage(new Rect(x+20,468,64,96),CharacterArtwork.Body(p.avatar,game.s.positionProgress?CharacterStageFor(p):communityStage));OneLine(new Rect(x-5,570,130,27),p.name,16,cream,true,TextAnchor.MiddleCenter);}
            OneLine(new Rect(375,611,570,23),"참여를 선택한 플레이어만 표시합니다",13,faint,false,TextAnchor.MiddleCenter);
        }
        if(CharacterGrowthVisible){Frame(new Rect(490,152,620,75),false,true);OneLine(new Rect(510,164,580,48),(CharacterStage+1)+"단계 · "+LifeGame.Stages[CharacterStage]+"  새로운 모습으로!",25,cream,true,TextAnchor.MiddleCenter);}
    }
}
}

