using System;
using System.Globalization;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    // Measure the same style used for drawing, including padding and Korean wrapping.
    public static bool LabelFits(GUIStyle style,string text,Rect rect){
        var content=new GUIContent(text??"");
        return rect.width>0&&rect.height>0&&style.CalcHeight(content,rect.width)<=rect.height-1
            &&(style.wordWrap||style.CalcSize(content).x<=rect.width-1);
    }
    public static string FitLabel(GUIStyle style,string text,Rect rect,int preferredSize,bool wrap){
        text=text??"";style.wordWrap=wrap;style.fontSize=Math.Max(1,preferredSize);
        if(string.IsNullOrEmpty(text))return "";
        int minimum=Math.Min(12,style.fontSize);
        while(style.fontSize>minimum&&!LabelFits(style,text,rect))style.fontSize--;
        if(LabelFits(style,text,rect))return text;
        // Preserve complete Unicode text elements when an exceptionally long label needs an ellipsis.
        if(!LabelFits(style,"…",rect))return "";
        int[] elements=StringInfo.ParseCombiningCharacters(text);int lo=0,hi=elements.Length;
        while(lo<hi){int mid=(lo+hi+1)/2;int end=mid==elements.Length?text.Length:elements[mid];
            if(LabelFits(style,text.Substring(0,end)+"…",rect))lo=mid;else hi=mid-1;
        }
        int length=lo==elements.Length?text.Length:elements[lo];return text.Substring(0,length)+"…";
    }
    float TextBlockHeight(string text,float width,int size,bool bold){
        var style=new GUIStyle(uiText){font=font,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,wordWrap=true};
        return Mathf.Ceil(style.CalcHeight(new GUIContent(text??""),Mathf.Max(1,width)))+3;
    }
}
}
