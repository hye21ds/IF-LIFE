using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Player {
    public string name, vacation="",route="",reaction="",recent="",review="";
    public bool boardComplete,personalTurningDone;public int furthestBoardStage;
    public int positionRolls;
    public List<string> pendingPositionStories=new List<string>();
    public int reflectionCount,growthFinishRound;
    public int growthFinishStep,growthFinishStage,growthFinishTurn;public string growthFinishReason="";
    public int[] goalFinishStats;
    public int systemVersion;public string careerId="",finalEndingId="";public bool finalReview;
    public int avatar,goal,position,a,b; public int[] stats={10,10,10,10,10};
    public bool ready,connected=true; public float reactionUntil;
    public bool itemExchangeUsed;
    public List<string> negativeCards=new List<string>();
    public List<int> items=new List<int>(); public List<History> history=new List<History>(); public List<string> activities=new List<string>();
}
}
