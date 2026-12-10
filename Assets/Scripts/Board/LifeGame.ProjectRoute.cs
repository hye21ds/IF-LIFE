using System.Linq;

namespace IFLife {
public partial class LifeGame {
    public const string ProjectRouteCard = "PX01";
    const string StableProjectCard = "PX02";
    const string NewProjectCard = "PX03";

    static History ProjectEntry(Player player) =>
        player.history.LastOrDefault(entry => entry != null && entry.card == ProjectRouteCard);

    static string ProjectFollowup(History entry) =>
        entry?.index == 0 ? StableProjectCard : entry?.index == 1 ? NewProjectCard : "";

    static bool HasProjectStory(Player player, string cardId) =>
        player.pendingPositionStories.Contains(cardId) ||
        player.history.Any(entry => entry != null && entry.card == cardId);

    string ProjectLandingStory(Player player, string landingCard) {
        if (!UsesCoordinatedFinale || !s.positionProgress ||
            player.position >= BoardLayout.Count - 1 || BoardLayout.IsWarning(player.position) ||
            landingCard != BoardLayout.CardId(player.position)) return landingCard;

        int stage = BoardLayout.StageAt(player.position);
        if (stage == 3 && !HasProjectStory(player, ProjectRouteCard)) return ProjectRouteCard;
        if (stage < 4) return landingCard;

        string followup = ProjectFollowup(ProjectEntry(player));
        return followup.Length > 0 && !HasProjectStory(player, followup) ? followup : landingCard;
    }

    void QueueFinalProjectStory(Player player) {
        if (!UsesCoordinatedFinale || !HasReachedBoardEnd(player)) return;
        string followup = ProjectFollowup(ProjectEntry(player));
        if (followup.Length > 0 && !HasProjectStory(player, followup))
            player.pendingPositionStories.Add(followup);
    }

    public static bool IsProjectStory(string cardId) =>
        cardId == ProjectRouteCard || cardId == StableProjectCard || cardId == NewProjectCard;

    public static string ProjectStoryContext(Player player, Card card) {
        if (card?.cause != ProjectRouteCard) return "";
        var earlier = ProjectEntry(player);
        return ProjectFollowup(earlier) == card.id ? "자립 단계의 선택 · " + earlier.choice : "";
    }

    public string ProjectChoiceHint(Card card, int index) {
        if (card?.id != ProjectRouteCard || index < 0 || index > 1) return "";
        var followup = content.Get(index == 0 ? StableProjectCard : NewProjectCard);
        return "후속 기본 효과 · " + string.Join("\n또는 ", followup.choices.Select(choice => Effect(choice)));
    }
}
}
