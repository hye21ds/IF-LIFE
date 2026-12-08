using System;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D careerCardsReference;int previewCareerIndex,careerCatalogSerial=-1;bool careerCatalogClosed;
    static readonly float[] careerCardRows={97,351,601};
    static readonly float[] careerCardColumns={356,600,842,1084};
    public static Rect CareerCardSource(int index){int n=Mathf.Clamp(index,0,11);return new Rect(careerCardColumns[n%4],careerCardRows[n/4],237,n<4?245:n<8?240:232);}
    Rect CareerArtRect(float x,float y,float w,float h){return new Rect(x*1600/1672,y*900/941,w*1600/1672,h*900/941);}
    void CareerArtText(float x,float y,float w,float h,string text,int size,Color color,bool bold=true){OneLine(CareerArtRect(x,y,w,h),text,size,color,bold,TextAnchor.MiddleCenter);}
    bool CareerArtHit(Rect source,string label){return GUI.Button(CareerArtRect(source.x,source.y,source.width,source.height),new GUIContent("",label),GUIStyle.none);}
    void CareerCatalogScreen(){
        var p=game.Current;var jobs=game.careers.careers;
        if(careerCardsReference==null)careerCardsReference=Resources.Load<Texture2D>("Careers/career-cards-reference");
        if(careerCatalogSerial!=game.s.serial){careerCatalogSerial=game.s.serial;previewCareerIndex=Array.FindIndex(jobs,j=>j.route==p.route);careerCatalogClosed=false;}
        if(careerCatalogClosed){Frame(new Rect(1140,138,448,576),true);Txt(new Rect(1170,225,388,96),"3단계 · 직업을 선택해 주세요",28,ink,true,TextAnchor.MiddleCenter);if(Button(new Rect(1170,425,388,64),"직업 카드 다시 열기",true))careerCatalogClosed=false;OneLine(new Rect(1160,610,408,35),Mathf.CeilToInt(game.s.remaining)+"초 후 기본 직업 선택",18,ink,false,TextAnchor.MiddleCenter);return;}
        Fill(new Rect(0,0,1600,900),navy);if(careerCardsReference!=null)Image(new Rect(0,0,1600,900),careerCardsReference);
        if(CareerArtHit(new Rect(1498,33,135,42),"직업 카드 닫기"))careerCatalogClosed=true;
        if(CareerArtHit(new Rect(18,330,188,53),"선택 가능한 직업 보기"))previewCareerIndex=Array.FindIndex(jobs,j=>j.route==p.route);
        for(int row=0;row<3;row++){
            var menu=new Rect(18,398+row*133,188,118);if(CareerArtHit(menu,"진로별 직업 미리보기"))previewCareerIndex=row*4;
            if(jobs[Mathf.Clamp(previewCareerIndex,0,11)].route==jobs[row*4].route)Outline(CareerArtRect(menu.x,menu.y,menu.width,menu.height),2,gold);
        }
        Frame(CareerArtRect(23,286,178,30));CareerArtText(26,288,172,26,p.route+" · "+Mathf.CeilToInt(game.s.remaining)+"초",14,cream);
        for(int i=0;i<12;i++){
            var rect=CareerCardSource(i);var job=jobs[i];bool eligible=job.route==p.route;
            // Replace baked +10 examples with live related-stat information. Choosing a career
            // keeps the existing total-100 game rules and grants no implicit stat bonus.
            float statY=i<4?272:i<8?526:766;Rect strip=CareerArtRect(rect.x+10,statY,rect.width-20,34);
            Crop(strip,careerCardsReference,new Rect(474,314,6,12));
            for(int n=0;n<job.relatedStats.Length;n++){
                float x=rect.x+13+n*107;EventIcon(14+job.relatedStats[n],CareerArtRect(x,statY+4,25,25));CareerArtText(x+27,statY+2,79,29,LifeGame.StatNames[job.relatedStats[n]],14,ink);
            }
            if(!eligible)Fill(CareerArtRect(rect.x,rect.y,rect.width,rect.height),new Color(.015f,.025f,.05f,.40f));
            if(CareerArtHit(rect,job.name+" 미리보기"))previewCareerIndex=i;
            if(previewCareerIndex==i)Outline(CareerArtRect(rect.x,rect.y,rect.width,rect.height),3,gold);
            Rect badge=CareerArtRect(rect.xMax-94,rect.yMax-31,88,25);Frame(badge);OneLine(new Rect(badge.x+3,badge.y+2,badge.width-6,badge.height-4),eligible?"선택 가능":"진로 다름",12,eligible?gold:faint,true,TextAnchor.MiddleCenter);
        }
        var selected=jobs[Mathf.Clamp(previewCareerIndex,0,11)];var tile=CareerCardSource(previewCareerIndex);
        Fill(CareerArtRect(1461,96,185,90),navy);EventIcon(selected.icon,CareerArtRect(1538,101,38,34));CareerArtText(1458,145,191,43,selected.name,21,cream);
        Crop(CareerArtRect(1464,236,184,132),careerCardsReference,new Rect(tile.x+9,tile.y+44,tile.width-18,89));
        Fill(CareerArtRect(1458,381,191,93),navy);Txt(CareerArtRect(1461,384,185,88),selected.description,17,cream,false,TextAnchor.MiddleCenter);
        Fill(CareerArtRect(1460,535,188,79),navy);
        for(int n=0;n<selected.relatedStats.Length;n++){float x=1476+n*103;EventIcon(14+selected.relatedStats[n],CareerArtRect(x,541,38,34));CareerArtText(x-15,579,74,30,LifeGame.StatNames[selected.relatedStats[n]],19,cream);}
        bool allowed=selected.route==p.route;Fill(CareerArtRect(1460,661,188,77),navy);Txt(CareerArtRect(1464,663,180,72),!allowed?"현재 선택한 진로는 "+p.route+"입니다. 해당 진로의 직업을 선택하세요.":"선택한 직업이 이후 사건과 엔딩에 반영됩니다.",16,cream,false,TextAnchor.MiddleCenter);
        bool before=GUI.enabled;GUI.enabled=before&&allowed&&MyTurn;
        if(!allowed||!MyTurn){Fill(CareerArtRect(1463,748,187,65),navy);Frame(CareerArtRect(1463,748,187,65));CareerArtText(1470,755,174,51,allowed?"선택 기다리는 중":"진로가 다른 카드",17,faint);}
        if(CareerArtHit(new Rect(1463,748,187,65),"직업 선택하기")){int option=Array.FindIndex(game.CareerOptions(),j=>j.id==selected.id);if(option>=0)Send("career",option);}
        GUI.enabled=before;
    }
}
}
