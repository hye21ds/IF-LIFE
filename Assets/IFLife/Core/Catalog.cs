using System;
using System.Collections.Generic;
using System.Linq;
namespace IFLife
{
    [Serializable] public sealed class CatalogData { public int schemaVersion; public Card[] cards; }
    public sealed class Catalog
    {
        readonly Card[] cards;
        public IEnumerable<Card> Cards { get { return cards; } }
        public Catalog(CatalogData data)
        {
            if(data==null||data.schemaVersion!=1||data.cards==null)throw new ArgumentException("Cards.json: invalid schemaVersion/cards.");
            cards=data.cards;var ids=new HashSet<string>();
            foreach(var c in cards){
                if(c==null||string.IsNullOrWhiteSpace(c.id)||!ids.Add(c.id))throw new ArgumentException("Missing or duplicate card ID.");
                if(string.IsNullOrWhiteSpace(c.title)||c.stage<1||c.stage>6||c.choices==null||c.choices.Length<2||c.choices.Length>3||c.defaultChoice<0||c.defaultChoice>=c.choices.Length)throw new ArgumentException(c.id+": invalid card fields.");
                foreach(var v in c.choices)if(v==null||string.IsNullOrWhiteSpace(v.text)||v.item < -1||v.item>5||new[]{v.money,v.knowledge,v.health,v.happiness,v.relations}.Any(x=>x < -100||x>100))throw new ArgumentException(c.id+": invalid choice.");
                if(c.choices[c.defaultChoice].money<0)throw new ArgumentException(c.id+": default choice must be free.");
            }
            var expected=new HashSet<string>();
            for(int n=1;n<=12;n++)expected.Add("B"+n.ToString("00"));
            for(int n=1;n<=15;n++)expected.Add("G"+n.ToString("00"));
            for(int n=1;n<=3;n++)expected.Add("C"+n.ToString("00"));
            if(!expected.SetEquals(ids)||cards.Sum(c=>c.choices.Length)!=62)throw new ArgumentException("Expected B01-B12, G01-G15, C01-C03 and 62 choices.");
            foreach(var c in cards){
                int n=int.Parse(c.id.Substring(1));
                int stage=c.id[0]=='B'?(n==1?1:n==2?2:n==12?6:3+(n-3)%3):c.id[0]=='C'?n*2-1:n<=3?1:n<=6?2:n<=9?3:n<=11?4:n<=13?5:6;
                int route=c.id[0]=='B'&&n>=3&&n<=11?(n-3)/3:-1;
                int vacation=c.id[0]=='G'&&n>=4&&n<=6?n-4:-1;
                string kind=c.id[0]=='B'?"major":c.id[0]=='G'?"general":"community";
                if(c.stage!=stage||c.route!=route||c.vacation!=vacation||c.kind!=kind||c.choices.Length!=((c.id=="B01"||c.id=="B02")?3:2))throw new ArgumentException(c.id+": invalid routing metadata.");
            }
        }
        public Card For(int stage,int round,Player p,int dice)
        {
            if(round==1)return cards.Single(c=>c.kind=="major"&&c.stage==stage&&(c.route<0||c.route==p.route));
            if(stage==2)return cards.Single(c=>c.kind=="general"&&c.vacation==p.vacation);
            var pool=cards.Where(c=>c.kind=="general"&&c.stage==stage).OrderBy(c=>c.id).ToArray();
            return pool[(dice-1)%pool.Length];
        }
        public Card Community(int stage){return cards.Single(c=>c.kind=="community"&&c.stage==stage);}
    }
}
