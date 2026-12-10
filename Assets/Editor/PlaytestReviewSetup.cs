using System;
using System.IO;
using System.Linq;
using System.Reflection;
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
        CheckLeaveConfirmation(content);
        Debug.Log("PLAYTEST PRESENTATION/RECORDS PASSED: pawn markers, ending previews, record privacy and isolation, in-progress leave confirmation.");
    }

    static void CheckLeaveConfirmation(Content content)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var root=new GameObject("Leave confirmation check");
        root.SetActive(false);
        try
        {
            var app=root.AddComponent<IFLifeApp>();
            var model=new LifeGame(content);
            model.Add("첫 참가자",0,0);
            model.Add("다음 참가자",1,1);
            foreach(var player in model.s.players)player.ready=true;
            Require(model.StartPositionGame(),"Leave test could not start.");
            typeof(IFLifeApp).GetField("game",flags).SetValue(app,model);
            typeof(IFLifeApp).GetField("started",flags).SetValue(app,true);
            var activeMatch=model.s;
            typeof(IFLifeApp).GetMethod("RequestReturnHome",flags).Invoke(app,null);
            Require((bool)typeof(IFLifeApp).GetField("leaveMatchOpen",flags).GetValue(app)&&model.s==activeMatch&&model.s.running,
                "Opening the main menu confirmation quit an active match.");
            typeof(IFLifeApp).GetMethod("CloseMatchOverlay",flags).Invoke(app,null);
            Require(!(bool)typeof(IFLifeApp).GetField("leaveMatchOpen",flags).GetValue(app)&&model.s==activeMatch,
                "Continuing from the confirmation lost the active match.");
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }

    static void CheckPawnSlots()
    {
        var views = new[] { new Rect(19, 145, 1104, 562), new Rect(19, 145, 1104, 724) };
        foreach (Rect area in views)
        for (int tile = 0; tile < BoardLayout.Count; tile++)
        {
            var center = IFLifeApp.BoardScreenPoint(tile, area);
            var marker = IFLifeApp.BoardStackMarker(center, area);
            Require(marker.xMin >= area.xMin && marker.xMax <= area.xMax &&
                marker.yMin >= area.yMin && marker.yMax <= area.yMax, "Stack marker left board at tile " + tile);
            Require(Mathf.Abs(marker.center.x - center.x) < marker.width,
                "Stack marker appeared over a different tile " + tile);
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
