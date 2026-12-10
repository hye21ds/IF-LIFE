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

    void CompletePendingProject(Player player) {
        if (!UsesCoordinatedFinale || !s.positionProgress) return;

        var earlier = ProjectEntry(player);
        string followup = ProjectFollowup(earlier);
        if (followup.Length == 0 || HasProjectStory(player, followup)) return;

        // A roll can skip the remaining ordinary landings. Close the story without adding a turn or score.
        var card = content.Get(followup);
        string resolution = followup == StableProjectCard
            ? "진행하던 일을 마치고 계약 내용을 정리했다"
            : "프로젝트를 마치고 동료들과 다음 만남을 약속했다";
        player.history.Add(new History {
            card = followup, title = card.title, choice = resolution,
            effect = "능력치 변화 없음", index = -1, cause = ProjectStoryContext(player, card)
        });
        Log(player.name + " · " + resolution);
    }

    public static string ProjectStoryContext(Player player, Card card) {
        if (card?.cause != ProjectRouteCard) return "";
        var earlier = ProjectEntry(player);
        return ProjectFollowup(earlier) == card.id ? "자립 단계의 선택 · " + earlier.choice : "";
    }

    public static string ProjectChoiceHint(Card card, int index) {
        if (card?.id != ProjectRouteCard) return "";
        if (index == 0) return "이후 계약을 다시 조율할 기회";
        if (index == 1) return "이후 동료와 일을 넓힐 기회";
        return "";
    }
}
}
