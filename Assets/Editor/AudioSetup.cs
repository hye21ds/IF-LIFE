using System;
using UnityEngine;
using IFLife;
public static class AudioSetup {
    public static void Tests(){
        foreach(string key in new[]{"cozy-menu","cozy-board","dice-shake","dice-impact","dice-result","pawn-step","card-draw","card-use","ui-click","stage-up","ending","negative"}){
            var clip=Resources.Load<AudioClip>("Audio/"+key);if(clip==null||clip.samples<=0||clip.channels!=2)throw new Exception("Missing audio: "+key);
            var samples=new float[clip.samples*clip.channels];if(!clip.GetData(samples,0))throw new Exception("Unreadable audio: "+key);
            double energy=0;float peak=0;foreach(float value in samples){if(float.IsNaN(value)||float.IsInfinity(value))throw new Exception("Invalid samples");energy+=value*value;peak=Mathf.Max(peak,Mathf.Abs(value));}
            if(energy<.001||peak>=.999f)throw new Exception("Silent or clipped audio: "+key);
            if(key.StartsWith("cozy-")&&(clip.length<30||clip.length>60))throw new Exception("Music loop length");
        }
        using(var table=new PhysicalDiceTable(false)){table.Impact=speed=>{};table.Throw(42);for(int i=0;i<900&&!table.Settled;i++)table.Advance(1/60f);if(!table.Settled)throw new Exception("Dice sound hook disrupted settling");}
        Debug.Log("IF LIFE AUDIO CHECKS PASSED: 2 original music loops, 10 stereo effects, non-silent unclipped samples, physical dice contact hook");
    }
    public static void Build(){Tests();MainMenuPresentationSetup.Build();}
}
