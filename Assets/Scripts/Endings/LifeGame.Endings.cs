using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// Endings 기능의 게임 규칙
public partial class LifeGame {
    public Ending GetEnding(Player p){if(p.a+p.b!=3)throw new InvalidOperationException("진로 선택 기록은 3개여야 합니다.");return content.endings.First(e=>e.route==p.route&&e.a==(p.a>=2));}

    public static bool GoalMet(Player p){var v=p.stats;return p.goal==0?v[0]>=90:p.goal==1?v[3]>=70&&v[4]>=60:v[2]>=60&&v[1]>=50&&v[3]>=50&&v[4]>=50&&v[0]>=40;}
}
}
