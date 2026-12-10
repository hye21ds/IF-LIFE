using System;
namespace IFLife {
[Serializable] public class Career {public string id,name,route,description;public int[] relatedStats;public int icon;}
[Serializable] public class TurningEvent {public string id,title,description;public int[] delta;public string[] tags;}
[Serializable] public class CareerCatalog {public Career[] careers;public TurningEvent[] turnings;}
[Serializable] public class EndingCatalog {public Ending[] endings;public GeneralCareerEpilogue[] generalEpilogues;}
}
