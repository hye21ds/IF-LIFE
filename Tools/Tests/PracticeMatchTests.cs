using System;
using System.Linq;
using IFLife;

static class PracticeMatchTests
{
    public static void Run(Catalog catalog)
    {
        double now = 0;
        var practice = new PracticeMatch(catalog, "test", () => now, "사람", goal: 0, seed: 4, avatar: 3);
        var state = practice.Room.Game.State;
        var bot = state.players.Single(p => p.id == PracticeMatch.BotId);
        Check(state.started && state.players.Count == 2 && state.players.All(p => p.ready), "room starts ready");
        Check(bot.name == "연습 상대" && bot.avatar == 0, "bot has its own identity and avatar");
        Check(practice.Room.Snapshot().secondsLeft == 20, "human gets the usual action timer");
        Check(Send(practice, "choose", state.card.defaultChoice), "human opens play");
        practice.Tick();
        now = 0.6;
        practice.Tick();
        Check(bot.history.Count == 0, "bot pauses before acting");
        now = 0.7;
        practice.Tick();
        Check(bot.history.Count == 1, "bot makes one choice after pausing");

        bool enteredFirstCommunity = false, enteredLastCommunity = false;
        for (int step = 0; step < 200 && !state.finished; step++)
        {
            if (state.community && state.stage == 1 && !enteredFirstCommunity)
            {
                bot.money = 100;
                enteredFirstCommunity = true;
            }
            if (state.community && state.stage == 5 && !enteredLastCommunity)
            {
                bot.money = 0;
                enteredLastCommunity = true;
            }
            if (state.rewardOwner == "host")
                Check(Send(practice, "replaceItem", -1), "human can decline a reward");
            else if (state.rewardOwner.Length == 0 && state.community && state.votes[0] < 0)
                Check(Send(practice, "vote", 1), "human can decline a community event");
            else if (state.rewardOwner.Length == 0 && !state.community && state.turn == 0)
                Check(Send(practice, "choose", state.card.defaultChoice), "human can choose");

            now += 0.7;
            practice.Tick();
        }
        Check(state.finished && state.players.All(p => p.history.Count == 15), "both players reach an ending");
        Check(bot.history.Contains("C01:0") && bot.history.Contains("C03:1"), "bot votes based on available money");
        Check(bot.route == 1, "bot chooses its preferred affordable route");
        Check(state.players.All(p => !string.IsNullOrEmpty(p.ending)), "both players receive endings");
        int revision = state.revision;
        now += 20;
        practice.Tick();
        Check(state.revision == revision, "the finished game remains stable");
        Console.WriteLine("PASS: a local practice match starts, delays the bot, handles community choices and reaches an ending.");
    }

    static bool Send(PracticeMatch practice, string kind, int choice)
    {
        return practice.Room.Handle("host", new RoomMessage {
            kind = kind, choice = choice, revision = practice.Room.Game.State.revision
        });
    }

    static void Check(bool condition, string description)
    {
        if (!condition)
            throw new Exception("Practice match: " + description);
    }
}
