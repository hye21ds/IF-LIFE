using System;
using UnityEngine;
using IFLife;
public static class MainMenuPresentationSetup {
    public static void Tests(){
        var art=Resources.Load<Texture2D>("MainMenu/campus-at-blue-hour");
        if(art==null||Mathf.Abs((float)art.width/art.height-16f/9)>0.02f)
            throw new Exception("Missing 16:9 campus title artwork");
        for(int i=0;i<4;i++){
            var target=IFLifeApp.MainMenuAvatarBounds(i);
            if(target.xMin<1020||target.yMin<58||target.xMax>1540||target.yMax>821)
                throw new Exception("Menu avatar out of bounds");
            if(i>0&&target.Overlaps(IFLifeApp.MainMenuAvatarBounds(i-1)))
                throw new Exception("Avatar hit regions overlap");
        }
        Debug.Log("IF LIFE MAIN MENU PRESENTATION CHECKS PASSED: landscape artwork, four separate avatar targets");
    }
    public static void Build(){Tests();TextLayoutSetup.Build();}
}
