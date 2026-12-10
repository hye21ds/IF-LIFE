using System;
using System.Linq;
using IFLife;
using UnityEngine;

public static class PlaytestRewardSetup
{
    public static void Tests()
    {
        var content = JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        CheckLandingReward(content);
        CheckQueuedReward(content);
        CheckInvalidSlots(content);
        CheckRewardTimeout(content);
        Debug.Log("IF LIFE PLAYTEST REWARD PASSED: duplicate names, snapshot, pending choice, reward queue, invalid slots, and separate result and bag deadlines");
    }

    static LifeGame WithFullBags(Content content)
    {
        var game = new LifeGame(content);
        game.Add("같은 이름", 0, 0);
        game.Add("같은 이름", 1, 0);
        game.s.players[0].items.Clear();
        game.s.players[0].items.AddRange(new[] { 1, 2, 3 });
        game.s.players[1].items.Clear();
        game.s.players[1].items.AddRange(new[] { 0, 4, 5 });
        return game;
    }

    static LifeGame WithPendingChoiceReward(Content content)
    {
        var game = WithFullBags(content);
        game.s.positionProgress = true;
        game.s.turn = 1;
        game.s.stage = 1;
        game.s.phase = "choice";
        game.s.card = "B02";
        Require(game.Choose(0) && game.pendingItem >= 0 && game.s.phase == "result",
            "The position-mode choice must open a full-bag reward.");
        return game;
    }

    static void CheckLandingReward(Content content)
    {
        var game = WithPendingChoiceReward(content);
        game.s = JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
        int reward = game.pendingItem;
        game.Next();
        Require(game.pendingItem == reward && game.s.turn == 1, "A pending reward must hold the recipient's turn.");

        Require(game.ConfirmChoiceResult() && game.s.remaining == 20, "Confirming must open the full bag window.");
        game.ResolveReward(1);
        Require(game.s.players[0].items.SequenceEqual(new[] { 1, 2, 3 }),
            "The first player's bag must survive the second player's replacement.");
        Require(game.s.players[1].items.SequenceEqual(new[] { 0, 5, reward }) &&
            game.pendingItem < 0 && game.s.pendingPlayer.Length == 0,
            "The serialized current turn must receive and clear the reward.");
        Require(game.s.phase == "roll", "Submitting the bag decision must advance without another result screen.");
        game.ResolveReward(0);
        Require(game.s.players[1].items.SequenceEqual(new[] { 0, 5, reward }),
            "A resolved reward must only be consumed once.");
    }

    static void CheckInvalidSlots(Content content)
    {
        var game = WithPendingChoiceReward(content);
        int reward = game.pendingItem;
        game.ResolveReward(-2);
        game.ResolveReward(3);
        Require(game.pendingItem == reward && game.s.players[1].items.SequenceEqual(new[] { 0, 4, 5 }),
            "Invalid slots must leave the pending reward intact.");
    }

    static void CheckQueuedReward(Content content)
    {
        var game = WithFullBags(content);
        game.s.phase = "result";
        game.s.stage = 1;
        game.s.round = 1;
        game.s.turn = 1;
        game.Next();
        Require(game.s.phase == "reward" && game.s.turn == 0, "The stage queue must prompt its first recipient.");
        game.ResolveReward(-1);
        Require(game.s.phase == "reward" && game.s.turn == 1, "Declining must open the next player's reward.");

        int reward = game.pendingItem;
        game.ResolveReward(0);
        Require(game.s.players[0].items.SequenceEqual(new[] { 1, 2, 3 }) &&
            game.s.players[1].items.SequenceEqual(new[] { 4, 5, reward }),
            "Queued rewards must use their own turn even when names match.");
        Require(game.pendingItem < 0 && game.s.stage == 2, "Completing the queue must finish the stage.");
    }

    static void CheckRewardTimeout(Content content)
    {
        var game = WithPendingChoiceReward(content);
        game.s.running = true;
        game.s.remaining = .05f;
        game.Tick(.1f);
        Require(!game.s.choiceResultPending && game.pendingItem >= 0 && game.s.remaining == 20,
            "The result timeout must show a full 20-second opportunity to accept the reward.");
        game.Tick(20);
        Require(game.pendingItem < 0 && game.s.players[0].items.SequenceEqual(new[] { 1, 2, 3 }) &&
            game.s.players[1].items.SequenceEqual(new[] { 0, 4, 5 }),
            "Reward timeout must decline without replacing either player's items.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
