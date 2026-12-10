using System;
using UnityEngine;
using IFLife;
public static class MainMenuPresentationSetup {
    public static void Tests(){
        if(Resources.Load<Texture2D>("MainMenu/lobby-daylight-reference")==null)throw new Exception("Missing main menu artwork");
        Rect viewport=IFLifeApp.MainMenuRect(IFLifeApp.MainMenuViewport);
        if(viewport!=new Rect(0,0,1600,900))throw new Exception("Screenshot chrome not cropped correctly");
        foreach(var source in new[]{new Rect(977,250,452,36),new Rect(976,602,461,44),new Rect(976,657,461,44),new Rect(1321,760,120,39),new Rect(1286,886,188,37)}){
            var target=IFLifeApp.MainMenuRect(source);
            if(target.xMin<0||target.yMin<0||target.xMax>1600||target.yMax>900)throw new Exception("Menu control out of bounds");
        }
        for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)if(IFLifeApp.MainMenuRect(new Rect(987+i*115,343,101,98)).Overlaps(IFLifeApp.MainMenuRect(new Rect(987+j*115,343,101,98))))throw new Exception("Avatar hit regions overlap");
        Debug.Log("IF LIFE MAIN MENU PRESENTATION CHECKS PASSED: cropped canvas, live controls, four distinct avatar targets");
    }
    public static void Build(){Tests();TextLayoutSetup.Build();}
}
