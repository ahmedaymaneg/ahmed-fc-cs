using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public partial class App : Control
    {
        public enum Scr { Title, Quick, Squad, Tour, Career, History, Settings, About, Match, Result }

        Scr _scr = Scr.Title;
        Control _page;
        Backdrop _bg;
        MatchView _view;
        TouchPad _pad;
        CanvasLayer _matchLayer;
        Button _pauseBtn;
        Control _pausePanel;

        // settings + progress
        public string MyTeam = "ahmed";
        public string Diff = "normal";
        public int LenIdx = 1;
        public bool Sound = true;
        public float CtrlScale = 1f;
        public bool LeftHand = false;
        public readonly List<string> HistoryLog = new();
        public readonly List<string> TopScorers = new();
        public int CareerStep;
        public readonly List<string> CareerResults = new();
        public int CareerGoals;
        public string CareerTop = "";

        // quick match picks
        int _pickA, _pickB = 1;
        int _pickFor;
        // squad editing
        List<PlayerDef> _squad;
        int _benchPick = -1;
        string _squadTeam = "ahmed";

        public override void _Ready()
        {
            UI.Init();
            Sfx.SetOn(Sound);
            LayoutDirection = LayoutDirectionEnum.Rtl;
            Pin(this);
            _bg = new Backdrop();
            AddChild(_bg);
            Pin(_bg);
            _page = new Control();
            AddChild(_page);
            Pin(_page);
            _page.LayoutDirection = LayoutDirectionEnum.Rtl;
            Load();
            Go(Scr.Title);
            GD.Print($"APP ready size {Size} page {_page.Size} kids {_page.GetChildCount()} vp {GetViewportRect().Size}");
        }

        Control Full(Control c, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            _page.AddChild(c);
            c.AnchorLeft = 0; c.AnchorTop = 0; c.AnchorRight = 1; c.AnchorBottom = 1;
            c.OffsetLeft = l; c.OffsetTop = t; c.OffsetRight = -r; c.OffsetBottom = -b;
            c.Size = new Vector2(_page.Size.X - l - r, _page.Size.Y - t - b);
            c.Position = new Vector2(l, t);
            return c;
        }

        static void Pin(Control c)
        {
            c.SetAnchorsPreset(LayoutPreset.FullRect);
            c.AnchorRight = 0; c.AnchorBottom = 0; c.AnchorLeft = 0; c.AnchorTop = 0;
            c.Position = Vector2.Zero;
            c.Size = c.GetViewportRect().Size;
        }

        // ---------- persistence ----------
        public void Save()
        {
            var c = new ConfigFile();
            c.SetValue("set", "team", MyTeam);
            c.SetValue("set", "diff", Diff);
            c.SetValue("set", "len", LenIdx);
            c.SetValue("set", "sound", Sound);
            c.SetValue("set", "ctrl", CtrlScale);
            c.SetValue("set", "hand", LeftHand);
            c.SetValue("save", "hist", string.Join("|", HistoryLog));
            c.SetValue("save", "tops", string.Join("|", TopScorers));
            c.SetValue("save", "cstep", CareerStep);
            c.SetValue("save", "cres", string.Join("|", CareerResults));
            c.SetValue("save", "cgoals", CareerGoals);
            c.SetValue("save", "ctop", CareerTop);
            c.Save("user://ahmedfc.cfg");
        }

        public void Load()
        {
            var c = new ConfigFile();
            if (c.Load("user://ahmedfc.cfg") != Error.Ok) return;
            MyTeam = (string)c.GetValue("set", "team", MyTeam);
            Diff = (string)c.GetValue("set", "diff", Diff);
            LenIdx = (int)c.GetValue("set", "len", LenIdx);
            Sound = (bool)c.GetValue("set", "sound", Sound);
            CtrlScale = (float)c.GetValue("set", "ctrl", CtrlScale);
            LeftHand = (bool)c.GetValue("set", "hand", LeftHand);
            HistoryLog.Clear(); HistoryLog.AddRange(Split((string)c.GetValue("save", "hist", "")));
            TopScorers.Clear(); TopScorers.AddRange(Split((string)c.GetValue("save", "tops", "")));
            CareerStep = (int)c.GetValue("save", "cstep", 0);
            CareerResults.Clear(); CareerResults.AddRange(Split((string)c.GetValue("save", "cres", "")));
            CareerGoals = (int)c.GetValue("save", "cgoals", 0);
            CareerTop = (string)c.GetValue("save", "ctop", "");
        }

        static IEnumerable<string> Split(string s) => string.IsNullOrEmpty(s) ? Array.Empty<string>() : s.Split('|');

        // ---------- screen plumbing ----------
        public void Go(Scr s)
        {
            _scr = s;
            foreach (var ch in _page.GetChildren()) ch.QueueFree();
            if (_matchLayer != null) { _matchLayer.QueueFree(); _matchLayer = null; _view = null; _pad = null; }
            Build(s);
        }

        void Build(Scr s)
        {
            switch (s)
            {
                case Scr.Title: BuildTitle(); break;
                case Scr.Quick: BuildQuick(); break;
                case Scr.Squad: BuildSquad(); break;
                case Scr.Tour: BuildTour(); break;
                case Scr.Career: BuildCareer(); break;
                case Scr.History: BuildHistory(); break;
                case Scr.Settings: BuildSettings(); break;
                case Scr.About: BuildAbout(); break;
                case Scr.Result: BuildResultPanel(); break;
                case Scr.Match: BuildMatch(); break;
            }
        }

        Control Frame(string title, string sub = null)
        {
            var root = UI.Col(10);
            Full(root, 70, 30, 70, 24);
            root.AddChild(UI.Lbl(title, 38, UI.Gold));
            if (sub != null) root.AddChild(UI.Lbl(sub, 19, new Color(0.8f, 0.86f, 1f, 0.9f)));
            return root;
        }
        // ---------- title ----------
        void BuildTitle()
        {
            var v = UI.Col(8);
            ((VBoxContainer)v).Alignment = BoxContainer.AlignmentMode.Center;

            var logo = UI.Lbl("AHMED FC", 62, UI.Gold);
            v.AddChild(logo);
            v.AddChild(UI.Lbl("أحمد أيمن", 28, UI.White));
            v.AddChild(UI.Lbl("لعبة كرة قدم عربية — بطولة ومسيرة", 17, new Color(0.75f, 0.83f, 1f, 0.85f)));
            v.AddChild(UI.Spacer(6));

            void B(string t, Action a, Color? c = null, Color? bg = null)
            {
                var b = UI.Btn(t, a, c, 21, bg);
                b.CustomMinimumSize = new Vector2(0, 46);
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                v.AddChild(b);
            }
            B("لعبة سريعة", () => { _pickFor = 0; Go(Scr.Quick); });
            B("البطولة", () => Go(Scr.Tour), UI.White, UI.Navy2);
            B("المسيرة", () => Go(Scr.Career), UI.White, UI.Navy2);
            B("السجل", () => Go(Scr.History), UI.White, UI.Navy2);
            B("الإعدادات", () => Go(Scr.Settings), UI.White, UI.Navy2);
            B("عن اللعبة", () => Go(Scr.About), UI.White, UI.Navy2);
            var cc = new CenterContainer();
            cc.AddChild(v);
            Full(cc, 300, 0, 300, 0);
        }

        // ---------- quick match ----------
        void BuildQuick()
        {
            string head = _pickFor == 0 ? "اختر فريقك" : "اختر الخصم";
            var root = Frame("لعبة سريعة", head);

            var grid = new GridContainer { Columns = 6 };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 8);
            grid.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            for (int i = 0; i < Data.Teams.Length; i++)
            {
                int idx = i;
                var t = Data.Teams[i];
                bool on = _pickFor == 0 ? idx == _pickA : idx == _pickB;
                var b = UI.Chip(t.Ar, on, () =>
                {
                    if (_pickFor == 0) { _pickA = idx; _pickFor = 1; }
                    else { _pickB = idx; }
                    Go(Scr.Quick);
                }, t.C1, 19, 170);
                grid.AddChild(b);
            }
            root.AddChild(grid);
            root.AddChild(UI.Spacer(6));

            var row = UI.Row(10);
            row.AddChild(UI.Lbl("الصعوبة:", 20, UI.White, false));
            foreach (var k in new[] { "easy", "normal", "hard" })
            {
                string key = k;
                row.AddChild(UI.Chip(Data.Diff[k].Ar, Diff == k, () => { Diff = key; Go(Scr.Quick); }, null, 19, 120));
            }
            row.AddChild(UI.Spacer(0)); row.AddChild(UI.Lbl("مدة المباراة:", 20, UI.White, false));
            string[] lens = { "دقيقتان", "٤ دقائق", "٦ دقائق" };
            for (int i = 0; i < Data.Lengths.Length; i++)
            {
                int li = i;
                row.AddChild(UI.Chip(lens[i], LenIdx == i, () => { LenIdx = li; Go(Scr.Quick); }, null, 19, 132));
            }
            root.AddChild(row);

            var info = UI.Lbl($"فريقك: {Data.Teams[_pickA].Ar}   —   الخصم: {Data.Teams[_pickB].Ar}", 22, UI.Gold);
            root.AddChild(info);

            var act = UI.Row(12);
            act.AddChild(UI.Btn("ابدأ المباراة", StartQuickMatch, UI.Gold, 28));
            act.AddChild(UI.Btn("تعديل التشكيل", () => { _squadTeam = Data.Teams[_pickA].Id; _squad = Data.Squad(_pickA); _benchPick = -1; Go(Scr.Squad); }, UI.White, 22, UI.Navy2));
            act.AddChild(UI.Btn("رجوع", () => Go(Scr.Title), UI.White, 22, UI.Navy2));
            root.AddChild(act);
        }

        // ---------- squad ----------
        void BuildSquad()
        {
            int ti = Data.IndexOf(_squadTeam);
            var t = Data.Teams[ti];
            var root = Frame("التشكيل");
            var fsub = UI.Lbl(t.Ar + "   " + t.Form, 19, new Color(0.8f, 0.86f, 1f, 0.9f));
            fsub.TextDirection = Control.TextDirection.Ltr;
            root.AddChild(fsub);
            var sq = Data.Squad(ti);
            var cols = UI.Row(26);
            cols.SizeFlagsVertical = SizeFlags.ExpandFill;

            var starters = UI.Col(4);
            starters.AddChild(UI.Lbl("التشكيلة الأساسية", 22, UI.Gold));
            var g1 = new GridContainer { Columns = 4 };
            g1.AddThemeConstantOverride("h_separation", 6);
            g1.AddThemeConstantOverride("v_separation", 4);
            for (int i = 0; i < sq.Count; i++)
            {
                if (i >= 11) break;
                var p = sq[i];
                var cell = UI.Lbl($"{p.Num}  {p.Name}  ({p.Ovr})", 18, UI.White);
                cell.CustomMinimumSize = new Vector2(210, 0);
                g1.AddChild(cell);
            }
            starters.AddChild(g1);
            cols.AddChild(starters);

            var bench = UI.Col(4);
            bench.AddChild(UI.Lbl("البدلاء", 22, UI.Gold));
            for (int i = 11; i < sq.Count; i++)
                bench.AddChild(UI.Lbl($"{sq[i].Num}  {sq[i].Name}  ({sq[i].Ovr})", 18, new Color(0.82f, 0.88f, 1f)));
            bench.AddChild(UI.Spacer(8));
            bench.AddChild(UI.Lbl("التبديلات داخل المباراة من زر الإيقاف", 15, new Color(1, 1, 1, 0.5f)));
            cols.AddChild(bench);
            root.AddChild(cols);

            var act = UI.Row(12);
            act.AddChild(UI.Btn("رجوع", () => Go(_scr == Scr.Squad ? Scr.Quick : Scr.Title), UI.White, 22, UI.Navy2));
            root.AddChild(act);
        }

        // ---------- match ----------
        string _teamA = "ahmed", _teamB = "cairo";
        bool _matchIsCareer;
        int _subOut = -1;

        void StartQuickMatch()
        {
            _matchIsCareer = false;
            StartMatch(Data.Teams[_pickA].Id, Data.Teams[_pickB].Id);
        }

        void StartMatch(string a, string b)
        {
            _teamA = a; _teamB = b;
            Go(Scr.Match);
        }

        void BuildMatch()
        {
            var sim = new Sim(new MatchConfig
            {
                Length = Data.Lengths[LenIdx] * 60f,
                Difficulty = Diff,
                TeamA = _teamA,
                TeamB = _teamB,
            })
            { UserActive = true };

            _matchLayer = new CanvasLayer();
            AddChild(_matchLayer);

            var world = new Node2D();
            _matchLayer.AddChild(world);
            _view = new MatchView();
            world.AddChild(_view);
            _view.Start(sim);
            _view.OnFullTime += ShowResult;

            var hud = new Control();
            hud.SetAnchorsPreset(LayoutPreset.FullRect);
            hud.MouseFilter = MouseFilterEnum.Ignore;
            _matchLayer.AddChild(hud);

            _pad = new TouchPad { UiScale = CtrlScale, LeftHand = LeftHand };
            hud.AddChild(_pad);

            _pauseBtn = UI.Btn("⏸", TogglePause, Color.FromHtml("24365c"), 26);
            _pauseBtn.SetAnchorsPreset(LayoutPreset.TopLeft);
            _pauseBtn.Position = new Vector2(24, 20);
            _pauseBtn.CustomMinimumSize = new Vector2(64, 52);
            hud.AddChild(_pauseBtn);
            _subOut = -1;
        }

        void TogglePause()
        {
            if (_view == null) return;
            _view.Paused = !_view.Paused;
            if (_view.Paused) ShowPausePanel(); else ClosePausePanel();
        }

        void ClosePausePanel()
        {
            if (_pausePanel != null) { _pausePanel.QueueFree(); _pausePanel = null; }
            if (_view != null) _view.Paused = false;
        }

        void ShowPausePanel()
        {
            ClosePausePanel();
            _view.Paused = true;
            _pausePanel = new Control();
            _pausePanel.SetAnchorsPreset(LayoutPreset.FullRect);
            _matchLayer.AddChild(_pausePanel);
            var dim = new ColorRect { Color = new Color(0.02f, 0.05f, 0.13f, 0.86f) };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            _pausePanel.AddChild(dim);
            var cc = new CenterContainer();
            cc.SetAnchorsPreset(LayoutPreset.FullRect);
            _pausePanel.AddChild(cc);
            var v = UI.Col(10);
            v.CustomMinimumSize = new Vector2(460, 0);
            cc.AddChild(v);

            v.AddChild(UI.Lbl("إيقاف مؤقت", 34, UI.Gold));
            v.AddChild(UI.Lbl($"{_view.S.TeamA.Ar} {_view.S.Score[0]} - {_view.S.Score[1]} {_view.S.TeamB.Ar}", 24, UI.White));
            v.AddChild(UI.Btn("استئناف", ClosePausePanel));
            v.AddChild(UI.Btn("تبديل", ShowSubPanel, UI.White, 22, UI.Navy2));
            v.AddChild(UI.Btn("إنهاء المباراة", () => { ClosePausePanel(); _view.S.State = MatchState.FullTime; }, UI.White, 22, UI.Navy2));
            v.AddChild(UI.Btn("الخروج للقائمة", () => { ClosePausePanel(); Go(Scr.Title); }, UI.White, 22, UI.Navy2));
        }

        void ShowSubPanel()
        {
            ClosePausePanel();
            _view.Paused = true;
            _pausePanel = new Control();
            _pausePanel.SetAnchorsPreset(LayoutPreset.FullRect);
            _matchLayer.AddChild(_pausePanel);
            var dim = new ColorRect { Color = new Color(0.02f, 0.05f, 0.13f, 0.9f) };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            _pausePanel.AddChild(dim);
            var cc = new CenterContainer();
            cc.SetAnchorsPreset(LayoutPreset.FullRect);
            _pausePanel.AddChild(cc);
            var h = UI.Row(30);
            cc.AddChild(h);
            var sim = _view.S;

            var left = UI.Col(6);
            left.AddChild(UI.Lbl("على الملعب", 24, UI.Gold));
            foreach (var p in sim.Players)
            {
                if (p.Team != 0 || p.IsGk) continue;
                var pl = p;
                left.AddChild(UI.Btn($"{pl.Num} {pl.Name}", () => { _subOut = pl.Id; ShowSubPanel(); }, _subOut == pl.Id ? UI.Gold : UI.White, 18, _subOut == pl.Id ? (Color?)null : UI.Navy2));
            }
            h.AddChild(left);

            var right = UI.Col(6);
            right.AddChild(UI.Lbl("البدلاء", 24, UI.Gold));
            foreach (var p in sim.Bench[0])
            {
                var pl = p;
                right.AddChild(UI.Btn($"{pl.Num} {pl.Name}", () =>
                {
                    if (_subOut < 0) return;
                    if (sim.Sub(0, _subOut, pl.Id)) { _subOut = -1; ClosePausePanel(); Sfx.Play("whistle", .4f); }
                }, UI.White, 18, UI.Navy2));
            }
            right.AddChild(UI.Spacer(6));
            right.AddChild(UI.Lbl($"التبديلات: {sim.SubsUsed[0]}/3", 17, new Color(1, 1, 1, 0.6f)));
            right.AddChild(UI.Btn("رجوع", ShowPausePanel, UI.White, 20, UI.Navy2));
            h.AddChild(right);
        }

        Sim _lastSim;

        void ShowResult()
        {
            var sim = _view.S;
            _lastSim = sim;
            string line = $"{sim.TeamA.Short} {sim.Score[0]} - {sim.Score[1]} {sim.TeamB.Short}";
            HistoryLog.Insert(0, line);
            if (HistoryLog.Count > 40) HistoryLog.RemoveAt(HistoryLog.Count - 1);
            foreach (var s in sim.Scorers)
                if (!string.IsNullOrEmpty(s.Name))
                {
                    TopScorers.Insert(0, $"{s.Name} ({s.Minute}')");
                    if (TopScorers.Count > 30) TopScorers.RemoveAt(TopScorers.Count - 1);
                }
            if (_matchIsCareer) RecordCareer(sim);
            Save();

            Go(Scr.Result);
        }

        void BuildResultPanel()
        {
            var sim = _lastSim;
            if (sim == null) { Go(Scr.Title); return; }
            var c = new CenterContainer();
            var v = UI.Col(10);
            v.CustomMinimumSize = new Vector2(600, 0);
            c.AddChild(v);
            Full(c);
            v.AddChild(UI.Lbl("نهاية المباراة", 32, UI.Gold));
            v.AddChild(UI.Lbl($"{sim.TeamA.Ar}   {sim.Score[0]} - {sim.Score[1]}   {sim.TeamB.Ar}", 34, UI.White));
            string scorers = "";
            foreach (var s in sim.Scorers) scorers += $"{s.Name} {s.Minute}'   ";
            if (scorers.Length > 0) v.AddChild(UI.Lbl(scorers, 17, new Color(0.85f, 0.9f, 1f, 0.9f)));

            var mine = sim.Players.FindAll(p => p.Team == 0);
            if (mine.Count > 0)
            {
                mine.Sort((x, y) => y.Rating.CompareTo(x.Rating));
                var best = mine[0];
                v.AddChild(UI.Lbl($"أفضل لاعب: {best.Name} ({best.Rating:F1})", 18, UI.Gold));
            }
            float pa = 100 * sim.Stats.Poss[0] / MathF.Max(1, sim.Stats.Poss[0] + sim.Stats.Poss[1]);
            var row = UI.Row(26);
            row.AddChild(UI.Lbl($"الاستحواذ {pa:F0}% - {100 - pa:F0}%", 19, UI.White));
            row.AddChild(UI.Lbl($"التسديدات {sim.Stats.Shots[0]} - {sim.Stats.Shots[1]}", 19, UI.White));
            row.AddChild(UI.Lbl($"على المرمى {sim.Stats.OnTarget[0]} - {sim.Stats.OnTarget[1]}", 19, UI.White));
            v.AddChild(row);

            v.AddChild(UI.Spacer(10));
            v.AddChild(UI.Btn("مباراة جديدة", StartQuickMatch));
            v.AddChild(UI.Btn("القائمة الرئيسية", () => Go(Scr.Title), UI.White, 24, UI.Navy2));
        }

        // ---------- tournament ----------
        readonly List<string> _tourResults = new();   // "a|b|sa|sb"
        int _tourRound;                                // 0..2 group rounds, 3 QF, 4 SF, 5 Final, 6 done
        List<string> _tourTeams = new();
        string _tourUser = "ahmed";
        bool _tourActive;

        void TourSetup()
        {
            _tourTeams = new List<string>();
            _tourUser = MyTeam;
            _tourTeams.Add(_tourUser);
            foreach (var t in Data.Teams)
            {
                if (_tourTeams.Count >= 16) break;
                if (t.Id != _tourUser) _tourTeams.Add(t.Id);
            }
            _tourResults.Clear();
            _tourRound = 0;
            _tourActive = true;
            Save();
        }

        (int, int) QuickSim(string a, string b)
        {
            var s = new Sim(new MatchConfig { Length = 120f, Difficulty = Diff, TeamA = a, TeamB = b }) { UserActive = false, CtrlId = -1 };
            int guard = 0;
            while (s.State != MatchState.FullTime && guard < 60 * 60 * 4) { s.Step(1f / 60f); s.Events.Clear(); guard++; }
            return (s.Score[0], s.Score[1]);
        }

        void TourPlayRound()
        {
            // simulate every match of the round that does not involve the user, then start the user's match
            foreach (var (a, b) in TourFixtures(_tourRound))
            {
                if (a == _tourUser || b == _tourUser) continue;
                if (TourHas(a, b)) continue;
                var (sa, sb) = QuickSim(a, b);
                _tourResults.Add($"{a}|{b}|{sa}|{sb}");
            }
            var fx = TourFixtures(_tourRound);
            foreach (var (a, b) in fx)
            {
                if (a != _tourUser && b != _tourUser) continue;
                if (TourHas(a, b)) continue;
                string opp = a == _tourUser ? b : a;
                bool home = a == _tourUser;
                _matchIsCareer = false;
                _pendingTourMatch = (a, b);
                StartMatch(_tourUser, opp);
                if (!home) { _teamA = opp; _teamB = _tourUser; }
                return;
            }
            // user already played this round
            AdvanceTour();
        }

        (string, string) _pendingTourMatch;

        bool TourHas(string a, string b) => _tourResults.Exists(r => { var p = r.Split('|'); return (p[0] == a && p[1] == b) || (p[0] == b && p[1] == a); });

        List<(string, string)> TourFixtures(int round)
        {
            var list = new List<(string, string)>();
            if (round <= 2)
            {
                int[,] pairs = { { 0, 1 }, { 2, 3 } };
                if (round == 1) { pairs[0, 0] = 0; pairs[0, 1] = 2; pairs[1, 0] = 1; pairs[1, 1] = 3; }
                if (round == 2) { pairs[0, 0] = 0; pairs[0, 1] = 3; pairs[1, 0] = 1; pairs[1, 1] = 2; }
                for (int g = 0; g < 4; g++)
                    for (int k = 0; k < 2; k++)
                        list.Add((_tourTeams[g * 4 + pairs[k, 0]], _tourTeams[g * 4 + pairs[k, 1]]));
            }
            else
            {
                var q = TourQualified();
                if (round == 3) { for (int i = 0; i < 8; i += 2) list.Add((q[i], q[i + 1])); }
                if (round == 4) { for (int i = 0; i < 4; i += 2) list.Add((q[i], q[i + 1])); }
                if (round == 5) list.Add((q[0], q[1]));
            }
            return list;
        }

        List<string> TourQualified()
        {
            var outp = new List<string>();
            for (int g = 0; g < 4; g++)
            {
                var tbl = TourTable(g);
                outp.Add(tbl[0].id); outp.Add(tbl[1].id);
            }
            // QF: A1-B2, C1-D2, B1-A2, D1-C2
            return new List<string> { outp[0], outp[3], outp[4], outp[7], outp[2], outp[1], outp[6], outp[5] };
        }

        List<(string id, int pts, int gd, int gf)> TourTable(int g)
        {
            var ids = new List<string> { _tourTeams[g * 4], _tourTeams[g * 4 + 1], _tourTeams[g * 4 + 2], _tourTeams[g * 4 + 3] };
            var res = new List<(string id, int pts, int gd, int gf)>();
            foreach (var id in ids) res.Add((id, 0, 0, 0));
            foreach (var r in _tourResults)
            {
                var p = r.Split('|');
                int ia = ids.IndexOf(p[0]), ib = ids.IndexOf(p[1]);
                if (ia < 0 || ib < 0) continue;
                int sa = int.Parse(p[2]), sb = int.Parse(p[3]);
                var A = res[ia]; var B = res[ib];
                res[ia] = (A.id, A.pts + (sa > sb ? 3 : sa == sb ? 1 : 0), A.gd + sa - sb, A.gf + sa);
                res[ib] = (B.id, B.pts + (sb > sa ? 3 : sa == sb ? 1 : 0), B.gd + sb - sa, B.gf + sb);
            }
            res.Sort((x, y) => y.pts != x.pts ? y.pts - x.pts : y.gd != x.gd ? y.gd - x.gd : y.gf - x.gf);
            return res;
        }

        void AdvanceTour()
        {
            _tourRound++;
            if (_tourRound > 5) _tourRound = 6;
            Save();
        }

        void BuildTour()
        {
            if (!_tourActive || _tourTeams.Count < 16) TourSetup();
            var root = Frame("البطولة", "١٦ فريقاً — مجموعات ثم خروج مغلوب");

            if (_tourRound <= 2)
            {
                var tables = UI.Row(16);
                for (int g = 0; g < 4; g++)
                {
                    var v = UI.Col(2);
                    string[] gn = { "أ", "ب", "ج", "د" };
                    v.AddChild(UI.Lbl($"المجموعة {gn[g]}", 20, UI.Gold));
                    foreach (var row in TourTable(g))
                    {
                        var t = Data.TeamById(row.id);
                        bool me = row.id == _tourUser;
                        v.AddChild(UI.Lbl($"{t.Ar}  {row.pts}  ({row.gd:+0;-0;0})", 16, me ? UI.Gold : UI.White, false));
                    }
                    tables.AddChild(v);
                }
                root.AddChild(tables);
            }
            else if (_tourRound <= 5)
            {
                string[] names = { "", "", "", "ربع النهائي", "نصف النهائي", "النهائي" };
                root.AddChild(UI.Lbl(names[_tourRound], 26, UI.White));
                var list = UI.Col(4);
                foreach (var (a, b) in TourFixtures(_tourRound))
                {
                    var ta = Data.TeamById(a); var tb = Data.TeamById(b);
                    list.AddChild(UI.Lbl($"{ta.Ar}  ×  {tb.Ar}", 18, UI.White));
                }
                root.AddChild(list);
            }
            else
            {
                string champ = TourChampion();
                root.AddChild(UI.Lbl("بطل البطولة", 28, UI.White));
                root.AddChild(UI.Lbl(Data.TeamById(champ).Ar, 44, UI.Gold));
            }

            var act = UI.Row(12);
            if (_tourRound <= 5)
                act.AddChild(UI.Btn("العب الجولة", TourPlayRound, UI.Gold, 26));
            else
                act.AddChild(UI.Btn("بطولة جديدة", () => { _tourActive = false; TourSetup(); Go(Scr.Tour); }, UI.Gold, 26));
            act.AddChild(UI.Btn("رجوع", () => Go(Scr.Title), UI.White, 22, UI.Navy2));
            root.AddChild(act);
        }

        string TourChampion()
        {
            if (_tourResults.Count == 0) return _tourUser;
            var last = _tourResults[_tourResults.Count - 1].Split('|');
            int sa = int.Parse(last[2]), sb = int.Parse(last[3]);
            return sa >= sb ? last[0] : last[1];
        }

        // ---------- career ----------
        static readonly string[] CareerOpponents = { "oasis", "sinai", "coast", "west", "canal", "south", "alex", "delta", "cairo" };

        void BuildCareer()
        {
            var root = Frame("المسيرة", "٩ مباريات — من الأضعف إلى الأقوى");
            if (CareerStep >= 9)
            {
                root.AddChild(UI.Lbl("انتهت المسيرة", 26, UI.White));
                root.AddChild(UI.Lbl($"الأهداف: {CareerGoals}   ·   أفضل لاعب: {CareerTop}", 20, UI.Gold));
                root.AddChild(UI.Btn("مسيرة جديدة", () => { CareerStep = 0; CareerResults.Clear(); CareerGoals = 0; CareerTop = ""; Save(); Go(Scr.Career); }, UI.Gold, 24));
            }
            else
            {
                var opp = Data.TeamById(CareerOpponents[CareerStep]);
                root.AddChild(UI.Lbl($"المباراة {CareerStep + 1} من ٩", 22, UI.White));
                root.AddChild(UI.Lbl($"ضد {opp.Ar}", 30, UI.Gold));
                var res = UI.Col(2);
                for (int i = 0; i < CareerResults.Count; i++)
                    res.AddChild(UI.Lbl($"{i + 1}. {CareerResults[i]}", 17, UI.White, false));
                root.AddChild(res);
                root.AddChild(UI.Btn("العب المباراة", () =>
                {
                    _matchIsCareer = true;
                    StartMatch(MyTeam, CareerOpponents[CareerStep]);
                }, UI.Gold, 26));
            }
            root.AddChild(UI.Btn("رجوع", () => Go(Scr.Title), UI.White, 22, UI.Navy2));
        }

        void RecordCareer(Sim sim)
        {
            var opp = Data.TeamById(CareerOpponents[Math.Min(CareerStep, 8)]);
            int my = sim.Score[0], their = sim.Score[1];
            CareerResults.Add($"{Data.TeamById(MyTeam).Short} {my}-{their} {opp.Short}");
            CareerGoals += my;
            var best = sim.Players.FindAll(p => p.Team == 0);
            best.Sort((x, y) => y.Goals != x.Goals ? y.Goals - x.Goals : y.Rating.CompareTo(x.Rating));
            if (best.Count > 0 && (CareerTop == "" || best[0].Goals > 0)) CareerTop = best[0].Name;
            CareerStep++;
        }

        // ---------- history ----------
        void BuildHistory()
        {
            var root = Frame("السجل", "آخر المباريات والهدافون");
            var cols = UI.Row(40);
            var left = UI.Col(3);
            left.AddChild(UI.Lbl("النتائج", 22, UI.Gold));
            if (HistoryLog.Count == 0) left.AddChild(UI.Lbl("لا توجد مباريات بعد", 18, new Color(1, 1, 1, 0.6f)));
            for (int i = 0; i < Math.Min(12, HistoryLog.Count); i++)
                left.AddChild(UI.Lbl(HistoryLog[i], 17, UI.White, false));
            cols.AddChild(left);

            var right = UI.Col(3);
            right.AddChild(UI.Lbl("الهدافون", 22, UI.Gold));
            if (TopScorers.Count == 0) right.AddChild(UI.Lbl("لا يوجد بعد", 18, new Color(1, 1, 1, 0.6f)));
            for (int i = 0; i < Math.Min(12, TopScorers.Count); i++)
                right.AddChild(UI.Lbl(TopScorers[i], 17, UI.White, false));
            cols.AddChild(right);
            root.AddChild(cols);
            root.AddChild(UI.Btn("رجوع", () => Go(Scr.Title), UI.White, 22, UI.Navy2));
        }

        // ---------- settings ----------
        void BuildSettings()
        {
            var root = Frame("الإعدادات");
            var row1 = UI.Row(10);
            row1.AddChild(UI.Spacer(0));
            row1.AddChild(UI.Lbl("الصوت", 20, UI.White, false));
            row1.AddChild(UI.Chip(Sound ? "مفتوح" : "مغلق", true, () => { Sound = !Sound; Sfx.SetOn(Sound); Save(); Go(Scr.Settings); }, null, 18, 120));
            root.AddChild(row1);

            var row2 = UI.Row(10);
            row2.AddChild(UI.Spacer(0));
            row2.AddChild(UI.Lbl("حجم الأزرار", 20, UI.White, false));
            float[] sizes = { 0.85f, 1f, 1.18f };
            string[] names = { "صغير", "متوسط", "كبير" };
            for (int i = 0; i < 3; i++)
            {
                float sz = sizes[i];
                row2.AddChild(UI.Chip(names[i], MathF.Abs(CtrlScale - sz) < 0.01f, () => { CtrlScale = sz; Save(); Go(Scr.Settings); }, null, 18, 110));
            }
            root.AddChild(row2);

            var row3 = UI.Row(10);
            row3.AddChild(UI.Spacer(0));
            row3.AddChild(UI.Lbl("اليد", 20, UI.White, false));
            row3.AddChild(UI.Chip("يمين", !LeftHand, () => { LeftHand = false; Save(); Go(Scr.Settings); }, null, 18, 110));
            row3.AddChild(UI.Chip("شمال", LeftHand, () => { LeftHand = true; Save(); Go(Scr.Settings); }, null, 18, 110));
            root.AddChild(row3);

            var row4 = UI.Row(10);
            row4.AddChild(UI.Spacer(0));
            row4.AddChild(UI.Lbl("الصعوبة", 20, UI.White, false));
            foreach (var k in new[] { "easy", "normal", "hard" })
            {
                string key = k;
                row4.AddChild(UI.Chip(Data.Diff[k].Ar, Diff == k, () => { Diff = key; Save(); Go(Scr.Settings); }, null, 18, 110));
            }
            root.AddChild(row4);

            var row5 = UI.Row(10);
            row5.AddChild(UI.Spacer(0));
            row5.AddChild(UI.Lbl("مدة المباراة", 20, UI.White, false));
            string[] lens = { "دقيقتان", "٤ دقائق", "٦ دقائق" };
            for (int i = 0; i < 3; i++)
            {
                int li = i;
                row5.AddChild(UI.Chip(lens[i], LenIdx == i, () => { LenIdx = li; Save(); Go(Scr.Settings); }, null, 18, 110));
            }
            root.AddChild(row5);

            var row6 = UI.Row(10);
            row6.AddChild(UI.Spacer(0));
            row6.AddChild(UI.Lbl("الفريق", 20, UI.White, false));
            for (int i = 0; i < Data.Teams.Length; i++)
            {
                if (i > 7) break;
                int idx = i;
                row6.AddChild(UI.Chip(Data.Teams[i].Short, MyTeam == Data.Teams[i].Id, () => { MyTeam = Data.Teams[idx].Id; Save(); Go(Scr.Settings); }, null, 16, 80));
            }
            root.AddChild(row6);

            var act = UI.Row(12);
            act.AddChild(UI.Btn("مسح التقدم", () => { HistoryLog.Clear(); TopScorers.Clear(); CareerStep = 0; CareerResults.Clear(); CareerGoals = 0; CareerTop = ""; _tourActive = false; Save(); Go(Scr.Settings); }, Color.FromHtml("d81f3d"), 20));
            act.AddChild(UI.Btn("رجوع", () => Go(Scr.Title), UI.White, 22, UI.Navy2));
            root.AddChild(act);
        }

        // ---------- about ----------
        void BuildAbout()
        {
            var c = new CenterContainer();
            var v = UI.Col(12);
            v.CustomMinimumSize = new Vector2(560, 0);
            c.AddChild(v);
            Full(c);
            v.AddChild(UI.Lbl("AHMED FC", 60, UI.Gold));
            v.AddChild(UI.Lbl("أحمد أيمن", 30, UI.White));
            v.AddChild(UI.Spacer(8));
            v.AddChild(UI.Lbl("لعبة كرة قدم عربية: ٢٤ فريقاً، بطولة ١٦ فريقاً، ومسيرة من ٩ مباريات.", 18, new Color(0.85f, 0.9f, 1f)));
            v.AddChild(UI.Lbl("تصميم وتطوير: أحمد أيمن", 20, UI.White));
            v.AddChild(UI.Lbl("مكتوبة بالكامل بلغة C# على محرك Godot", 17, new Color(1, 1, 1, 0.6f)));
            v.AddChild(UI.Spacer(10));
            v.AddChild(UI.Btn("رجوع", () => Go(Scr.Title), UI.White, 22, UI.Navy2));
        }

        void Back()
        {
            if (_scr == Scr.Match) TogglePause();
            else if (_scr == Scr.Title) GetTree().Quit();
            else Go(Scr.Title);
        }

        public override void _Notification(int what)
        {
            if (what == 1007) { Back(); return; }   // Android back button
            if (what == (int)NotificationResized)
            {
                Pin(this);
                if (_page != null) Pin(_page);
            }
        }

        public void DebugGo(string name)
        {
            switch (name)
            {
                case "quick": Go(Scr.Quick); break;
                case "squad": _squadTeam = MyTeam; Go(Scr.Squad); break;
                case "tour": Go(Scr.Tour); break;
                case "career": Go(Scr.Career); break;
                case "history": Go(Scr.History); break;
                case "settings": Go(Scr.Settings); break;
                case "about": Go(Scr.About); break;
                case "match": _pickA = 0; _pickB = 1; StartQuickMatch(); break;
                case "result":
                {
                    var s2 = new Sim(new MatchConfig { Length = 120f, Difficulty = Diff, TeamA = _teamA, TeamB = _teamB }) { UserActive = false, CtrlId = -1 };
                    int g = 0;
                    while (s2.State != MatchState.FullTime && g < 60 * 60 * 4) { s2.Step(1f / 60f); s2.Events.Clear(); g++; }
                    _lastSim = s2;
                    Go(Scr.Result);
                    break;
                }
                default: Go(Scr.Title); break;
            }
        }

        public override void _Process(double delta)
        {
            if (_view != null && _pad != null && _view.S != null)
            {
                var s = _view.S.Input;
                var p = _pad.St;
                s.Move = p.Move;
                s.Sprint = p.Sprint;
                if (p.Pass) { s.Pass = true; p.Pass = false; }
                if (p.Through) { s.Through = true; p.Through = false; }
                if (p.Lob) { s.Lob = true; p.Lob = false; }
                if (p.Switch) { s.Switch = true; p.Switch = false; }
                if (p.Finesse > 0) { s.Finesse = p.Finesse; p.Finesse = 0; }
                if (p.ShootRelease > 0) { s.ShootRelease = p.ShootRelease; p.ShootRelease = 0; }
            }
        }
    }
}
