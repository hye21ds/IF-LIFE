using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Ending { public string route,title,description,id,careerId,requiredTag; public bool a,requiresRecovery;public int variant,minTagCount,priority;public int[] minStats,maxStats,fixtureStats; }

[Serializable] public class GeneralCareerEpilogue {
    public string card;
    public CareerEpilogueLine[] choices;
}

[Serializable] public class CareerEpilogueLine {
    public string title,line;
}

public readonly struct EndingStory {
    public readonly string Title,Line,Theme;
    public readonly History Evidence;

    public EndingStory(string title,string line,string theme,History evidence) {
        Title=title;
        Line=line;
        Theme=theme;
        Evidence=evidence;
    }
}
}
