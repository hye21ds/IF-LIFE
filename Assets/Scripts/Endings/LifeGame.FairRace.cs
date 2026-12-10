using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    // All players share a rank bucket for one decision round; never use input order.
    public int CompetitiveRound(Player p){
        if(s.phase=="growth")return 25+Math.Max(1,p.reflectionCount);
        int slot=s.phase=="social"?2:s.phase=="roulette"||s.phase=="roulette-result"?3:s.round;
        return s.stage*4+slot+1;
    }
    public void RecordGrowthRace(string reason){
        s.growthRaceStep++;
        foreach(var p in s.players.Where(p=>p.systemVersion>=2&&p.growthFinishStep==0&&Growth(p)==100)){
            p.growthFinishStep=s.growthRaceStep;p.growthFinishRound=CompetitiveRound(p);p.growthFinishStage=s.stage;p.growthFinishTurn=s.serial;p.growthFinishReason=reason;
            Log(p.name+" · 성장도 100 도달 · 같은 라운드는 공동 순위 · "+reason);
        }
    }
    int RaceKey(Player p){return p.growthFinishRound>0?p.growthFinishRound:p.growthFinishStep;}
    public bool RaceWinner(Player p){int earliest=s.players.Where(q=>q.growthFinishStep>0).Select(RaceKey).DefaultIfEmpty(0).Min();return earliest>0&&p.growthFinishStep>0&&RaceKey(p)==earliest;}
    public int RaceRank(Player p){return p.growthFinishStep<=0?0:1+s.players.Count(q=>q.growthFinishStep>0&&RaceKey(q)<RaceKey(p));}
    public string RaceOutcome(Player p){if(p.growthFinishStep<=0)return "도달 순위 기록 없음";if(RaceWinner(p))return s.players.Count(RaceWinner)>1?"공동 승리 · 같은 라운드 100 달성":"승리 · 가장 이른 라운드 100 달성";return RaceRank(p)+"위 · 다음 인생에 다시 도전!";}
    // Client packets and UI cannot skip or replay competitive rounds.
    public bool JumpToStage(int stage){return false;}
}
}
