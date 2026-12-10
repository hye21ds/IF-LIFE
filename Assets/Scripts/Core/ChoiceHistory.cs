using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class History {
    public string card,title,choice,effect,cause="";
    public int index,communityOccurrence,communityAvatarStage;
    public bool festivalEvent,festivalSucceeded;
    public int festivalRole=-1;
    public string[] tags=new string[0];
    public string endingTheme,endingEvidenceCard,endingEvidenceChoice;
    public int endingEvidenceOccurrence;
}
}
