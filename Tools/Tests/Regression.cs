using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using IFLife;
using System.IO;
using System.Runtime.Serialization.Json;
static class Regression
{
    static int checks;
    static void Check(bool condition,string message){checks++;if(!condition)throw new Exception(message);}
    static void Main(string[] args)
    {
        LanRoomCodeTests.Run();
        Catalog catalog;using(var f=File.OpenRead(args[0]))catalog=new Catalog((CatalogData)new DataContractJsonSerializer(typeof(CatalogData)).ReadObject(f));
        var checkpointTiles = new[] { 6, 13, 20, 27, 33, 39 };
        for (int stage = 1; stage <= LifeBoard.StageCount; stage++)
        {
            int start = stage == 1 ? 0 : checkpointTiles[stage - 2] + 1;
            Check(LifeBoard.Start(stage) == start && LifeBoard.Checkpoint(stage) == checkpointTiles[stage - 1], "board boundaries");
            for (int tile = start; tile <= checkpointTiles[stage - 1]; tile++)
                Check(LifeBoard.StageAt(tile) == stage, "board stage mapping");
        }
        Check(catalog.Cards.Count()==30,"card count");
        Check(catalog.Cards.Sum(x=>x.choices.Length)==62,"choice count");
        CheckGoals();
        var invalid=catalog.Cards.ToArray();int original=invalid[0].choices[invalid[0].defaultChoice].money;invalid[0].choices[invalid[0].defaultChoice].money=-1;
        bool rejected=false;try{new Catalog(new CatalogData{schemaVersion=1,cards=invalid});}catch(ArgumentException){rejected=true;}
        Check(rejected,"paid timeout defaults rejected");invalid[0].choices[invalid[0].defaultChoice].money=original;
        var endings=new System.Collections.Generic.HashSet<string>();
        for(int route=0;route<3;route++)for(int pattern=0;pattern<8;pattern++){
            var g=new LifeGame(catalog,7);g.Join("a","A",0);g.Join("b","B",1);g.Ready("a");g.Ready("b");g.Start();
            Check(!g.Choose("b",g.State.revision,0),"out-of-turn rejected");
            Check(!g.Choose("a",g.State.revision-1,0),"stale request rejected");
            int guard=0;
            while(!g.State.finished&&guard++<200){
                var s=g.State;if(s.rewardOwner!=""){g.ResolveReward(s.rewardOwner,s.revision,-1);continue;}if(s.community){g.Vote("a",s.revision,0);g.FinishCommunity();continue;}
                string id=s.players[s.turn].id;int revision=s.revision;
                int position = s.players[s.turn].position;
                Check(LifeBoard.StageAt(position) == s.stage, "turn starts inside the active stage");
                if (s.round == 1)
                    Check(position == LifeBoard.Checkpoint(s.stage), "major choice uses the checkpoint");
                int choice=s.card.id=="B01"?1:s.card.id=="B02"?route:s.round==1&&s.stage>=3&&s.stage<=5?(pattern>>(s.stage-3))&1:s.card.choices.Length-1;
                Check(g.Choose(id,revision,choice),"legal choice accepted");
                Check(!g.Choose(id,revision,choice),"duplicate request rejected");
            }
            Check(g.State.finished,"complete match");
            foreach(var p in g.State.players){Check(p.history.Count==15,"equal opportunities");Check(p.history.Count(x=>x.StartsWith("G05:"))==1,"guaranteed callback");Check(p.position==39,"goal position");endings.Add(p.ending);}
        }
        Check(endings.Count==6,"all six endings reachable");
        var timeout=new LifeGame(catalog);timeout.Join("a","A",0);timeout.Join("b","B",0);timeout.Ready("a");timeout.Ready("b");timeout.Start();
        for(int i=0;i<100&&!timeout.State.finished;i++)timeout.Timeout();Check(timeout.State.finished,"AFK match completes");
        var itemGame=new LifeGame(catalog);itemGame.Join("a","A",0);itemGame.Join("b","B",0);itemGame.Ready("a");itemGame.Ready("b");itemGame.Start();
        itemGame.State.players[0].items.Clear();itemGame.State.players[0].items.AddRange(new[]{0,1});
        int old=itemGame.State.revision;Check(itemGame.UseItem("a",old,0),"use item");Check(!itemGame.UseItem("a",itemGame.State.revision,1),"one item per turn");Check(!itemGame.Choose("a",old,0),"item invalidates stale input");
        DecisionOutcomeTests.Run(catalog);
        PracticeMatchTests.Run(catalog);
        RematchTests.Run(catalog);
        // Exercise real TCP framing, UTF-8, roundtrip and cleanup on an ephemeral port.
        var reservation=new TcpListener(IPAddress.Loopback,0);reservation.Start();int port=((IPEndPoint)reservation.LocalEndpoint).Port;reservation.Stop();
        using(var server=new RoomTransport())using(var client=new RoomTransport()){
            server.Host(port);client.Connect("127.0.0.1",port);RoomTransport.Incoming incoming;string peer=null;
            var until=DateTime.UtcNow.AddSeconds(5);
            while(DateTime.UtcNow<until&&peer==null){if(server.Inbox.TryDequeue(out incoming)&&incoming.kind==IncomingKind.Connected)peer=incoming.peer;Thread.Sleep(5);}
            Check(peer!=null,"TCP connects");server.Send(peer,"안녕");bool got=false;until=DateTime.UtcNow.AddSeconds(5);
            while(DateTime.UtcNow<until&&!got){if(client.Inbox.TryDequeue(out incoming))got=incoming.text=="안녕";Thread.Sleep(5);}Check(got,"UTF8 frame roundtrip");
            client.Send("server","choice");got=false;until=DateTime.UtcNow.AddSeconds(5);
            while(DateTime.UtcNow<until&&!got){if(server.Inbox.TryDequeue(out incoming))got=incoming.peer==peer&&incoming.text=="choice";Thread.Sleep(5);}Check(got,"server binds sender identity");
        }
        RecordTests.Run(catalog);
        NetworkIntegration.Run(catalog);
        Console.WriteLine("PASS "+checks+" checks; 24 complete matches; 6 endings; TCP roundtrip");
    }

    static void CheckGoals()
    {
        var player = new Player { goal = 0, money = 89 };
        Check(!LifeGame.GoalMet(player) && LifeGoals.Progress(player) == "돈 89/90", "economy progress shows the recorded threshold");
        player.money = 90;
        Check(LifeGame.GoalMet(player), "economy passes at 90");
        player.goal = 1;
        player.happiness = 70;
        player.relations = 59;
        Check(!LifeGame.GoalMet(player) && LifeGoals.Describe(player.goal).Contains("인간관계 60 이상"), "both happiness thresholds are required");
        player.relations = 60;
        Check(LifeGame.GoalMet(player), "happiness passes at both thresholds");
        player.goal = 2;
        player.money = 40;
        player.knowledge = 50;
        player.health = 59;
        player.happiness = 50;
        player.relations = 50;
        Check(!LifeGame.GoalMet(player) && LifeGoals.Progress(player).Contains("건강 59/60"), "balance requires all five thresholds");
        player.health = 60;
        Check(LifeGame.GoalMet(player), "balance passes at all thresholds");
    }
}
