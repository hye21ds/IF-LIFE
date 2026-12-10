using System;
using System.Linq;
using IFLife;

static class RematchTests
{
    static void Require(bool condition, string reason)
    {
        if (!condition) throw new Exception("Rematch: " + reason);
    }

    public static void Run(Catalog catalog)
    {
        double now = 0;
        var room = new RoomAuthority(catalog, "test-content", () => now, "방장", 2, 7, 3);
        var roomId = room.RoomId;
        Require(room.MatchId == roomId && room.Snapshot().matchId == roomId, "first match keeps the original record ID");
        Require(!Send(room, "host", "rematch"), "rematch unavailable before the first ending");
        Join(room, "stay", "참가자", 1, 2);
        Join(room, "leave", "나갈 사람", 0, 1);
        foreach (var player in room.Game.State.players) Require(Send(room, player.id, "ready"), "ready accepted");
        Require(Send(room, "host", "start"), "first match starts");
        Require(!Send(room, "host", "rematch"), "host cannot interrupt a running match");
        Require(Send(room, "stay", "chat", text: "다시 할까요?"), "chat added");
        room.Disconnected("leave");
        for (int i = 0; i < 150 && !room.Game.State.finished; ++i)
        {
            now += 21;
            room.Tick();
        }
        var completed = room.Snapshot();
        Require(completed.state.finished && completed.state.players.Count == 3, "finished record retains the disconnected player");
        Require(Send(room, "stay", "emote", text: "축하") && room.Snapshot().emotes.Length == 1, "previous match has an active emote");
        Require(!Send(room, "stay", "rematch") && room.MatchId == roomId, "only the host may reset the finished match");
        Require(Send(room, "host", "rematch"), "host can prepare rematch after ending");

        var lobby = room.Snapshot();
        Require(lobby.roomId == roomId && lobby.matchId == room.MatchId && lobby.matchId != completed.matchId, "room stable and new record ID assigned");
        Require(Guid.TryParseExact(lobby.matchId, "N", out _), "new match ID usable in result filenames");
        Require(!lobby.state.started && !lobby.state.finished && lobby.state.stage == 1 && lobby.state.revision > completed.state.revision && lobby.secondsLeft == 0, "fresh lobby with a higher revision and no timer");
        Require(lobby.state.players.Select(p => p.id).SequenceEqual(new[] { "host", "stay" }), "connected players retain their order and peer IDs");
        Require(lobby.state.players[0].name == "방장" && lobby.state.players[0].goal == 2 && lobby.state.players[0].avatar == 3, "host identity and selections retained");
        Require(lobby.state.players[1].name == "참가자" && lobby.state.players[1].goal == 1 && lobby.state.players[1].avatar == 2, "peer identity and selections retained");
        Require(lobby.state.players.All(p => p.connected && !p.ready && p.money == 50 && p.route == -1 && p.items.Count == 0 && p.history.Count == 0), "players return to starting state and need to ready again");
        Require(lobby.chat.Length == 1 && lobby.chat[0].text == "다시 할까요?" && lobby.emotes.Length == 0, "room chat survives and previous emotes are cleared");
        Require(completed.state.finished && completed.state.players.Count == 3, "previous completion snapshot remains saveable");
        Require(Send(room, "stay", "emote", text: "응원"), "existing peer remains connected and can react");
        Require(!Send(room, "leave", "ready") && !Send(room, "host", "start"), "departed peer rejected and readiness still required");

        RoomMessage welcome = null;
        room.Reply = (id, message) => { if (id == "new" && message.kind == "welcome") welcome = message; };
        Join(room, "new", "새 참가자", 0, 0);
        Require(welcome != null && welcome.roomId == roomId && welcome.matchId == lobby.matchId, "new player receives current room and match IDs in the freed slot");
        foreach (var player in room.Game.State.players) Require(Send(room, player.id, "ready"), "ready for second game");
        Require(Send(room, "host", "start") && room.Snapshot().secondsLeft == 20, "second game starts with a fresh turn timer");
        Require(!Send(room, "host", "choose", completed.state.revision), "first match's gameplay revision is rejected");
        Require(Send(room, "host", "choose", room.Game.State.revision, room.Game.State.card.defaultChoice), "second match remains playable");
        Console.WriteLine("PASS: host-only rematch preserves connections and chat, resets game state, and keeps distinct result IDs.");
    }

    static void Join(RoomAuthority room, string peer, string name, int goal, int avatar)
    {
        room.Connected(peer);
        var joined = room.Handle(peer, new RoomMessage {
            kind = "join", roomId = room.RoomId, protocol = RoomAuthority.Protocol, contentVersion = "test-content",
            name = name, goal = goal, avatar = avatar
        });
        Require(joined, "peer registered");
    }

    static bool Send(RoomAuthority room, string peer, string kind, int revision = 0, int choice = 0, string text = "")
    {
        return room.Handle(peer, new RoomMessage {
            kind = kind, roomId = room.RoomId, protocol = RoomAuthority.Protocol,
            revision = revision, choice = choice, text = text
        });
    }
}
