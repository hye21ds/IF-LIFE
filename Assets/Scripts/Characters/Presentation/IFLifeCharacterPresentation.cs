using System;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    public const float CharacterGrowthDuration=2.4f;
    int growthFromStage=-1,growthToStage=-1;
    public static bool IsCharacterStageAdvance(int previous,int current){return previous>=0&&previous<6&&current>previous&&current<6;}
    int[] observedPlayerStages={-1,-1,-1,-1};
    int observedCharacterStage=-1;
    float growthStarted=-100;
    int communityRevealSerial=-1;
    float communityRevealStarted;
    Texture2D clubGatheringPlaza;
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
    void ResetCharacterPresentation(){observedBoardMove=-1;boardWalkActive=false;boardWalkStarted=-1;observedCharacterStage=-1;for(int i=0;i<observedPlayerStages.Length;i++)observedPlayerStages[i]=-1;growthFromStage=growthToStage=-1;growthStarted=-100;inspectedBoardTile=-1;careerCatalogSerial=-1;communityRevealSerial=choiceRevealSerial=-1;}
    void UpdateCharacterPresentation(){
        if(game==null||!started||game.s.phase=="lobby"){ResetCharacterPresentation();return;}
        if(BoardMoving||DiceVisible)return;
        int stage=CharacterStage;
        int player=game.s.turn;
        int previous=game.s.positionProgress?observedPlayerStages[player]:observedCharacterStage;
        if(IsCharacterStageAdvance(previous,stage)){growthFromStage=previous;growthToStage=stage;growthStarted=Time.unscaledTime;}
        observedPlayerStages[player]=stage;observedCharacterStage=stage;
    }
    void CharacterImage(Rect r,Texture2D texture){if(texture!=null)GUI.DrawTexture(r,texture,ScaleMode.ScaleToFit,true);}
    void DrawCharacterPortrait(Rect r,int avatar,int stage){
        float radius=Math.Min(r.width,r.height)/2;Circle(r.center.x+1,r.center.y+2,radius,new Color(0,0,0,.3f));Circle(r.center.x,r.center.y,radius,gold);Circle(r.center.x,r.center.y,radius-2,navy);Circle(r.center.x,r.center.y,radius-5,itemTints[Mathf.Clamp(avatar,0,3)]);
        CharacterImage(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),CharacterArtwork.Portrait(avatar,stage));
    }
    void DrawBoardCharacter(Player p,int index,Vector2 foot,Rect area){
        bool active=game.s.turn==index&&game.s.phase!="social"&&game.s.phase!="social-result"&&game.s.phase!="retirement";
        float w=active?77:61;
        float h=Mathf.Min(w*1.5f,Mathf.Max(28,(foot.y-area.yMin-5)*384/352f));
        Rect body=new Rect(Mathf.Clamp(foot.x-w/2,area.xMin+3,area.xMax-w-3),foot.y-h*352/384f,w,h);
        bool identify=active||body.Contains(Event.current.mousePosition);
        CharacterImage(new Rect(foot.x-24,foot.y-5,48,22),CharacterArtwork.Load("Effects/character_shadow"));
        if(active){
            float pulse=reduceMotion?0:Mathf.Sin(Time.unscaledTime*3)*2;
            Circle(foot.x,foot.y,23+pulse,new Color(1,.78f,.30f,.34f));
        }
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
        var s=game.s;
        if(s.phase!="social-result"||BoardMoving||boardOnly||s.communityParticipants.Length==0)return;
        if(Event.current.type==EventType.Repaint&&communityRevealSerial!=s.communitySerial){
            communityRevealSerial=s.communitySerial;
            communityRevealStarted=Time.unscaledTime;
        }
        float reveal=reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-communityRevealStarted)/.88f);
        float ease=Mathf.SmoothStep(0,1,reveal);
        var scene=new Rect(271,375,600,232);
        Frame(scene);
        var artwork=new Rect(scene.x+6,scene.y+6,scene.width-12,scene.height-12);
        var sceneTexture=SharedSceneTexture(s.card);
        if(sceneTexture!=null)GUI.DrawTexture(artwork,sceneTexture,ScaleMode.ScaleAndCrop);
        Fill(artwork,new Color(.015f,.027f,.05f,Mathf.Lerp(.53f,.29f,ease)));
        DrawCommunityPhotoCorners(artwork,ease);
        if(s.communityParticipants.Length>1&&reveal<1)DrawCommunityGlints(artwork,reveal);
        Fill(new Rect(artwork.x,artwork.y,artwork.width,43),new Color(.015f,.027f,.05f,.77f));
        var card=game.content.Get(s.card);
        OneLine(new Rect(artwork.x+10,artwork.y+3,artwork.width-20,38),card.title+" · 모임의 기억",24,gold,true,TextAnchor.MiddleCenter);
        const float step=135;
        for(int j=0;j<s.communityParticipants.Length;j++){
            var p=s.players[s.communityParticipants[j]];
            float center=scene.center.x+(j-(s.communityParticipants.Length-1)/2f)*step;
            CharacterImage(new Rect(center-31,scene.y+150,62,24),CharacterArtwork.Load("Effects/character_shadow"));
            var previousColor=GUI.color;
            var actorColor=previousColor;
            actorColor.a*=Mathf.Lerp(.62f,1,ease);
            GUI.color=actorColor;
            CharacterImage(new Rect(center-41,scene.y+52+7*(1-ease),82,123),CharacterArtwork.Body(p.avatar,s.positionProgress?CharacterStageFor(p):s.communityStage));
            GUI.color=previousColor;
            Frame(new Rect(center-62,scene.y+175,124,37));
            OneLine(new Rect(center-56,scene.y+179,112,28),p.name,19,cream,true,TextAnchor.MiddleCenter);
        }
    }
    void DrawCommunityPhotoCorners(Rect scene,float reveal){
        const float inset=8,topOffset=51,line=2;
        float length=Mathf.Lerp(8,21,reveal);
        var tint=new Color(gold.r,gold.g,gold.b,.66f);
        float left=scene.x+inset,right=scene.xMax-inset;
        float top=scene.y+topOffset,bottom=scene.yMax-inset;
        Fill(new Rect(left,top,length,line),tint);
        Fill(new Rect(left,top,line,length),tint);
        Fill(new Rect(right-length,top,length,line),tint);
        Fill(new Rect(right-line,top,line,length),tint);
        Fill(new Rect(left,bottom-line,length,line),tint);
        Fill(new Rect(left,bottom-length,line,length),tint);
        Fill(new Rect(right-length,bottom-line,length,line),tint);
        Fill(new Rect(right-line,bottom-length,line,length),tint);
    }
    void DrawCommunityGlints(Rect scene,float reveal){
        for(int i=0;i<8;i++){
            float progress=Mathf.Clamp01((reveal-(i%4)*.09f)*1.35f);
            float opacity=.42f*Mathf.Sin(progress*Mathf.PI);
            if(opacity<=.015f)continue;
            float inward=20+(i%4)*19+progress*12;
            float x=i<4?scene.x+inward:scene.xMax-inward;
            float y=scene.y+83+(i*43%73)-progress*18;
            Circle(x,y,i%3==0?2.4f:1.6f,new Color(1f,.83f,.55f,opacity));
        }
    }
}
}

