using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// Social 기능의 게임 규칙
public partial class LifeGame {
    public bool Vote(int player,int value){if(s.phase!="social"||player<0||player>=s.players.Count||value<0||value>1)return false;if(value==0&&!Affordable(s.players[player],content.Get(s.card).choices[0]))return false;s.votes[player]=value;return true;}

    public void ResolveSocial() {if(s.phase!="social")return;s.communityStage=s.stage;s.communityParticipants=Enumerable.Range(0,s.players.Count).Where(i=>s.votes[i]==0).ToArray();s.communitySerial++;var c=content.Get(s.card);int count=s.votes.Count(v=>v==0);var names=new List<string>();for(int i=0;i<s.players.Count;i++){bool join=s.votes[i]==0;Apply(s.players[i],c.choices[join?0:1].delta);if(join){names.Add(s.players[i].name);s.players[i].activities.Add(c.title);if(count>=2)Apply(s.players[i],CommunityRelationBonus);}}Log(c.title+" · "+(names.Count==0?"모두 쉬었습니다":string.Join(", ",names)));RecordGrowthRace(c.title);AdvanceStage();}
}
}
