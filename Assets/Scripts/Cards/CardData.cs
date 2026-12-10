using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Choice { public string text, record, route; public int[] delta;public string[] tags=new string[0]; public int item=-1; public int careerFollowStat=-1; }

[Serializable] public class Card { public string id,title,description,kind,cause; public int stage,defaultChoice; public Choice[] choices; public string[] careerLeadIns; }

[Serializable] public class Content { public Card[] cards; public Ending[] endings; public Card Get(string id) { return cards.First(c=>c.id==id); } }
}
