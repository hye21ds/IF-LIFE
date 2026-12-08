using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    public Career CareerOf(Player p){return careers.careers.FirstOrDefault(c=>c.id==p.careerId);}
    public static int TagCount(Player p,string tag){return p.history.Count(h=>h.tags!=null&&h.tags.Contains(tag));}
    public static bool Recovered(Player p){bool crisis=false;foreach(var h in p.history){if(h.tags==null)continue;if(h.tags.Contains("crisis"))crisis=true;if(crisis&&h.tags.Contains("retry"))return true;}return false;}
    public bool EndingMatches(Player p,Ending e){return Enumerable.Range(0,5).All(i=>p.stats[i]>=e.minStats[i]&&p.stats[i]<=e.maxStats[i])&&TagCount(p,e.requiredTag)>=e.minTagCount&&(!e.requiresRecovery||Recovered(p));}
    public Ending ResolveCareerEnding(Player p){
        var choices=AllEndings.Where(e=>e.careerId==p.careerId).ToArray();if(choices.Length!=3)throw new InvalidOperationException("직업 선택 정보가 없습니다.");
        var eligible=choices.Where(e=>EndingMatches(p,e)).OrderByDescending(e=>e.requiresRecovery?100+TagCount(p,"retry"):TagCount(p,e.requiredTag)).ThenByDescending(e=>e.priority).ThenBy(e=>e.id).FirstOrDefault();
        if(eligible!=null)return eligible;
        // Every career always has an ending: compare recorded decisions first, then distance
        // to the stat conditions. No random or name-based tie breaking.
        return choices.OrderByDescending(e=>TagCount(p,e.requiredTag)+(e.requiresRecovery&&Recovered(p)?100:0)).ThenBy(e=>Enumerable.Range(0,5).Sum(i=>Math.Max(0,e.minStats[i]-p.stats[i])+Math.Max(0,p.stats[i]-e.maxStats[i]))).ThenByDescending(e=>e.priority).ThenBy(e=>e.id).First();
    }
    public static bool EndingUnlocked(Player p){return p.systemVersion<2||(p.finalReview&&Growth(p)==100);}
    public Ending GetEnding(Player p){
        if(p.systemVersion<2)return content.endings.FirstOrDefault(e=>e.route==p.route&&e.a==(p.a>=2))??new Ending{title="이전 인생 기록",description="이전 버전의 기록입니다."};
        if(!EndingUnlocked(p))return new Ending{title="마지막 성장·회고 후 공개",description="6단계와 마지막 회고를 완료하면 엔딩이 열립니다."};
        return AllEndings.FirstOrDefault(e=>e.id==p.finalEndingId&&e.careerId==p.careerId)??ResolveCareerEnding(p);
    }
    public static bool GoalMet(Player p){var v=p.stats;if(p.systemVersion<2)return p.goal==0?v[0]>=90:p.goal==1?v[3]>=70&&v[4]>=60:v[2]>=60&&v[1]>=50&&v[3]>=50&&v[4]>=50&&v[0]>=40;return p.goal==0?v[0]>=35:p.goal==1?v[3]>=25&&v[4]>=25:v.All(x=>x>=15);}
}
}
