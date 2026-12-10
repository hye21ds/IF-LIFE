using System;
using System.Linq;
using IFLife;

static class DecisionOutcomeTests
{
    static void Check(bool condition, string reason)
    {
        if (!condition) throw new Exception("Decision outcome: " + reason);
    }

    public static void Run(Catalog catalog)
    {
        var game = new LifeGame(catalog);
        var a = game.Join("a", "A", 0);
        var b = game.Join("b", "B", 0);
        var c = game.Join("c", "C", 0);
        foreach (var player in game.State.players) game.Ready(player.id);
        game.Start();
        var state = game.State;
        Check(state.latestDecisions.Length == 0 && a.latestDecision == null, "no result before the first choice");
        a.knowledge = 99;
        var card = state.card;
        int revision = state.revision;
        Check(game.Choose(a.id, revision, card.defaultChoice), "manual outcome choice accepted");
        var manual = state.latestDecisions.Single();
        Check(manual == a.latestDecision && manual.playerId == a.id && manual.stage == 1 && manual.revision == revision, "manual result identity and phase");
        Check(manual.cardId == card.id && manual.cardTitle == card.title && manual.choiceIndex == card.defaultChoice && manual.choiceText == card.choices[card.defaultChoice].text, "manual result labels");
        Check(!manual.automatic && !manual.community && manual.knowledge == 1, "manual default index still manual and cap applied");
        card = state.card;
        game.Timeout();
        Check(state.latestDecisions.Single() == b.latestDecision && b.latestDecision.cardId == card.id && b.latestDecision.choiceIndex == card.defaultChoice && b.latestDecision.automatic, "timeout publishes the default result");
        Check(a.latestDecision == manual, "other selections preserve each player's last result");
        game.Timeout();

        var paid = state.card.choices[0];
        a.money = -paid.money - 5;
        Check(!game.Choose(a.id, state.revision, 0) && a.latestDecision == manual, "unaffordable choice leaves result unchanged");
        a.items.Add(5);
        Check(game.UseItem(a.id, state.revision, 5), "discount item accepted");
        Check(game.Choose(a.id, state.revision, 0) && a.money == 0 && a.latestDecision.money == paid.money + 5, "outcome includes actual discounted cost");
        game.Timeout();
        game.Timeout();

        Check(state.community, "first community activity reached");
        a.money = 50;
        a.relations = 99;
        b.relations = 50;
        c.health = 99;
        Check(game.Vote(a.id, state.revision, 0) && game.Vote(b.id, state.revision, 0), "two valid participation votes");
        game.Timeout();
        var outcomes = state.latestDecisions;
        Check(state.stage == 2 && outcomes.Length == 3 && outcomes.All(o => o.community && o.stage == 1 && o.cardId == "C01"), "community result preserves its stage after advancement");
        Check(outcomes[0] == a.latestDecision && outcomes[0].relations == 1 && outcomes[0].money == -5 && !outcomes[0].automatic, "first participant receives capped bonus and pays cost");
        Check(outcomes[1] == b.latestDecision && outcomes[1].relations == 3, "second participant receives full social bonus");
        Check(outcomes[2] == c.latestDecision && outcomes[2].choiceIndex == 1 && outcomes[2].automatic && outcomes[2].health == 1, "absence defaults to rest and caps health");
        Console.WriteLine("PASS: manual and automatic outcomes report actual stat deltas, discounts and community bonuses.");
    }
}
