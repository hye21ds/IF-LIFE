using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace IFLife
{
    [RequireComponent(typeof(LifeSession))]
    public sealed class PrototypeUI : MonoBehaviour
    {
        const int RoomPort = 7777;
        static readonly string[] ItemNames = { "교재", "헬스", "취미", "모임 초대", "생활비", "비용 할인" };
        static readonly string[] Routes = { "취업", "창업", "대학원 진학" };
        static readonly string[] Goals = { "경제적 안정", "행복한 일상", "균형 있는 생활" };
        static readonly string[] Stages = { "대학생활", "진로 준비", "진로 첫걸음", "자립과 생활", "관계와 안정", "은퇴 이후" };
        static readonly string[] AvatarNames = { "파랑", "빨강", "보라", "초록" };
        static readonly string[] StatNames = { "돈", "지식", "건강", "행복", "인간관계" };
        static readonly Color Navy = new Color32(23, 39, 52, 255);
        static readonly Color Panel = new Color32(34, 51, 65, 255);
        static readonly Color Raised = new Color32(47, 66, 81, 255);
        static readonly Color Gold = new Color32(232, 189, 110, 255);
        static readonly Color Cream = new Color32(246, 239, 222, 255);
        static readonly Color Muted = new Color32(188, 202, 211, 255);
        static readonly Color[] TileColors = {
            new Color32(44, 72, 89, 255), new Color32(52, 70, 92, 255),
            new Color32(61, 65, 94, 255), new Color32(65, 77, 77, 255),
            new Color32(60, 82, 67, 255), new Color32(80, 72, 61, 255)
        };

        LifeSession session;
        Action pendingAction;
        string playerName = "Player", address = "127.0.0.1", chat = "", error = "", inspectedId = "";
        string displayedMatch, previousActivity;
        IReadOnlyList<System.Net.IPAddress> hostAddresses = Array.Empty<System.Net.IPAddress>();
        string copiedCode = "";
        int goal, avatar, displayedStage, activityStage;
        float growthEnds, activityEnds;
        Vector2 scroll;
        Font font;
        GUIStyle label, title, detail, centered, centeredGold, choiceButton;
        bool showRecords;
        string selectedRecordId;
        int recordPlayer;
        List<MatchRecord> records = new List<MatchRecord>();

        void Awake()
        {
            session = GetComponent<LifeSession>();
            font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 16);
        }

        void Update()
        {
            var state = session.View;
            string matchId = session.Snapshot?.matchId;
            if (matchId != displayedMatch)
            {
                inspectedId = "";
                scroll = Vector2.zero;
            }
            if (state == null || !state.started || matchId != displayedMatch)
            {
                displayedMatch = matchId;
                displayedStage = state == null ? 0 : state.stage;
                previousActivity = null;
                growthEnds = activityEnds = 0;
                return;
            }
            if (state.stage == displayedStage)
                return;

            float now = Time.unscaledTime;
            if (state.stage == displayedStage + 1)
            {
                growthEnds = now + 1f;
                if (displayedStage == 1 || displayedStage == 3 || displayedStage == 5)
                {
                    activityStage = displayedStage;
                    previousActivity = session.Content.Community(displayedStage).id;
                    activityEnds = now + 4f;
                }
            }
            displayedStage = state.stage;
        }

        void OnGUI()
        {
            EnsureStyles();
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Navy, 0f, 0f);
            float width = Mathf.Min(Screen.width - 24, 1120);
            if (width <= 0 || Screen.height <= 24)
                return;

            Font previousFont = GUI.skin.font;
            if (font != null)
                GUI.skin.font = font;
            GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f, 12, width, Screen.height - 24));
            scroll = GUILayout.BeginScrollView(scroll);
            try
            {
                DrawHeading("IF LIFE", session.Status);
                if (error.Length > 0)
                    GUILayout.Label(error, detail);
                if (session.LastError.Length > 0)
                    GUILayout.Label(session.LastError, detail);
                Draw(width - 20);
            }
            finally
            {
                GUI.enabled = true;
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                GUI.skin.font = previousFont;
            }
            // Apply input after drawing so this GUI pass keeps the same layout and snapshot.
            var action = pendingAction;
            pendingAction = null;
            action?.Invoke();
        }

        void EnsureStyles()
        {
            if (label != null)
                return;
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, wordWrap = true };
            label.normal.textColor = Cream;
            title = new GUIStyle(label) { fontSize = 25, fontStyle = FontStyle.Bold };
            title.normal.textColor = Gold;
            detail = new GUIStyle(label) { fontSize = 13 };
            detail.normal.textColor = Muted;
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip };
            centeredGold = new GUIStyle(centered) { fontStyle = FontStyle.Bold };
            centeredGold.normal.textColor = Gold;
            choiceButton = new GUIStyle(GUI.skin.button) { font = font, fontSize = 14, wordWrap = true };
        }

        void Draw(float width)
        {
            var state = session.View;
            if (state == null)
            {
                DrawLobby();
                return;
            }

            DrawProfiles(state, width);
            if (!state.started)
            {
                if (session.IsHost)
                    DrawInvite();
                GUILayout.Label("내 캐릭터", label);
                var local = state.players.Find(p => p.id == session.LocalId);
                if (local != null)
                {
                    int selected = DrawAvatarPicker(local.avatar);
                    if (selected != local.avatar && !session.ConnectionLost)
                        QueueCommand("avatar", selected);
                }
                int connected = state.players.Count(p => p.connected);
                int ready = state.players.Count(p => p.connected && p.ready);
                GUILayout.Label($"준비 {ready}/{connected}명", detail);
                GUI.enabled = !session.ConnectionLost && local != null && !local.ready;
                if (GUILayout.Button(local != null && local.ready ? "준비 완료됨" : "준비 완료"))
                    QueueCommand("ready");
                if (session.IsHost)
                {
                    GUI.enabled = connected >= 2 && ready == connected;
                    if (GUILayout.Button("게임 시작"))
                        QueueCommand("start");
                }
                GUI.enabled = true;
            }
            else if (state.finished)
            {
                DrawHeading("인생 회고", "은퇴 이후 · 참가자 카드를 눌러 남긴 선택을 펼쳐 보세요.");
                DrawLifeCard(state);
                GUILayout.Label(session.SavedPath.Length == 0 ? "결과 저장 대기 또는 실패" : "이 PC에 결과를 저장했습니다.", detail);
                if (session.SavedPath.Length == 0 && GUILayout.Button("결과 저장 다시 시도"))
                    session.RetrySave();
                if (session.IsPractice && GUILayout.Button("한 판 더 연습"))
                    pendingAction = BeginPractice;
                if (session.IsHost && !session.IsPractice && GUILayout.Button("같은 방에서 다시하기"))
                    QueueCommand("rematch");
                if (!session.IsHost && !session.ConnectionLost)
                    GUILayout.Label("방장이 다시하기를 누르면 같은 방의 대기실로 돌아갑니다.", detail);
            }
            else
            {
                DrawStage(state);
                var local = state.players.Find(p => p.id == session.LocalId);
                if (local != null)
                    DrawGoalProgress(local);
                bool sideBySide = width >= 900;
                if (sideBySide)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.BeginVertical(GUILayout.Width(width * 0.62f));
                }
                DrawBoard(state);
                DrawLifeCard(state);
                if (sideBySide)
                {
                    GUILayout.EndVertical();
                    GUILayout.Space(12);
                    GUILayout.BeginVertical();
                }
                DrawCurrentAction(state);
                if (sideBySide)
                {
                    GUILayout.EndVertical();
                    GUILayout.EndHorizontal();
                }
            }

            DrawSocial(state);
            if (GUILayout.Button(session.IsPractice ? "메뉴로 돌아가기" : "연결 종료"))
            {
                pendingAction = () =>
                {
                    session.Close();
                    inspectedId = "";
                };
            }
        }

        void DrawCurrentAction(GameState state)
        {
            if (state.community)
                DrawActivity(state.stage, "공동 활동 광장", state.players.Where((p, i) => state.votes[i] == 0));
            else if (Time.unscaledTime < activityEnds && previousActivity != null)
                DrawActivity(activityStage, session.Content.Community(activityStage).title + " · 모임 기록",
                    state.players.Where(p => p.history.Contains(previousActivity + ":0")));

            if (state.rewardOwner.Length > 0)
                DrawReward(state);
            else
                DrawChoices(state);
            DrawDecisionResults(state);
        }

        void DrawDecisionResults(GameState state)
        {
            if (state.latestDecisions == null || state.latestDecisions.Length == 0)
                return;

            var first = state.latestDecisions[0];
            GUILayout.Space(8);
            GUILayout.Label(first.community ? "공동 활동 결과" : "직전 선택 결과", title);
            GUILayout.Label(first.cardTitle, detail);
            foreach (var result in state.latestDecisions)
            {
                var player = state.players.Find(p => p.id == result.playerId);
                if (player == null)
                    continue;

                GUILayout.BeginHorizontal(GUI.skin.box);
                Rect portrait = GUILayoutUtility.GetRect(44, 44, GUILayout.Width(44));
                CharacterArt.Draw(portrait, CharacterArt.Portrait(player.avatar, result.stage));
                GUILayout.BeginVertical();
                string automatic = result.automatic ? "  ·  자동 선택" : "";
                GUILayout.Label(player.name + "  ·  " + result.choiceText + automatic, label);
                GUILayout.Label(FormatEffects(result), detail);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }

        static string FormatEffects(DecisionOutcome result)
        {
            int[] values = { result.money, result.knowledge, result.health, result.happiness, result.relations };
            var effects = new List<string>();
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] != 0)
                    effects.Add(StatNames[i] + (values[i] > 0 ? " +" : " ") + values[i]);
            }
            return effects.Count == 0 ? "능력치 변화 없음" : string.Join("  ·  ", effects);
        }

        void DrawHeading(string heading, string text)
        {
            GUILayout.Label(heading, title);
            GUILayout.Label(text, detail);
            GUILayout.Space(8);
        }

        void DrawGoalProgress(Player player)
        {
            string status = session.View.finished
                ? (LifeGame.GoalMet(player) ? "목표 달성" : "목표 미달성")
                : (LifeGame.GoalMet(player) ? "현재 기준 충족" : "진행 중");
            GUILayout.Label(Goals[player.goal] + "  ·  " + status, label);
            GUILayout.Label(LifeGoals.Progress(player), detail);
        }

        int DrawAvatarPicker(int selected)
        {
            const float gap = 6;
            Rect area = GUILayoutUtility.GetRect(0, 104, GUILayout.ExpandWidth(true));
            float width = (area.width - gap * 3) / 4;
            for (int i = 0; i < AvatarCatalog.Count; i++)
            {
                var rect = new Rect(area.x + i * (width + gap), area.y, width, area.height);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    selected = i;
                Fill(rect, selected == i ? Gold : Raised);
                Fill(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), Panel);
                float size = Mathf.Min(76, width - 6);
                if (size > 0)
                    CharacterArt.Draw(new Rect(rect.center.x - size * 0.5f, rect.y + 5, size, size), CharacterArt.Portrait(i, 1));
                GUI.Label(new Rect(rect.x, rect.yMax - 24, rect.width, 22), AvatarNames[i], selected == i ? centeredGold : centered);
            }
            return selected;
        }

        void DrawProfiles(GameState state, float width)
        {
            int columns = width < 640 ? 2 : 4;
            const float gap = 7;
            for (int first = 0; first < state.players.Count; first += columns)
            {
                Rect row = GUILayoutUtility.GetRect(0, 75, GUILayout.ExpandWidth(true));
                float cardWidth = (row.width - (columns - 1) * gap) / columns;
                for (int i = first; i < Mathf.Min(first + columns, state.players.Count); i++)
                {
                    var p = state.players[i];
                    var rect = new Rect(row.x + (i - first) * (cardWidth + gap), row.y, cardWidth, row.height);
                    bool current = state.started && !state.finished && !state.community && state.rewardOwner.Length == 0 && i == state.turn;
                    if (state.started && GUI.Button(rect, GUIContent.none, GUIStyle.none))
                        Inspect(p.id);
                    Fill(rect, current || inspectedId == p.id ? Raised : Panel);
                    if (current)
                        Fill(new Rect(rect.x, rect.y, 3, rect.height), Gold);
                    CharacterArt.Draw(new Rect(rect.x + 6, rect.y + 9, 51, 51), CharacterArt.Portrait(p.avatar, state.stage));
                    string status = state.finished ? p.ending : !p.connected ? "연결 끊김" : !state.started
                        ? (p.ready ? "준비 완료" : "준비 중") : (current ? "현재 차례" : Stages[state.stage - 1]);
                    GUI.Label(new Rect(rect.x + 58, rect.y + 9, rect.width - 60, 24),
                        "P" + (i + 1) + " " + p.name + (p.id == session.LocalId ? " (나)" : ""), label);
                    GUI.Label(new Rect(rect.x + 58, rect.y + 34, rect.width - 60, 36), status, detail);
                    CharacterArt.Draw(new Rect(rect.x + 5, rect.y + 4, 20, 20), PlayerReaction(p));
                    if (state.stage >= 3)
                        CharacterArt.Draw(new Rect(rect.x + 36, rect.y + 45, 20, 20), CharacterArt.Career(p.route));
                }
                GUILayout.Space(gap);
            }
        }

        void DrawStage(GameState state)
        {
            Rect area = GUILayoutUtility.GetRect(0, 63, GUILayout.ExpandWidth(true));
            Fill(area, Panel);
            float now = Time.unscaledTime;
            bool growing = now < growthEnds && state.stage > 1;
            string heading = growing ? Stages[state.stage - 2] + " → " + Stages[state.stage - 1] : Stages[state.stage - 1];
            GUI.Label(new Rect(area.x + 12, area.y + 4, area.width - 70, 32), heading, title);
            string phase = state.rewardOwner.Length > 0 ? "보상 정리" : state.community ? "공동 활동" : (state.round + 1) + "라운드";
            string dice = state.dice > 0 && !state.community ? "   주사위 " + state.dice : "";
            GUI.Label(new Rect(area.x + 12, area.y + 36, area.width - 70, 23),
                "S0" + state.stage + "   " + phase + dice + "   남은 시간 " + Mathf.CeilToInt(session.SecondsLeft) + "초", detail);
            var effect = growing ? CharacterArt.StageEffect : null;
            if (effect != null)
            {
                int frame = Mathf.Clamp(Mathf.FloorToInt((1f - (growthEnds - now)) * 8), 0, 7);
                GUI.DrawTextureWithTexCoords(new Rect(area.xMax - 65, area.y + 2, 58, 58), effect, new Rect(frame / 8f, 0, 1f / 8f, 1));
            }
            GUILayout.Space(8);
        }

        void DrawBoard(GameState state)
        {
            const int columns = 8, rows = LifeBoard.TileCount / columns;
            const float rowHeight = 81, gap = 3;
            DrawBoardProgress(state.stage);
            GUILayout.Label("1라운드 주사위 이동  ·  2라운드 체크포인트에서 주요 사건", detail);
            Rect board = GUILayoutUtility.GetRect(0, rows * rowHeight, GUILayout.ExpandWidth(true));
            float colWidth = board.width / columns;
            bool showLocation = !state.community && state.rewardOwner.Length == 0;
            int currentTile = showLocation ? state.players[state.turn].position : -1;
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    int tile = row * columns + (row % 2 == 0 ? col : columns - 1 - col);
                    int stage = LifeBoard.StageAt(tile);
                    var rect = new Rect(board.x + col * colWidth, board.y + row * rowHeight, colWidth - gap, rowHeight - gap);
                    Fill(rect, TileColors[stage - 1]);
                    string number = (tile + 1).ToString();
                    string marker = tile == 0 ? "출발"
                        : tile == LifeBoard.Checkpoint(stage) ? (tile == LifeBoard.TileCount - 1 ? "도착" : "체크")
                        : tile == LifeBoard.Start(stage) ? "S0" + stage : "";
                    if (tile == currentTile)
                        Fill(new Rect(rect.x, rect.y, rect.width, 2), Gold);
                    GUI.Label(new Rect(rect.x + 3, rect.y + 2, rect.width - 6, 20), number, detail);
                    if (marker.Length > 0 && rect.width >= 45)
                        GUI.Label(new Rect(rect.x + 26, rect.y + 2, rect.width - 27, 20), marker, centeredGold);
                    DrawTilePlayers(state, tile, rect);
                }
            }
            GUILayout.Space(10);
        }

        void DrawBoardProgress(int currentStage)
        {
            const float gap = 4;
            Rect row = GUILayoutUtility.GetRect(0, 32, GUILayout.ExpandWidth(true));
            float width = (row.width - gap * (LifeBoard.StageCount - 1)) / LifeBoard.StageCount;
            for (int stage = 1; stage <= LifeBoard.StageCount; stage++)
            {
                var rect = new Rect(row.x + (stage - 1) * (width + gap), row.y, width, row.height);
                bool current = stage == currentStage;
                Fill(rect, stage < currentStage ? Panel : TileColors[stage - 1]);
                if (current)
                    Fill(new Rect(rect.x, rect.yMax - 3, rect.width, 3), Gold);
                string text = width >= 80 ? Stages[stage - 1] : "S0" + stage;
                GUI.Label(rect, text, current ? centeredGold : centered);
            }
        }

        void DrawTilePlayers(GameState state, int tile, Rect rect)
        {
            int count = state.players.Count(p => p.position == tile);
            int slot = 0;
            for (int i = 0; i < state.players.Count; i++)
            {
                var p = state.players[i];
                if (p.position != tile)
                    continue;

                float slotWidth = rect.width / count;
                float width = Mathf.Min(60f, slotWidth * 1.2f);
                var feet = new Vector2(rect.x + (slot + 0.5f) * slotWidth, rect.yMax - 17);
                var body = CharacterArt.BoardRect(feet, width);
                var hit = new Rect(rect.x + slot * slotWidth, rect.y + 15, slotWidth, rect.height - 15);
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
                    Inspect(p.id);
                bool current = !state.community && state.rewardOwner.Length == 0 && i == state.turn;
                if (current || inspectedId == p.id)
                    Fill(new Rect(hit.x + 1, rect.yMax - 3, Mathf.Max(0, hit.width - 2), 2), Gold);
                CharacterArt.Draw(new Rect(feet.x - width * 0.43f, feet.y - width * 0.18f, width * 0.86f, width * 0.35f), CharacterArt.Shadow);
                CharacterArt.Draw(body, CharacterArt.Board(p.avatar, state.stage));
                GUI.Label(new Rect(hit.x, rect.yMax - 18, hit.width, 18), "P" + (i + 1), current ? centeredGold : centered);
                float iconX = Mathf.Min(hit.xMax - 19, feet.x + width * 0.2f);
                float iconY = Mathf.Max(rect.y + 2, feet.y - width * 0.92f);
                var reaction = PlayerReaction(p);
                CharacterArt.Draw(new Rect(iconX, iconY, 19, 19), reaction);
                if (state.stage >= 3)
                    CharacterArt.Draw(new Rect(iconX, iconY + (reaction == null ? 0 : 19), 19, 19), CharacterArt.Career(p.route));
                slot++;
            }
        }

        Texture2D PlayerReaction(Player player)
        {
            var emotes = session.Snapshot.emotes;
            var emote = emotes?.FirstOrDefault(e => e.playerId == player.id && e.secondsLeft > 0);
            return emote == null ? null : CharacterArt.Reaction(emote.text);
        }

        void Inspect(string id)
        {
            pendingAction = () => inspectedId = inspectedId == id ? "" : id;
        }

        void DrawLifeCard(GameState state)
        {
            var p = state.players.Find(player => player.id == inspectedId);
            if (p == null && state.finished && state.players.Count > 0)
                p = state.players[0];
            if (p == null)
                return;

            Rect card = GUILayoutUtility.GetRect(0, 102, GUILayout.ExpandWidth(true));
            Fill(card, Panel);
            CharacterArt.Draw(new Rect(card.x + 8, card.y + 6, 88, 88), CharacterArt.Portrait(p.avatar, state.stage));
            if (state.stage >= 3)
                CharacterArt.Draw(new Rect(card.x + 74, card.y + 65, 24, 24), CharacterArt.Career(p.route));
            float x = card.x + 110;
            GUI.Label(new Rect(x, card.y + 7, card.xMax - x - 6, 32), p.name + "의 인생 카드", title);
            string route = p.route >= 0 && p.route < Routes.Length ? Routes[p.route] : "진로 선택 전";
            string summary = state.finished ? p.ending + "   ·   목표 " + (LifeGame.GoalMet(p) ? "달성" : "미달성")
                : Stages[state.stage - 1] + "   ·   " + route;
            GUI.Label(new Rect(x, card.y + 39, card.xMax - x - 6, 24), summary, label);
            GUI.Label(new Rect(x, card.y + 65, card.xMax - x - 6, 33),
                $"돈 {p.money}   지식 {p.knowledge}   건강 {p.health}   행복 {p.happiness}   인간관계 {p.relations}", detail);
            DrawGoalProgress(p);
            if (state.finished)
            {
                foreach (string decision in p.history)
                    GUILayout.Label(session.DescribeDecision(decision), detail);
            }
            else if (!string.IsNullOrEmpty(p.latestDecision?.cardId))
            {
                var result = p.latestDecision;
                string automatic = result.automatic ? "  ·  자동 선택" : "";
                GUILayout.Label("최근 선택  ·  " + result.cardTitle + " → " + result.choiceText + automatic, detail);
                GUILayout.Label(FormatEffects(result), detail);
            }
            else if (p.history.Count > 0)
                GUILayout.Label("최근 선택  ·  " + session.DescribeDecision(p.history[p.history.Count - 1]), detail);
            GUILayout.Space(8);
        }

        void DrawActivity(int stage, string activity, IEnumerable<Player> players)
        {
            var participants = players.ToArray();
            GUILayout.Label(activity, label);
            if (participants.Length == 0)
            {
                GUILayout.Label("광장에 모인 참가자가 없습니다.", detail);
                return;
            }
            Rect plaza = GUILayoutUtility.GetRect(0, 113, GUILayout.ExpandWidth(true));
            Fill(plaza, Panel);
            for (int i = 0; i < participants.Length; i++)
            {
                float x = plaza.x + plaza.width * (i + 0.5f) / participants.Length;
                var feet = new Vector2(x, plaza.y + 89);
                var p = participants[i];
                CharacterArt.Draw(new Rect(x - 28, feet.y - 11, 56, 20), CharacterArt.Shadow);
                CharacterArt.Draw(CharacterArt.BoardRect(feet, 72), CharacterArt.Board(p.avatar, stage));
                float labelWidth = plaza.width / participants.Length;
                GUI.Label(new Rect(x - labelWidth * 0.5f, feet.y + 1, labelWidth, 20), p.name, centered);
            }
        }

        void DrawChoices(GameState state)
        {
            GUILayout.Label(state.card.title, title);
            bool owner = !session.ConnectionLost && (state.community || state.players[state.turn].id == session.LocalId);
            var player = state.players.Find(p => p.id == session.LocalId);
            if (!state.community)
            {
                var current = state.players[state.turn];
                GUILayout.Label("현재 차례  ·  " + current.name, detail);
                if (session.IsPractice && !owner)
                    GUILayout.Label("연습 상대가 선택 중입니다.", detail);
                foreach (int item in current.items)
                {
                    GUI.enabled = owner && !state.itemUsed && !state.discount;
                    if (GUILayout.Button("아이템 사용  ·  " + ItemNames[item]))
                        QueueCommand("item", item);
                }
            }
            for (int i = 0; i < state.card.choices.Length; i++)
            {
                var c = state.card.choices[i];
                int cost = c.money;
                if (!state.community && state.discount && cost < 0)
                    cost += Mathf.Min(5, -cost);
                GUI.enabled = owner && player != null && player.money + cost >= 0;
                if (GUILayout.Button($"{c.text}\n돈 {cost}  지식 {c.knowledge}  건강 {c.health}  행복 {c.happiness}  관계 {c.relations}",
                    choiceButton, GUILayout.MinHeight(44)))
                    QueueCommand(state.community ? "vote" : "choose", i);
            }
            GUI.enabled = true;
            if (state.community)
            {
                for (int i = 0; i < state.players.Count; i++)
                    GUILayout.Label(state.players[i].name + "  ·  " + (state.votes[i] < 0 ? "선택 중" : state.votes[i] == 0 ? "참여" : "쉬기"), detail);
            }
        }

        void DrawReward(GameState state)
        {
            var p = state.players.Find(x => x.id == state.rewardOwner);
            GUILayout.Label(p.name + "의 가방이 가득 찼습니다. 새 보상  ·  " + ItemNames[p.pendingRewards[0]], label);
            GUI.enabled = !session.ConnectionLost && p.id == session.LocalId;
            for (int i = 0; i < p.items.Count; i++)
                if (GUILayout.Button(ItemNames[p.items[i]] + " 대신 받기"))
                    QueueCommand("replaceItem", i);
            if (GUILayout.Button("새 보상 포기"))
                QueueCommand("replaceItem", -1);
            GUI.enabled = true;
        }

        void DrawSocial(GameState state)
        {
            GUILayout.Space(10);
            if (session.IsPractice)
            {
                GUILayout.Label("최근 선택", label);
                foreach (var entry in state.feed.Skip(Math.Max(0, state.feed.Count - 5)))
                    GUILayout.Label(entry, detail);
                return;
            }
            GUILayout.Label("도시의 이야기", title);
            GUI.enabled = !session.ConnectionLost;
            Rect row = GUILayoutUtility.GetRect(0, 57, GUILayout.ExpandWidth(true));
            float width = row.width / LifeSession.Emotes.Length;
            for (int i = 0; i < LifeSession.Emotes.Length; i++)
            {
                string emote = LifeSession.Emotes[i];
                var rect = new Rect(row.x + i * width, row.y, width - 3, row.height);
                if (GUI.Button(rect, GUIContent.none))
                    QueueCommand("emote", 0, emote);
                CharacterArt.Draw(new Rect(rect.center.x - 15, rect.y + 4, 30, 30), CharacterArt.Reaction(emote));
                GUI.Label(new Rect(rect.x, rect.yMax - 21, rect.width, 19), emote, centered);
            }
            chat = GUILayout.TextField(chat, 60);
            if (GUILayout.Button("채팅 보내기"))
            {
                QueueCommand("chat", 0, chat);
                chat = "";
            }
            GUI.enabled = true;
            GUILayout.Label("최근 선택", label);
            foreach (var entry in state.feed.Skip(Math.Max(0, state.feed.Count - 5)))
                GUILayout.Label(entry, detail);
            GUILayout.Label("방 채팅", label);
            if (session.Snapshot.chat != null)
            {
                foreach (var entry in session.Snapshot.chat)
                    GUILayout.Label(entry.name + "  ·  " + entry.text, detail);
            }
        }

        void DrawLobby()
        {
            if (session.IsConnecting)
            {
                DrawHeading("방에 접속 중", "호스트의 응답을 기다리고 있습니다.");
                if (GUILayout.Button("접속 취소"))
                    pendingAction = session.Close;
                return;
            }
            GUILayout.Label("이름 (1~20자)", label);
            playerName = GUILayout.TextField(playerName, 20);
            GUILayout.Label("캐릭터 선택", label);
            avatar = DrawAvatarPicker(avatar);
            GUILayout.Label("인생 목표", label);
            goal = GUILayout.SelectionGrid(goal, Goals, Goals.Length);
            GUILayout.Label("달성 조건  ·  " + LifeGoals.Describe(goal), detail);
            if (GUILayout.Button("혼자 연습하기"))
                pendingAction = BeginPractice;
            GUILayout.Space(8);
            GUILayout.Label("같은 네트워크의 방 코드 또는 호스트 주소", label);
            address = GUILayout.TextField(address, 100);
            if (GUILayout.Button("방 만들기 (TCP 7777)"))
                pendingAction = () => Connect(HostRoom);
            if (GUILayout.Button("방 참가"))
                pendingAction = () => Connect(() => session.Join(address, RoomPort, playerName, goal, avatar));
            if (GUILayout.Button(showRecords ? "이전 결과 닫기" : "이전 결과 보기"))
            {
                pendingAction = () =>
                {
                    showRecords = !showRecords;
                    if (showRecords)
                    {
                        records = LifeSession.LoadRecords(out error);
                        selectedRecordId = records.Count > 0 ? records[0].roomId : null;
                        recordPlayer = 0;
                    }
                };
            }
            if (showRecords)
                DrawSavedMatches();
        }

        void DrawSavedMatches()
        {
            GUILayout.Space(10);
            GUILayout.Label("지난 인생 기록", title);
            if (records.Count == 0)
                GUILayout.Label("저장된 결과가 없습니다.", detail);
            foreach (var record in records)
            {
                bool selected = record.roomId == selectedRecordId;
                string when = DateTimeOffset.TryParse(record.completedUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var completed)
                    ? completed.ToLocalTime().ToString("yyyy.MM.dd HH:mm")
                    : record.completedUtc;
                string names = string.Join(" · ", record.players.Select(p => p.name));
                string mode = record.practice ? "연습" : "멀티";
                if (GUILayout.Button((selected ? "▾  " : "▸  ") + when + "   " + mode + "   " + names, choiceButton, GUILayout.MinHeight(32)))
                {
                    pendingAction = () =>
                    {
                        selectedRecordId = selected ? null : record.roomId;
                        recordPlayer = 0;
                    };
                }
                if (selected)
                    DrawSavedPlayer(record);
            }
        }

        void DrawSavedPlayer(MatchRecord record)
        {
            var tabs = record.players.Select((p, i) => $"P{i + 1} {p.name}").ToArray();
            int picked = GUILayout.SelectionGrid(recordPlayer, tabs, tabs.Length, choiceButton, GUILayout.MinHeight(30));
            if (picked != recordPlayer)
                pendingAction = () => recordPlayer = picked;

            var player = record.players[recordPlayer];
            GUILayout.BeginHorizontal(GUI.skin.box);
            Rect face = GUILayoutUtility.GetRect(70, 70, GUILayout.Width(70));
            CharacterArt.Draw(face, CharacterArt.Portrait(player.avatar, LifeBoard.StageCount));
            CharacterArt.Draw(new Rect(face.xMax - 23, face.yMax - 23, 23, 23), CharacterArt.Career(player.route));
            GUILayout.BeginVertical();
            GUILayout.Label(player.ending, title);
            GUILayout.Label(Routes[player.route] + "  ·  " + Goals[player.goal] + (player.goalMet ? " 달성" : " 미달성"), label);
            GUILayout.Label("달성 조건  ·  " + LifeGoals.Describe(player.goal), detail);
            GUILayout.Label($"돈 {player.money}   지식 {player.knowledge}   건강 {player.health}   행복 {player.happiness}   인간관계 {player.relations}", detail);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            for (int i = 0; i < player.decisions.Length; i++)
            {
                var decision = player.decisions[i];
                GUILayout.Label($"{i + 1}. {decision.title} → {decision.choice}", detail);
            }
            GUILayout.Space(8);
        }

        void HostRoom()
        {
            session.Host(playerName, goal, RoomPort, avatar);
            hostAddresses = LanRoomCode.GetLocalAddresses();
            copiedCode = "";
        }

        void BeginPractice()
        {
            inspectedId = "";
            scroll = Vector2.zero;
            Connect(() => session.StartPractice(playerName, goal, avatar));
        }

        void DrawInvite()
        {
            GUILayout.Label("같은 Wi-Fi · LAN에서 참가", label);
            foreach (var ip in hostAddresses)
            {
                string code = LanRoomCode.Format(ip);
                GUILayout.BeginHorizontal();
                GUILayout.Label(code + "   ·   " + ip, detail);
                if (GUILayout.Button(copiedCode == code ? "복사 완료" : "코드 복사", GUILayout.Width(94)))
                {
                    GUIUtility.systemCopyBuffer = code;
                    copiedCode = code;
                }
                GUILayout.EndHorizontal();
            }
            if (hostAddresses.Count == 0)
                GUILayout.Label("같은 PC에서 테스트할 때는 127.0.0.1로 참가하세요.", detail);
        }

        void QueueCommand(string kind, int choice = 0, string text = "")
        {
            pendingAction = () => session.Command(kind, choice, text);
        }

        void Connect(Action connect)
        {
            error = "";
            try { connect(); }
            catch (Exception exception) { error = exception.Message; }
        }

        static void Fill(Rect rect, Color color)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
        }
    }
}
