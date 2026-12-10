using System;
using System.Linq;
using IFLife;
using UnityEngine;

public static class ProjectRouteSetup {
    static void Check(bool value, string message) {
        if (!value) throw new InvalidOperationException("PROJECT ROUTE: " + message);
    }

    static LifeGame NewGame() {
        var content = JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        var game = new LifeGame(content);
        game.Add("혜나", 0, 0);
        game.Add("종서", 1, 1);
        foreach (var player in game.s.players) player.ready = true;
        Check(game.StartPositionGame(), "start coordinated match");
        game.s.positionSocialMask = 3;
        var participant = game.Current;
        participant.route = "취업";
        participant.careerId = "JOB01";
        participant.personalTurningDone = true;
        participant.stats = new[] {20,20,20,20,20};
        foreach (int stage in new[] {2,3,4}) participant.history.Add(new History {card = "J_JOB01_" + stage});
        return game;
    }

    static void RollFrom(LifeGame game, int from, int face) {
        game.s.turn = 0;
        game.s.phase = "roll";
        game.s.positionLanding = false;
        game.s.positionLandingCard = "";
        game.s.positionChoices = 0;
        game.Current.position = from;
        game.Roll(face);
        Check(game.s.players[0].position == Math.Min(31, from + face), "the route never changes movement distance");
    }

    static void PickRoute(LifeGame game, int option) {
        RollFrom(game, 16, 3);
        Check(game.s.phase == "choice" && game.s.card == LifeGame.ProjectRouteCard && game.s.positionChoices == 1,
            "the first fourth-stage normal landing is replaced by one route choice");
        var actor = game.Current;
        var card = game.content.Get(game.s.card);
        var before = (int[])actor.stats.Clone();
        var forecast = game.PreviewChoiceStats(actor, card.choices[option]);
        var followup = game.content.Get(option == 0 ? "PX02" : "PX03");
        var hint = game.ProjectChoiceHint(card, option);
        Check(followup.choices.All(choice => hint.Contains(LifeGame.Effect(choice))) &&
            !forecast.SequenceEqual(before) && forecast.Sum() == 100,
            "the choice shows both real follow-up effects and actual trade-offs at the cap");
        Check(game.Choose(option) && actor.stats.SequenceEqual(forecast),
            "the route's displayed actual stat changes match the model");
        Check(game.ConfirmChoiceResult() && actor.pendingPositionStories.Count == 0,
            "taking the project does not also queue the replaced normal event");
    }

    public static void Tests() {
        for (int option = 0; option <= 1; option++) {
            var game = NewGame();
            PickRoute(game, option);
            RollFrom(game, 19, 3);
            Check(game.s.card == "G122", "a route is not offered twice in the same match");
            Check(game.Choose(game.DefaultChoiceIndex(game.content.Get(game.s.card))) && game.ConfirmChoiceResult(),
                "finish the ordinary event before the follow-up");

            game.s = JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
            string followup = option == 0 ? "PX02" : "PX03";
            RollFrom(game, 22, 2);
            Check(game.s.card == followup && game.s.positionChoices == 1,
                "the selected branch survives a session snapshot and replaces the next eligible landing");
            var actor = game.Current;
            var card = game.content.Get(game.s.card);
            string context = game.ChoiceStoryContext(actor, card);
            var forecast = game.PreviewChoiceStats(actor, card.choices[0]);
            Check(context.Contains(actor.history.Last(entry => entry.card == LifeGame.ProjectRouteCard).choice) &&
                game.Choose(0) && actor.stats.SequenceEqual(forecast) && actor.history.Last().cause == context,
                "the real branch is visible and persisted with its applied effect");
            Check(game.ConfirmChoiceResult(), "finish the branch follow-up");
            RollFrom(game, 24, 1);
            Check(game.s.card == "G125", "the branch cannot be farmed");
        }

        for (int option = 0; option <= 1; option++) {
            var skipped = NewGame();
            PickRoute(skipped, option);
            RollFrom(skipped, 22, 4);
            Check(skipped.s.phase == "result" && skipped.s.card.StartsWith("G20"), "warning landing keeps its own event");
            var participant = skipped.s.players[0];
            int earlierRolls = participant.positionRolls;
            RollFrom(skipped, 26, 5);
            string followupId = option == 0 ? "PX02" : "PX03";
            Check(skipped.s.phase == "choice" && skipped.s.card == followupId &&
                !participant.boardComplete && participant.position == 31 && skipped.s.positionChoices == 1,
                "the retirement landing opens the skipped project story before marking the player ready");

            skipped.s = JsonUtility.FromJson<Session>(JsonUtility.ToJson(skipped.s));
            participant = skipped.s.players[0];
            var followup = skipped.content.Get(followupId);
            var forecast = skipped.PreviewChoiceStats(participant, followup.choices[0]);
            Check(skipped.Choose(0) && participant.stats.SequenceEqual(forecast) && skipped.ConfirmChoiceResult(),
                "the recovered follow-up applies the real chosen effect after restoring the session");
            var closure = participant.history.Single(entry => entry.card == followupId);
            Check(participant.boardComplete && participant.positionRolls == earlierRolls + 1 && participant.position == 31 &&
                closure.index == 0 && closure.cause.Contains(participant.history.Single(entry => entry.card == "PX01").choice),
                "the fallback finishes exactly once on the existing move and records its true cause");
        }

        var legacy = NewGame();
        legacy.s.coordinatedFinale = false;
        RollFrom(legacy, 16, 1);
        Check(legacy.s.card == "G117", "archived board rules keep their ordinary event");
        Debug.Log("IF LIFE PROJECT ROUTE CHECKS PASSED: both paths, exact effects and distance, ordinary and retirement follow-ups, snapshot, warning priority, no duplicate choices.");
    }
}
