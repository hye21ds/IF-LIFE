using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;

namespace IFLife
{
    [Serializable] public class DecisionRecord { public string cardId,title,choice; }
    [Serializable] public class PlayerRecord
    {
        public string name,ending; public int goal,route,money,knowledge,health,happiness,relations;
        [OptionalField] public int avatar;
        public bool goalMet; public DecisionRecord[] decisions;
    }
    [Serializable] public class MatchRecord
    {
        public int schemaVersion=1;
        public string roomId,contentVersion,completedUtc;
        [OptionalField] public bool practice;
        public PlayerRecord[] players;
        public static MatchRecord Capture(string roomId,string contentVersion,GameState state,Catalog catalog,bool practice=false)
        {
            if(state==null||!state.finished)throw new InvalidOperationException("Only completed matches can be saved.");
            var cards=catalog.Cards.ToDictionary(c=>c.id);
            var record=new MatchRecord{roomId=roomId,contentVersion=contentVersion,completedUtc=DateTime.UtcNow.ToString("o"),practice=practice,players=state.players.Select(p=>new PlayerRecord{
                name=p.name,ending=p.ending,goal=p.goal,avatar=p.avatar,route=p.route,goalMet=LifeGame.GoalMet(p),money=p.money,knowledge=p.knowledge,health=p.health,happiness=p.happiness,relations=p.relations,
                decisions=p.history.Select(h=>{
                    var parts=h.Split(':');int index=int.Parse(parts[1]);var card=cards[parts[0]];
                    return new DecisionRecord{cardId=card.id,title=card.title,choice=card.choices[index].text};
                }).ToArray()}).ToArray()};
            record.Validate();return record;
        }
        public void Validate()
        {
            Guid id;DateTime when;
            if(schemaVersion!=1||!Guid.TryParseExact(roomId,"N",out id)||string.IsNullOrWhiteSpace(contentVersion)||!DateTime.TryParse(completedUtc,out when)||players==null||players.Length<2||players.Length>4)
                throw new ArgumentException("Invalid match record header.");
            foreach(var p in players){
                if(p==null||string.IsNullOrWhiteSpace(p.name)||p.name.Length>20||p.route<0||p.route>2||p.goal<0||p.goal>2||!AvatarCatalog.IsValid(p.avatar)||p.money<0||string.IsNullOrWhiteSpace(p.ending)||p.decisions==null||p.decisions.Length!=15||
                    new[]{p.knowledge,p.health,p.happiness,p.relations}.Any(x=>x<0||x>100))throw new ArgumentException("Invalid player record.");
                foreach(var d in p.decisions)if(d==null||string.IsNullOrWhiteSpace(d.cardId)||string.IsNullOrWhiteSpace(d.title)||string.IsNullOrWhiteSpace(d.choice)||d.title.Length>300||d.choice.Length>300)throw new ArgumentException("Invalid decision record.");
            }
        }
    }
    public static class MatchFiles
    {
        public const int MaxBytes=262144;
        public static string Save(string directory,MatchRecord record,Func<MatchRecord,string> encode)
        {
            record.Validate();string json=encode(record);
            if(System.Text.Encoding.UTF8.GetByteCount(json)>MaxBytes)throw new InvalidDataException("Match record too large.");
            Directory.CreateDirectory(directory);string path=Path.Combine(directory,record.roomId+".json");
            if(File.Exists(path))return path;
            string temporary=Path.Combine(directory,record.roomId+"."+Guid.NewGuid().ToString("N")+".tmp");
            try{File.WriteAllText(temporary,json,new System.Text.UTF8Encoding(false));File.Move(temporary,path);}
            finally{if(File.Exists(temporary))File.Delete(temporary);}
            return path;
        }
        public static MatchRecord Load(string path,Func<string,MatchRecord> decode)
        {
            if(new FileInfo(path).Length>MaxBytes)throw new InvalidDataException("Match record too large.");
            var record=decode(File.ReadAllText(path));if(record==null)throw new InvalidDataException("Empty record.");record.Validate();return record;
        }
    }
}
