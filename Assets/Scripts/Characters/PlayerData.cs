using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Player {
    public string name, vacation="",route="",reaction="",recent="",review="";
    public int avatar,goal,position,a,b; public int[] stats={50,50,50,50,50};
    public bool ready,connected=true; public float reactionUntil;
    public List<int> items=new List<int>(); public List<History> history=new List<History>(); public List<string> activities=new List<string>();
}
}
