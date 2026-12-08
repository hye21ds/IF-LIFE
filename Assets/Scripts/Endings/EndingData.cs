using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Ending { public string route,title,description,id,careerId,requiredTag; public bool a,requiresRecovery;public int variant,minTagCount,priority;public int[] minStats,maxStats,fixtureStats; }
}
