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
        CoordinatedFinaleSetup.Run();
        FestivalCoordinationSetup.Run();
        NeighborhoodWalkSetup.Tests();
        ProjectRouteSetup.Tests();
        DicePresentationSetup.Tests();
        PositionProgressSetup.Tests();
        PlaytestRewardSetup.Tests();
        PlaytestLanSetup.Tests();
        PlaytestOnlineSetup.Tests();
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
        CheckDevelopmentPreview(content);
        CheckEndingCeremony(content);
        Debug.Log("PLAYTEST PRESENTATION/RECORDS PASSED: pawn markers, ending previews, record privacy and isolation, in-progress leave confirmation.");
    }

    static void CheckEndingCeremony(Content content)
    {
        var game=new LifeGame(content);
        foreach(string name in new[]{"빠른 성장","첫 번째 우승","순위 없음","두 번째 우승"}){
            game.Add(name,0,0);
            game.s.players.Last().ready=true;
        }
        Require(game.StartPositionGame(),"The ceremony test must start a new ranked match.");
        game.s.phase="ending";
        game.s.players[0].goalFinishStats=new[]{28,10,10,10,10};
        game.s.players[1].goalFinishStats=new[]{51,10,10,10,10};
        game.s.players[3].goalFinishStats=new[]{51,10,10,10,10};
        game.s.players[0].growthFinishRound=4;
        game.s.players[0].growthFinishStep=1;
        Require(IFLifeApp.EndingCeremonyOrder(game).SequenceEqual(new[]{1,3,0,2})&&
            game.s.players.Count(game.RaceWinner)==2,"The ceremony must preserve tied goal ranks ahead of the first growth milestone.");
        game.s.players[3].goalFinishStats[0]=52;
        Require(IFLifeApp.EndingCeremonyOrder(game).SequenceEqual(new[]{3,1,0,2})&&
            game.s.players.Count(game.RaceWinner)==1,"The ceremony places the higher stretch score first after matching base goals.");
        game.s.freeStageNavigation=true;
        Require(IFLifeApp.EndingCeremonyOrder(game).SequenceEqual(new[]{0,1,2,3})&&
            !game.s.players.Any(game.RaceWinner),"Practice results must show without a competitive winner.");
        var art=Resources.Load<Texture2D>("Endings/finish-plaza");
        Require(art!=null&&Mathf.Abs(art.width/(float)art.height-16f/9)<.025f,"Missing wide finish plaza artwork.");
        Debug.Log("IF LIFE FINISH CEREMONY CHECKS PASSED: tied winners, stable order, practice and scene artwork.");
    }

    static void CheckDevelopmentPreview(Content content)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var root=new GameObject("Development preview check");
        root.SetActive(false);
        try
        {
            var app=root.AddComponent<IFLifeApp>();
            var model=new LifeGame(content);
            model.Add("H",0,0);
            model.Add("G",1,1);
            foreach(var player in model.s.players)player.ready=true;
            Require(model.StartPositionGame(),"Developer preview test could not start.");
            var type=typeof(IFLifeApp);
            type.GetField("game",flags).SetValue(app,model);
            type.GetField("started",flags).SetValue(app,true);
            var open=type.GetMethod("OpenDevelopmentEnding",flags);
            var step=type.GetMethod("AdvanceDevelopmentScene",flags);
            var restore=type.GetMethod("RestoreDevelopmentMatch",flags);
            type.GetField("network",flags).SetValue(app,true);
            Require(!(bool)open.Invoke(app,new object[]{true})&&!(bool)step.Invoke(app,null)&&app.Game==model,
                "Developer actions must not replace a network match.");
            type.GetField("network",flags).SetValue(app,false);
            Require((bool)step.Invoke(app,null)&&app.Game.s.phase=="result"&&model.s.phase=="choice",
                "A single developer step must open the choice result and preserve the original match.");
            Require((bool)step.Invoke(app,null)&&app.Game.s.phase=="roll"&&app.Game.s.turn==0,
                "The next developer step must confirm the result and keep the player's turn.");
            app.Game.s.phase="rolling";
            Require((bool)step.Invoke(app,null)&&app.Game.Current.position==3&&app.Game.s.boardMoveSerial==0,
                "Developer stepping must finish a roll without waiting for animation.");
            Require((bool)open.Invoke(app,new object[]{false})&&app.Game.s.phase=="ending"&&
                app.Game.s.players.All(p=>p.boardComplete&&p.finalReview),
                "Fast-forwarding the current match must use the normal ending rules.");
            Require(!(bool)type.GetProperty("CanSaveCompletedMatch",flags).GetValue(app),
                "A developer ending must not write a completed record.");
            restore.Invoke(app,null);
            Require(app.Game==model&&model.s.phase=="choice"&&model.s.card=="B01"&&model.Current.history.Count==0,
                "Restoring the original match must preserve its choices and player turn.");
            Require((bool)open.Invoke(app,new object[]{true})&&app.Game.s.players.Count==2&&
                app.Game.s.players.Select(p=>p.careerId).Distinct().Count()==2&&
                app.Game.s.players.All(p=>LifeGame.SharedEndingMemory(p)!=null),
                "The developer sample must show a real joint activity and different careers.");
            Debug.Log("IF LIFE DEVELOPMENT TOOLS PASSED: two-player sample, one step, interrupted roll, fast-forward, restore, no saved record, LAN isolation.");
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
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
                player.goal = 0;
                player.stats = new[] { 20, 20, 20, 20, 20 };
                player.goalFinishStats = (int[])player.stats.Clone();
                player.finalReview = true;
                player.finalEndingId = game.ResolveCareerEnding(player).id;
            }
            game.s.phase = "ending";
            game.s.coordinatedFinale = true;
            game.s.systemVersion = LifeGame.CityLifeSessionVersion;
            game.s.goalRanking = true;
            string oldEndingTitle = game.GetEnding(game.s.players[0]).title;
            File.WriteAllText(Path.Combine(folder, "20200101-000000.json"), JsonUtility.ToJson(game.s));
            game.s.matchId = Guid.NewGuid().ToString("N");
            game.s.epiloguePendingMask = 3;
            game.s.chat.Add("전송한 대화");
            game.RecordConversation("chat", game.s.players[0], "전송한 대화");
            game.RecordConversation("record", game.s.players[0], "선택 기록");
            string staleState = JsonUtility.ToJson(game.s);
            string file = IFLifeApp.WriteCompletedRecord(folder, game);
            var pending = JsonUtility.FromJson<Session>(File.ReadAllText(file));
            Require(pending.completedRecord.pendingEpilogueMask == 3, "Early archive lost its pending-epilogue marker.");
            Require(game.SubmitEpilogue(0, 0) && game.SubmitEpilogue(1, -1), "Could not settle archive test epilogues.");
            var chosen = game.ChosenPersonalEndingScene(game.s.players[0]);
            Require(IFLifeApp.WriteCompletedRecord(folder, game) == file, "Settling epilogues created a second record.");
            string frozenRecord = File.ReadAllText(file);
            Require(IFLifeApp.WriteCompletedRecord(folder, game) == file, "Resaving the same match changed its path.");
            var stale = new LifeGame(content) { s = JsonUtility.FromJson<Session>(staleState) };
            Require(IFLifeApp.WriteCompletedRecord(folder, stale) == file && File.ReadAllText(file) == frozenRecord,
                "A stale snapshot replaced the settled archive.");
            Require(Directory.GetFiles(folder, "*.json").Length == 2, "The same match was recorded twice.");
            Require(Directory.GetFiles(folder, "*.tmp").Length == 0, "Temporary record was left behind.");
            var saved = JsonUtility.FromJson<Session>(frozenRecord);
            var result = saved.completedRecord.players[0];
            Require(saved.completedRecord.version == 1 && saved.completedRecord.pendingEpilogueMask == 0 &&
                result.personalEnding && result.endingTitle == chosen.Title && result.endingLine == chosen.Line && result.endingTheme == chosen.Theme &&
                result.rank == 1 && result.tied && result.goalPercent == game.FinalGoalPercentText(game.s.players[0]),
                "The archive did not preserve the displayed ending or ranking.");
            Require(saved.chat.Count == 0 && saved.conversation.Count == 1 && saved.conversation[0].kind == "record",
                "Private chat appeared in the result or the choice log was lost.");
            Require(game.s.chat.Count == 1 && game.s.conversation.Count == 2, "Live chat changed while saving.");
            game.CareerOf(game.s.players[0]).name = "검증용 바뀐 직업";
            File.WriteAllText(Path.Combine(folder, "99999999-000000.json"), "{");
            string summary = IFLifeApp.CompletedRecordSummary(folder, game);
            Require(summary.Contains("정상 플레이어 · " + oldEndingTitle + " · " + chosen.Title) &&
                summary.Contains("정상 플레이어 · 검증용 바뀐 직업의 인생 기록") && summary.Contains("건너뛰었습니다"),
                "The summary lost an archived title, an older record, or the corrupt-file notice.");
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
