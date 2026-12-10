using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Session {
    public string matchId="";
    public CompletedRecord completedRecord;
    public bool singleDie;public bool positionProgress,positionPrelude,positionLanding;public string positionLandingCard="";public int positionRound,positionSocialMask,positionChoices;
    public string pendingLandingFollowup="";public int pendingLandingFollowupPlayer=-1;
    public bool freeStageNavigation,goalRanking;public int sharedTurningIndex=-1;public int growthRaceStep;
    public bool coordinatedFinale,festivalSucceeded,sequentialFinale;
    public bool festivalRevising;
    public int[] festivalIntents=Array.Empty<int>();
    public int rollReservationMask;
    public int retirementReadyMask,epiloguePendingMask;
    public int[] retirementChoices=new int[0];
    public float[] epilogueTime=new float[0];
    public bool turningResultSpin;
    public bool choiceResultPending;public int[] choiceBefore=new int[0],choiceAfter=new int[0];
    public int systemVersion=2,turningIndex=-1;public bool turningDone;
    public string negativeCard="";public int[] negativeBefore=new int[0],negativeAfter=new int[0];
    public int itemPopupSerial,itemPopupCard=-1;public string itemPopupPlayer="",itemPopupMode="",itemPopupEffect="";public float itemPopupRemaining;
    public int conversationSerial;public List<ConversationEntry> conversation=new List<ConversationEntry>();
    public List<Player> players=new List<Player>(); public List<string> feed=new List<string>(),chat=new List<string>();
    public int communitySerial,communityStage;public int[] communityParticipants=new int[0];
    public CommunityOutcome[] communityOutcomes=new CommunityOutcome[0];
    public int boardMoveSerial,boardMovePlayer,boardMoveFrom,boardMoveTo;
    public int diceA,diceB,diceSeed; public Vector3 dicePositionA,dicePositionB; public Quaternion diceRotationA,diceRotationB;
    public int stage,round,turn,serial,dice; public string phase="lobby",card="",result="",pendingPlayer="";
    public bool itemUsed,discount; public float remaining=20; public int[] votes; public bool running; public int rewardItem=-1; public List<int> rewardPlayers=new List<int>();
}

[Serializable] public class CompletedRecord {
    public int version;
    public string savedAtUtc;
    public int pendingEpilogueMask;
    public CompletedPlayerRecord[] players;
}

[Serializable] public class CompletedPlayerRecord {
    public string careerEndingTitle,endingTitle,endingLine,endingTheme;
    public bool personalEnding;
    public int rank;
    public bool tied;
    public string goalPercent,stretchGoalPercent;
}
}
