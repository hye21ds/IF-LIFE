using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using IFLife;

public static class RecordTests
{
    static void Check(bool value,string reason){if(!value)throw new Exception("Record/inventory: "+reason);}
    static string Encode(MatchRecord value){using(var stream=new MemoryStream()){new DataContractJsonSerializer(typeof(MatchRecord)).WriteObject(stream,value);return Encoding.UTF8.GetString(stream.ToArray());}}
    static MatchRecord Decode(string value){using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(value)))return (MatchRecord)new DataContractJsonSerializer(typeof(MatchRecord)).ReadObject(stream);}
    public static void Run(Catalog catalog)
    {
        var game=new LifeGame(catalog,7);game.Join("a","기록 A",0,3);game.Join("b","기록 B",1,2);game.Ready("a");game.Ready("b");game.Start();
        for(int i=0;i<100&&!game.State.finished;i++)game.Timeout();Check(game.State.finished,"completed source match");
        game.Log("CHAT_SHOULD_NOT_BE_SAVED");
        var record=MatchRecord.Capture(Guid.NewGuid().ToString("N"),"content",game.State,catalog);
        string directory=Path.Combine(Path.GetTempPath(),"if-life-record-test-"+Guid.NewGuid().ToString("N"));
        string path=MatchFiles.Save(directory,record,Encode);
        Check(!File.ReadAllText(path).Contains("CHAT_SHOULD_NOT_BE_SAVED"),"chat/feed excluded");
        var read=MatchFiles.Load(path,Decode);
        Check(read.players.Length==2&&read.players.All(p=>p.decisions.Length==15),"record roundtrip");
        Check(read.players.Select(p=>p.avatar).SequenceEqual(new[]{3,2}),"selected avatars preserved");
        var legacy=Regex.Replace(File.ReadAllText(path),"\"avatar\":[0-9]+,","");
        Check(!legacy.Contains("\"avatar\""),"older record lacks avatar property");
        var legacyRecord=Decode(legacy);legacyRecord.Validate();
        Check(legacyRecord.players.All(p=>p.avatar==0),"legacy records use the default avatar");
        Check(read.players[0].ending==record.players[0].ending&&read.players[0].decisions[0].title==record.players[0].decisions[0].title,"labels preserved");
        var before=File.ReadAllText(path);MatchFiles.Save(directory,record,Encode);Check(File.ReadAllText(path)==before,"duplicate save preserves existing file");
        bool rejected=false;try{MatchFiles.Load(path,s=>new MatchRecord());}catch(ArgumentException){rejected=true;}Check(rejected,"malformed record rejected");
        var pending=new LifeGame(catalog,7);pending.Join("a","A",0);pending.Join("b","B",0);pending.Ready("a");pending.Ready("b");pending.Start();
        while(!(pending.State.stage==2&&pending.State.round==1&&pending.State.turn==1))pending.Timeout();
        foreach(var p in pending.State.players){p.items.Clear();p.items.AddRange(new[]{0,1,2});}
        pending.Timeout();Check(pending.State.rewardOwner=="a","full reward pauses for correct owner");
        int revision=pending.State.revision;Check(!pending.ResolveReward("b",revision,0),"wrong owner rejected");
        Check(!pending.Choose("a",revision,0),"normal choice blocked during reward");
        int item=pending.State.players[0].pendingRewards[0];Check(pending.ResolveReward("a",revision,1),"replace reward accepted");
        Check(pending.State.players[0].items[1]==item&&pending.State.players[0].items.Count==3,"replacement bounded");
        Check(!pending.ResolveReward("a",revision,1),"stale replacement rejected");pending.Timeout();
        Check(pending.State.rewardOwner==""&&pending.State.players[1].items.SequenceEqual(new[]{0,1,2}),"timeout declines only new reward");
        Console.WriteLine("PASS: persisted results, malformed data, duplicate save and inventory replacement.");
    }
}
