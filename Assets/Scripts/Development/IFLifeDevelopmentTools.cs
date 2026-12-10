using System;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    bool developmentToolsRequested,developmentMenuOpen,developmentPreview;
    LifeGame developmentOriginal;
    string developmentMessage="";

    bool CanUseDevelopmentTools=>(Application.isEditor||developmentToolsRequested)&&!qaMode&&!network&&!client&&net==null;
    bool DevelopmentMenuVisible=>developmentMenuOpen&&CanUseDevelopmentTools;

    void ResetDevelopmentPreview(){
        developmentMenuOpen=developmentPreview=false;
        developmentOriginal=null;
        developmentMessage="";
    }

    bool HandleDevelopmentShortcuts(){
        if(!CanUseDevelopmentTools||!Application.isFocused||!string.IsNullOrEmpty(Input.compositionString))return false;
        if(Input.GetKeyDown(KeyCode.F7)){
            ToggleDevelopmentMenu();
            return true;
        }
        if(Input.GetKeyDown(KeyCode.F8)){
            OpenDevelopmentEnding(sample:!MatchInProgress);
            return true;
        }
        if(Input.GetKeyDown(KeyCode.F9)&&MatchInProgress){
            AdvanceDevelopmentScene();
            return true;
        }
        if(DevelopmentMenuVisible&&Input.GetKeyDown(KeyCode.Escape)){
            developmentMenuOpen=false;
            return true;
        }
        return false;
    }

    void ToggleDevelopmentMenu(){
        if(!CanUseDevelopmentTools)return;
        bool open=!developmentMenuOpen;
        CloseMatchOverlay();
        developmentMenuOpen=open;
        developmentMessage="";
    }

    LifeGame CreateDevelopmentMatch(){
        var sample=new LifeGame(game.content){rng=new System.Random(132)};
        sample.Add("혜나",0,0);
        sample.Add("종서",1,1);
        foreach(var player in sample.s.players)player.ready=true;
        if(!sample.StartPositionGame())throw new InvalidOperationException("Could not start the developer match.");
        sample.s.sequentialFinale=true;
        return sample;
    }

    LifeGame CopyDevelopmentMatch(){
        return new LifeGame(game.content){
            s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s)),
            rng=new System.Random(game.s.serial)
        };
    }

    bool OpenDevelopmentEnding(bool sample){
        if(!CanUseDevelopmentTools||!sample&&!MatchInProgress)return false;
        LifeGame preview;
        try{
            preview=sample?CreateDevelopmentMatch():CopyDevelopmentMatch();
            AdvancePreviewTo(preview,"ending",shareWalk:sample,diverseCareers:sample);
        }catch(InvalidOperationException error){
            return ReportDevelopmentError(error.Message);
        }
        ActivateDevelopmentMatch(preview);
        Debug.Log("IF LIFE DEV ENDING: "+game.s.players.Count+" players, "+
            string.Join(", ",game.s.players.ConvertAll(p=>p.finalEndingId))+"; record saving disabled.");
        return true;
    }

    bool AdvanceDevelopmentScene(){
        if(!CanUseDevelopmentTools||!MatchInProgress)return false;
        var preview=CopyDevelopmentMatch();
        bool transitionVisible=BoardMoving||CharacterGrowthVisible||DiceVisible&&game.s.phase!="rolling";
        if(!transitionVisible&&!AdvancePreviewStep(preview))
            return ReportDevelopmentError("Could not advance "+preview.s.phase);
        ActivateDevelopmentMatch(preview);
        return true;
    }

    bool ReportDevelopmentError(string context){
        Debug.LogWarning("IF LIFE developer preview: "+context);
        developmentMessage="이 장면을 진행하지 못했습니다. 현재 판은 그대로 열려 있습니다.";
        developmentMenuOpen=true;
        return false;
    }

    void ActivateDevelopmentMatch(LifeGame preview){
        if(!developmentPreview&&started&&game.s.phase!="ending")developmentOriginal=game;
        if(LoginRequired)isGuest=true;
        game=preview;
        game.s.boardMoveSerial=0;
        developmentPreview=true;
        started=true;
        endingSelectionInitialized=false;
        ResetMatchViews();
        notice="";
    }

    void RestoreDevelopmentMatch(){
        if(!CanUseDevelopmentTools||developmentOriginal==null)return;
        game=developmentOriginal;
        ResetDevelopmentPreview();
        if(game.s.phase=="rolling"){
            game.s.phase="roll";
            game.s.remaining=Mathf.Max(1,game.s.remaining);
        }
        game.s.boardMoveSerial=0;
        ResetMatchViews();
        notice="";
    }

    void DrawDevelopmentShortcut(Rect rect){
        if(CanUseDevelopmentTools&&Button(rect,developmentPreview?"검수 중 · F7":"개발 검수 · F7",developmentPreview))
            ToggleDevelopmentMenu();
    }

    void DrawDevelopmentMenu(){
        bool canAdvance=MatchInProgress;
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.74f));
        Frame(new Rect(416,175,768,552),true);
        OneLine(new Rect(459,209,680,57),"개발 검수",37,ink,true);
        Rule(459,281,681);
        OneLine(new Rect(459,299,681,38),"현재 장면 · "+(canAdvance?TurnActionLabel():game.s.phase=="ending"?"엔딩":"시작 화면"),22,ink,true);
        Txt(new Rect(459,346,681,62),"샘플 엔딩은 2인 판을 즉시 재현합니다. 검수로 진행한 판은 인생 기록에 저장되지 않습니다.",21,ink);
        if(Button(new Rect(459,418,330,64),"2인 샘플 엔딩",true))OpenDevelopmentEnding(sample:true);
        if(Button(new Rect(808,418,332,64),"현재 판 엔딩까지 · F8",false,canAdvance))OpenDevelopmentEnding(sample:false);
        if(Button(new Rect(459,497,330,64),"다음 장면 · F9",false,canAdvance))AdvanceDevelopmentScene();
        if(Button(new Rect(808,497,332,64),"새 2인 테스트 판"))ActivateDevelopmentMatch(CreateDevelopmentMatch());
        if(Button(new Rect(459,576,330,58),"원래 판으로",false,developmentOriginal!=null))RestoreDevelopmentMatch();
        if(Button(new Rect(808,576,332,58),"닫기 · F7"))developmentMenuOpen=false;
        OneLine(new Rect(459,655,681,30),developmentMessage,18,ink,true);
    }
}
}
