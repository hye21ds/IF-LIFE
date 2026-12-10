using System;
using UnityEngine;
using UnityEditor;
using IFLife;

public static class TextLayoutSetup {
    public static void Tests(){
        var font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},24);
        try {
            string[] samples={"기업 R&D 연구원으로서 갈등과 변화를 겪으며 자신의 삶을 다시 정리했습니다.\n인생 목표 · 다음 도전에서 다시 도전", "여러 매장을 운영하는 카페 사장", "함께 성장한 동료들과 인생을 돌아보며 새로운 도전을 준비한다", "🙂가족과 함께하는 시간과 건강 +5 · 인간관계 +10", "", null};
            foreach(var text in samples)foreach(bool wrap in new[]{true,false})foreach(var rect in new[]{new Rect(0,0,709,63),new Rect(0,0,185,29),new Rect(0,0,200,26),new Rect(0,0,86,33)}){
                var style=new GUIStyle{font=font,padding=new RectOffset(0,0,0,0),richText=false};
                string fitted=IFLifeApp.FitLabel(style,text,rect,24,wrap);
                if(fitted.Length>0&&!IFLifeApp.LabelFits(style,fitted,rect))throw new Exception("Text overflow after fitting: "+text);
                if(fitted.Contains("�"))throw new Exception("Broken Unicode in fitted label");
            }
            var body=new GUIStyle{font=font,fontSize=20,wordWrap=true};
            string description=samples[0];float measured=body.CalcHeight(new GUIContent(description),680)+3;
            if(!IFLifeApp.LabelFits(body,description,new Rect(0,0,680,measured)))throw new Exception("Measured ending block clipped");
            Debug.Log("IF LIFE TEXT LAYOUT CHECKS PASSED: Korean multiline, long labels, narrow buttons, Unicode, measured ending description");
        }finally{UnityEngine.Object.DestroyImmediate(font);}
    }
    public static void Build(){Tests();BoardClaritySetup.Build();}
}
