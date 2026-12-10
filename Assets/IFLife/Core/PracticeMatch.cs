using System;

namespace IFLife
{
    /// <summary>Runs the same room rules with a local opponent and no transport.</summary>
    public sealed class PracticeMatch
    {
        public const string BotId = "practice-bot";
        const double ThinkSeconds = 0.65;

        readonly Func<double> clock;
        readonly int preferredRoute;
        int scheduledRevision = -1;
        double actAt;

        public RoomAuthority Room { get; }

        public PracticeMatch(Catalog catalog, string version, Func<double> clock, string name, int goal, int seed, int avatar)
        {
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            preferredRoute = Math.Abs(seed % 3);
            Room = new RoomAuthority(catalog, version, clock, name, goal, seed, avatar);
            Room.Connected(BotId);
            if (!Room.Handle(BotId, new RoomMessage {
                kind = "join", name = "연습 상대", goal = preferredRoute, avatar = (avatar + 1) % AvatarCatalog.Count,
                protocol = RoomAuthority.Protocol, roomId = Room.RoomId, contentVersion = version
            }) || !Send("host", "ready") || !Send(BotId, "ready") || !Send("host", "start"))
                throw new InvalidOperationException("연습 게임을 시작하지 못했습니다.");
        }

        public void Tick()
        {
            Room.Tick();
            var state = Room.Game.State;
            if (!state.started || state.finished)
                return;

            int botIndex = state.players.FindIndex(player => player.id == BotId && player.connected);
            if (botIndex < 0 || !TryPickAction(state, botIndex, out string kind, out int choice))
            {
                scheduledRevision = -1;
                return;
            }

            double now = clock();
            if (scheduledRevision != state.revision)
            {
                scheduledRevision = state.revision;
                actAt = now + ThinkSeconds;
                return;
            }
            if (now < actAt)
                return;

            scheduledRevision = -1;
            if (Send(BotId, kind, choice))
                Room.Tick();
        }

        bool TryPickAction(GameState state, int index, out string kind, out int choice)
        {
            kind = null;
            choice = 0;
            var bot = state.players[index];
            if (state.rewardOwner.Length != 0)
            {
                if (state.rewardOwner != BotId)
                    return false;
                kind = "replaceItem";
                choice = -1;
            }
            else if (state.community)
            {
                if (state.votes[index] >= 0)
                    return false;
                kind = "vote";
                choice = CanAfford(bot, state.card, 0) ? 0 : 1;
            }
            else
            {
                if (state.turn != index)
                    return false;
                kind = "choose";
                choice = state.card.id == "B02" && CanAfford(bot, state.card, preferredRoute)
                    ? preferredRoute : state.card.defaultChoice;
            }
            return true;
        }

        static bool CanAfford(Player player, Card card, int index)
        {
            return index < card.choices.Length && player.money + card.choices[index].money >= 0;
        }

        bool Send(string player, string kind, int choice = 0)
        {
            return Room.Handle(player, new RoomMessage {
                kind = kind, choice = choice, revision = Room.Game.State.revision,
                protocol = RoomAuthority.Protocol, roomId = Room.RoomId
            });
        }
    }
}
