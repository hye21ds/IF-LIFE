using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D choiceRecordReference;
    bool ChoiceResultVisible {get{return started&&game.s.phase=="result"&&game.s.choiceResultPending&&game.s.choiceBefore.Length==5&&game.s.choiceAfter.Length==5;}}
    // Pixel coordinates always use the original 1536x1024 canvas, even if Unity resizes imports.
    Rect ChoiceRecordRect(float x,float y,float w,float h){return new Rect(125+x*1350/1536,y*900/1024,w*1350/1536,h*900/1024);}
    public static Rect ChoiceRecordUV(Rect source){return new Rect(source.x/1536f,1-(source.y+source.height)/1024f,source.width/1536f,source.height/1024f);}
    void ChoiceRecordCrop(Rect target,Rect source){if(choiceRecordReference!=null)GUI.DrawTextureWithTexCoords(target,choiceRecordReference,ChoiceRecordUV(source));}
    void ChoiceRecordBlank(float x,float y,float w,float h,Rect sample){ChoiceRecordCrop(ChoiceRecordRect(x,y,w,h),sample);}
    void ChoiceRecordText(float x,float y,float w,float h,string text,int size,Color color,bool bold=true){OneLine(ChoiceRecordRect(x,y,w,h),text,size,color,bold,TextAnchor.MiddleCenter);}
    void ChoiceRecordPill(Rect r,string text,Color color){float radius=r.height/2;Fill(new Rect(r.x+radius,r.y,r.width-r.height,r.height),color);Circle(r.x+radius,r.center.y,radius,color);Circle(r.xMax-radius,r.center.y,radius,color);OneLine(r,text,20,cream,true,TextAnchor.MiddleCenter);}
    void ChoiceResultScreen(){
        if(choiceRecordReference==null)choiceRecordReference=Resources.Load<Texture2D>("Results/choice-record-reference");
        var s=game.s;var p=game.Current;var card=game.content.Get(s.card);var history=p.history.Last();
        if(choiceRecordReference!=null)Image(new Rect(125,0,1350,900),choiceRecordReference);else Frame(new Rect(125,80,1350,760));
        ChoiceRecordBlank(574,175,70,69,new Rect(1100,184,6,53));DrawCharacterPortrait(ChoiceRecordRect(578,179,62,62),p.avatar,CharacterStageFor(p));
        ChoiceRecordBlank(649,183,570,56,new Rect(1100,184,6,53));OneLine(ChoiceRecordRect(653,185,560,53),p.name+" · "+card.title,27,cream,true,TextAnchor.MiddleLeft);
        ChoiceRecordBlank(398,278,291,71,new Rect(1165,268,5,82));ChoiceRecordText(401,279,286,69,history.choice,33,navy);
        ChoiceRecordBlank(752,270,430,77,new Rect(1165,268,5,82));Txt(ChoiceRecordRect(760,275,414,70),card.description,21,navy,false,TextAnchor.MiddleCenter);
        float[] columns={206,441,665,890,1114};float[] widths={220,210,211,212,218};
        for(int i=0;i<5;i++){
            float x=columns[i],width=widths[i];int delta=s.choiceAfter[i]-s.choiceBefore[i];
            ChoiceRecordBlank(x+25,526,width-50,39,new Rect(x+9,527,4,36));
            ChoiceRecordText(x+25,527,width-50,38,s.choiceBefore[i]+" → "+s.choiceAfter[i],26,cream);
            ChoiceRecordBlank(x+23,566,width-46,42,new Rect(x+9,566,4,40));
            ChoiceRecordPill(ChoiceRecordRect(x+(width-128)/2,569,128,37),delta==0?"변화 없음":(delta>0?"+":"")+delta,delta<0?new Color(.61f,.24f,.18f):delta>0?new Color(.08f,.51f,.36f):new Color(.33f,.30f,.37f));
        }
        int total=s.choiceAfter.Sum(),growth=total-s.choiceBefore.Sum();
        ChoiceRecordBlank(995,668,165,50,new Rect(956,674,8,42));ChoiceRecordText(997,669,161,48,total+" / 100",33,cream);
        // The growth badge and bar are live data, never the example's baked +5 or 60 percent.
        ChoiceRecordBlank(1194,675,108,30,new Rect(1190,677,10,25));ChoiceRecordText(1191,674,114,33,growth==0?"변화 없음":(growth>0?"+":"")+growth+" 성장",22,ink);
        ChoiceRecordBlank(217,716,1110,61,new Rect(942,704,6,12));DrawDiceProgress(ChoiceRecordRect(230,729,1086,35),Mathf.Clamp01(total/100f));
        string buttonText=MyTurn?ChoiceResultNextAction()+" →":p.name+" 님이 결과를 확인하는 중";
        ChoiceRecordBlank(520,837,520,47,new Rect(520,837,8,47));ChoiceRecordText(526,838,508,45,buttonText,28,ink);
        bool old=GUI.enabled;GUI.enabled=old&&MyTurn;if(GUI.Button(ChoiceRecordRect(465,823,608,77),new GUIContent("",buttonText),GUIStyle.none))Send("confirm-choice");GUI.enabled=old;
        ChoiceRecordBlank(555,902,520,49,new Rect(1300,906,4,30));
        ChoiceRecordText(502,902,532,24,ChoiceResultTransitionNote(),19,cream);
        ChoiceRecordText(502,925,532,24,TurnSeconds+"초 후 자동으로 진행합니다.",16,cream,false);
    }
}
}

