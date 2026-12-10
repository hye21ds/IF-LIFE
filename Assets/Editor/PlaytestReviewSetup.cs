using System;
using System.IO;
using System.Linq;
using IFLife;
using UnityEngine;

public static class PlaytestReviewSetup
{
    public static void Build()
    {
        PositionProgressSetup.Tests();
        PlaytestRewardSetup.Tests();
        PlaytestLanSetup.Tests();
        NegativeEventSetup.Tests();
        CharacterSetup.Tests();
        PresentationAndRecordTests();
        CheckAuthRetry();
        CareerReachabilitySetup.Tests(true);
        BoardStageIndicatorSetup.Build();
    }

    static void CheckAuthRetry()
    {
        foreach (int status in new[] { 0, 408, 429, 502, 503 })
            Require(OnlineAuthClient.CanRetryRefresh(new AuthResult { status = status }), "Temporary refresh error logged out the game.");
        foreach (int status in new[] { 400, 401, 403 })
            Require(!OnlineAuthClient.CanRetryRefresh(new AuthResult { status = status }), "Rejected credentials marked retryable.");
        var auth = new OnlineAuthClient(new AuthConfig());
        Require(auth.AcceptSession("{\"access_token\":\"local-test-only\",\"expires_in\":60,\"user\":{\"id\":\"test\"}}"), "Synthetic session failed to load.");
        System.Threading.Thread.Sleep(20);
        Require(auth.NeedsRefresh, "Synthetic session did not reach its refresh window.");
        auth.DelayRefresh(15);
        Require(auth.SignedIn && !auth.NeedsRefresh, "Refresh delay invalidated the session or ignored backoff.");
        Debug.Log("PLAYTEST AUTH RETRY PASSED: temporary errors preserve the session and defer retries.");
    }

    static void PresentationAndRecordTests()
    {
        CheckPawnSlots();
        var content = JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        foreach (int count in new[] { 2, 4 })
        {
            var preview = new LifeGame(content);
            for (int i = 0; i < count; i++)
            {
                preview.Add("미리보기 " + i, i, 0);
                preview.s.players[i].ready = true;
            }
            Require(preview.StartPositionGame(), "Preview did not start.");
            IFLifeApp.CompletePreviewMatch(preview);
            Require(preview.s.phase == "ending" && preview.s.players.All(p => p.finalReview && p.history.Count > 0),
                "Ending preview did not reach final results.");
        }
        CheckRecords(content);
        Debug.Log("PLAYTEST PRESENTATION/RECORDS PASSED: 32 tiles with four pawn slots, two/four-player ending previews, two saves, chat privacy, damaged record isolation.");
    }

    static void CheckPawnSlots()
    {
        var views = new[] { new Rect(19, 145, 1104, 562), new Rect(12, 16, 1576, 868) };
        foreach (Rect area in views)
        for (int tile = 0; tile < BoardLayout.Count; tile++)
        for (int count = 2; count <= 4; count++)
        {
            var center = IFLifeApp.BoardScreenPoint(tile, area);
            var hits = new Rect[count];
            for (int slot = 0; slot < count; slot++)
            {
                var foot = IFLifeApp.BoardPawnSlot(center, area, count, slot);
                Require(foot.x - 47 >= area.xMin && foot.x + 47 <= area.xMax &&
                    foot.y - 16 >= area.yMin && foot.y + 16 <= area.yMax, "Pawn left board at tile " + tile);
                hits[slot] = new Rect(foot.x - 18, foot.y - 16, 36, 32);
                for (int previous = 0; previous < slot; previous++)
                    Require(!hits[slot].Overlaps(hits[previous]), "Two pawns share one click target at tile " + tile);
            }
        }
    }

    static void CheckRecords(Content content)
    {
        string folder = Path.Combine(Path.GetTempPath(), "if-life-record-playtest-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            var game = new LifeGame(content);
            game.Add("정상 플레이어", 0, 0);
            game.Add("다른 플레이어", 1, 1);
            foreach (var player in game.s.players)
            {
                player.route = "취업";
                player.careerId = "JOB01";
                player.stats = new[] { 20, 20, 20, 20, 20 };
                player.finalReview = true;
                player.finalEndingId = game.ResolveCareerEnding(player).id;
            }
            game.s.phase = "ending";
            game.s.chat.Add("전송한 대화");
            game.RecordConversation("chat", game.s.players[0], "전송한 대화");
            game.RecordConversation("record", game.s.players[0], "선택 기록");
            string a = IFLifeApp.WriteCompletedRecord(folder, game.s);
            string b = IFLifeApp.WriteCompletedRecord(folder, game.s);
            Require(a != b && File.Exists(a) && File.Exists(b), "Record writes reused a filename.");
            Require(Directory.GetFiles(folder, "*.tmp").Length == 0, "Temporary record was left behind.");
            var saved = JsonUtility.FromJson<Session>(File.ReadAllText(a));
            Require(saved.chat.Count == 0 && saved.conversation.Count == 1 && saved.conversation[0].kind == "record",
                "Private chat appeared in the result or the choice log was lost.");
            Require(game.s.chat.Count == 1 && game.s.conversation.Count == 2, "Live chat changed while saving.");
            File.WriteAllText(Path.Combine(folder, "99999999-000000.json"), "{");
            string summary = IFLifeApp.CompletedRecordSummary(folder, game);
            Require(summary.Contains("정상 플레이어") && summary.Contains("건너뛰었습니다"),
                "A damaged result hid valid results.");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                Directory.Delete(folder);
            }
        }
    }

    static void Require(bool condition, string problem)
    {
        if (!condition) throw new Exception("PLAYTEST: " + problem);
    }
}
