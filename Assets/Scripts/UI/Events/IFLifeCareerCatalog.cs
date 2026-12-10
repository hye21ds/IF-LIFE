using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D careerCardsReference;
    int careerCatalogSerial=-1;
    string browsedCareerRoute="";
    static readonly float[] careerCardRows={97,351,601};
    static readonly float[] careerCardColumns={356,600,842,1084};

    public static Rect CareerCardSource(int index){
        int n=Mathf.Clamp(index,0,11);
        return new Rect(careerCardColumns[n%4],careerCardRows[n/4],237,n<4?245:n<8?240:232);
    }

    public static Rect CareerPhotoSource(int index){
        var tile=CareerCardSource(index);
        return new Rect(tile.x+9,tile.y+44,tile.width-18,89);
    }

    public static int CareerCardAtPoint(Vector2 point){
        var source=new Vector2(point.x*1672/1600,point.y*900/941);
        for(int i=0;i<12;i++)if(CareerCardSource(i).Contains(source))return i;
        return -1;
    }

    void DrawCareerPhoto(Rect rect,int index){
        if(careerCardsReference==null)return;
        Rect source=CareerPhotoSource(index);
        // The original art canvas remains the UV reference after importer resizing.
        GUI.DrawTextureWithTexCoords(rect,careerCardsReference,
            new Rect(source.x/1672f,1-source.yMax/941f,source.width/1672f,source.height/941f));
    }

    void CareerCatalogScreen(){
        var p=game.Current;
        var jobs=game.careers.careers;
        if(careerCardsReference==null)careerCardsReference=Resources.Load<Texture2D>("Careers/career-cards-reference");
        if(careerCatalogSerial!=game.s.serial){
            careerCatalogSerial=game.s.serial;
            browsedCareerRoute=p.route;
        }

        Fill(new Rect(0,130,1600,770),new Color(.02f,.035f,.07f,.97f));
        Frame(new Rect(64,146,1472,660));
        OneLine(new Rect(102,161,1396,58),"3단계 · "+p.name+"의 직업 선택",34,gold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(112,224,1376,36),p.route+" 진로 · "+(MyTurn?"고른 직업은 이후 사건과 엔딩에 반영됩니다":p.name+" 님이 직업을 고르고 있습니다"),22,cream,false,TextAnchor.MiddleCenter);
        string[] routes=jobs.Select(job=>job.route).Distinct().ToArray();
        for(int i=0;i<routes.Length;i++){
            string route=routes[i];
            if(Button(new Rect(388+i*278,276,266,45),route+(route==p.route?" · 선택 가능한 진로":" · 미리보기"),browsedCareerRoute==route))browsedCareerRoute=route;
        }
        bool ownRoute=browsedCareerRoute==p.route;
        var visible=jobs.Where(job=>job.route==browsedCareerRoute).ToArray();
        var options=game.CareerOptions();
        for(int i=0;i<visible.Length;i++){
            var job=visible[i];
            float x=91+i*357;
            Frame(new Rect(x,339,347,365),true);
            DrawCareerPhoto(new Rect(x+24,361,299,119),Array.IndexOf(jobs,job));
            OneLine(new Rect(x+20,482,307,41),job.name,27,ink,true,TextAnchor.MiddleCenter);
            Txt(new Rect(x+21,528,305,59),job.description,20,ink,false,TextAnchor.MiddleCenter);
            string stats=string.Join(" · ",job.relatedStats.Select(stat=>LifeGame.StatNames[stat]));
            OneLine(new Rect(x+19,591,309,26),stats,18,muted,true,TextAnchor.MiddleCenter);
            var example=game.content.cards.FirstOrDefault(card=>card.id=="J_"+job.id+"_2");
            if(example!=null)OneLine(new Rect(x+18,619,311,25),"이후 사건 · "+example.title,17,ink,true,TextAnchor.MiddleCenter);
            int option=Array.IndexOf(options,job);
            if(Button(new Rect(x+18,649,311,43),ownRoute?"이 직업 선택":"다른 진로의 직업",true,MyTurn&&option>=0))Send("career",option);
        }
        string deadline=TurnSeconds+"초 남음";
        if(options.Length>0)deadline+=" · 미선택 시 "+options[0].name+" 선택";
        if(!MyTurn)deadline=p.name+" 님을 기다리는 중 · "+deadline;
        OneLine(new Rect(130,735,1340,38),deadline,22,cream,true,TextAnchor.MiddleCenter);
    }
}
}