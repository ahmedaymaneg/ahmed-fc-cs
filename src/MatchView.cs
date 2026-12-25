using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public partial class MatchView : Node2D
    {
        public Sim S;
        public Font Font;
        public event Action OnFullTime;
        public bool Paused;
        public bool ShowHud = true;

        Vector2 _cam = new(Sim.W / 2, Sim.H / 2);
        float _zoom = 20f;
        float _flash, _shake;
        List<Vector2> _trail = new();
        List<float[]> _frames = new();
        List<Vector2[]> _frameBalls = new();
        float _recTimer;
        int _replayIdx = -1;
        float _replayT, _replayStart;
        bool _replayOn;
        bool _ftSent;
        Vector2 _vp => GetViewportRect().Size;

        public override void _Ready()
        {
            Font = GD.Load<FontFile>("res://assets/fonts/Cairo-VF.ttf");
            if (Font == null) Font = ThemeDB.FallbackFont;
        }

        public void Start(Sim sim)
        {
            S = sim;
            _cam = new Vector2(Sim.W / 2, Sim.H / 2);
            _frames.Clear(); _trail.Clear(); _replayOn = false; _replayIdx = -1; _ftSent = false;
            Paused = false;
            QueueRedraw();
        }

        public override void _Process(double delta)
        {
            if (S == null) return;
            float dt = (float)delta;
            if (!Paused && S.State != MatchState.FullTime)
            {
                float acc = dt; int steps = 0;
                while (acc > 1f / 60f && steps < 5) { S.Step(1f / 60f); acc -= 1f / 60f; steps++; }
                HandleEvents();
                RecordFrames(dt);
                UpdateReplay(dt);
            }
            UpdateCamera(dt);
            _flash = MathF.Max(0, _flash - dt * 1.6f);
            _shake = MathF.Max(0, _shake - dt * 2.2f);
            if (S.State == MatchState.FullTime && !_ftSent) { _ftSent = true; OnFullTime?.Invoke(); }
            QueueRedraw();
        }

        void HandleEvents()
        {
            foreach (var e in S.Events)
            {
                switch (e)
                {
                    case "goal": Sfx.Play("goal"); _flash = 0.85f; _shake = 1f; StartReplay(); break;
                    case "kick": Sfx.Play("kick", 0.5f); break;
                    case "kick_hard": Sfx.Play("kick", 0.9f); break;
                    case "whistle": Sfx.Play("whistle"); break;
                    case "whistle_soft": Sfx.Play("whistle_soft"); break;
                    case "whistle_long": Sfx.Play("whistle_long"); break;
                    case "save": Sfx.Play("save"); break;
                    case "tackle": Sfx.Play("tackle"); break;
                    case "bounce": Sfx.Play("bounce"); break;
                    case "switch": Sfx.Play("click"); break;
                }
            }
            S.Events.Clear();
        }

        void RecordFrames(float dt)
        {
            if (S.State != MatchState.Play) return;
            _recTimer += dt;
            if (_recTimer < 0.05f) return;
            _recTimer = 0;
            var arr = new float[S.Players.Count * 6];
            for (int i = 0; i < S.Players.Count; i++)
            {
                var p = S.Players[i];
                arr[i * 6 + 0] = p.Pos2.X; arr[i * 6 + 1] = p.Pos2.Y;
                arr[i * 6 + 2] = p.Face; arr[i * 6 + 3] = p.Num;
                arr[i * 6 + 4] = p.Team; arr[i * 6 + 5] = p.IsGk ? 1 : 0;
            }
            _frames.Add(arr);
            _frameBalls.Add(new[] { S.Ball, new Vector2(S.BallZ, 0) });
            if (_frames.Count > 110) { _frames.RemoveAt(0); _frameBalls.RemoveAt(0); }
        }

        void StartReplay()
        {
            if (_frames.Count < 8) return;
            _replayIdx = 0; _replayT = 0; _replayOn = false;
            _replayStart = (float)Time.GetTicksMsec() / 1000f + 1.3f;
        }

        void UpdateReplay(float dt)
        {
            if (_replayIdx < 0 || _frames.Count == 0) return;
            float now = (float)Time.GetTicksMsec() / 1000f;
            if (now < _replayStart) return;
            _replayOn = true;
            _replayT += dt;
            _replayIdx = (int)(_replayT * 0.55f * 20f);
            if (_replayIdx >= _frames.Count) { _replayIdx = -1; _replayOn = false; }
        }

        void UpdateCamera(float dt)
        {
            if (S == null) return;
            float target = MathF.Max(_vp.X / 46f, _vp.Y / 27f);
            _zoom = Mathf.Lerp(_zoom, target, Mathf.Min(1, dt * 4));
            var owner = S.BallOwner >= 0 ? S.Players[S.BallOwner] : null;
            var focus = owner != null ? owner.Pos2 + owner.Vel * 0.35f : S.Ball + S.BallVel * 0.22f;
            var size = _vp / _zoom;
            float minX = -6 + size.X / 2, maxX = Sim.W + 6 - size.X / 2;
            float minY = -6 + size.Y / 2, maxY = Sim.H + 6 - size.Y / 2;
            if (minX > maxX) minX = maxX = Sim.W / 2;
            if (minY > maxY) minY = maxY = Sim.H / 2;
            focus.X = Math.Clamp(focus.X, minX, maxX);
            focus.Y = Math.Clamp(focus.Y, minY, maxY);
            _cam = _cam.Lerp(focus, Mathf.Min(1, dt * 5.2f));
        }

        // ---------- coordinate helpers ----------
        Vector2 ToScreen(Vector2 w) => (w - _cam) * _zoom + _vp / 2 + ShakeOffset();
        float Px(float meters) => meters * _zoom;
        Vector2 ShakeOffset() => _shake <= 0 ? Vector2.Zero : new Vector2((float)GD.RandRange(-1, 1), (float)GD.RandRange(-1, 1)) * _shake * 8;

        public override void _Draw()
        {
            if (S == null) return;
            DrawRect(new Rect2(0, 0, _vp.X, _vp.Y), Color.FromHtml("05080f"));
            DrawPitch();
            bool replay = _replayOn && _replayIdx >= 0 && _replayIdx < _frames.Count;
            if (replay) DrawReplayFrame(); else DrawLive();
            if (ShowHud) DrawHud();
            if (_flash > 0) DrawRect(new Rect2(0, 0, _vp.X, _vp.Y), new Color(1, 1, 1, _flash * 0.5f));
        }

        void DrawPitch()
        {
            var tl = ToScreen(Vector2.Zero);
            var br = ToScreen(new Vector2(Sim.W, Sim.H));
            DrawRect(new Rect2(tl - new Vector2(Px(14), Px(14)), br - tl + new Vector2(Px(28), Px(28))), Color.FromHtml("07130a"));
            DrawRect(new Rect2(tl, br - tl), Color.FromHtml("1a6f38"));
            int stripes = 14;
            float sw = Sim.W / stripes;
            for (int i = 0; i < stripes; i += 2)
            {
                var a = ToScreen(new Vector2(i * sw, 0));
                var b = ToScreen(new Vector2((i + 1) * sw, Sim.H));
                DrawRect(new Rect2(a, b - a), new Color(1, 1, 1, 0.045f));
            }
            var line = new Color(1, 1, 1, 0.82f);
            float lw = MathF.Max(1.2f, Px(0.14f));
            DrawLine(ToScreen(new Vector2(0, 0)), ToScreen(new Vector2(Sim.W, 0)), line, lw);
            DrawLine(ToScreen(new Vector2(Sim.W, 0)), ToScreen(new Vector2(Sim.W, Sim.H)), line, lw);
            DrawLine(ToScreen(new Vector2(Sim.W, Sim.H)), ToScreen(new Vector2(0, Sim.H)), line, lw);
            DrawLine(ToScreen(new Vector2(0, Sim.H)), ToScreen(new Vector2(0, 0)), line, lw);
            DrawLine(ToScreen(new Vector2(Sim.W / 2, 0)), ToScreen(new Vector2(Sim.W / 2, Sim.H)), line, lw);
            DrawArc(ToScreen(new Vector2(Sim.W / 2, Sim.H / 2)), Px(Sim.CenterR), 0, Mathf.Tau, 48, line, lw);
            DrawCircle(ToScreen(new Vector2(Sim.W / 2, Sim.H / 2)), MathF.Max(1f, Px(0.22f)), line);
            float bh = Sim.BoxH / 2, sh = Sim.SixH / 2;
            Box(new Vector2(0, Sim.H / 2 - bh), new Vector2(Sim.BoxW, bh * 2), line, lw);
            Box(new Vector2(Sim.W - Sim.BoxW, Sim.H / 2 - bh), new Vector2(Sim.BoxW, bh * 2), line, lw);
            Box(new Vector2(0, Sim.H / 2 - sh), new Vector2(Sim.SixW, sh * 2), line, lw);
            Box(new Vector2(Sim.W - Sim.SixW, Sim.H / 2 - sh), new Vector2(Sim.SixW, sh * 2), line, lw);
            DrawCircle(ToScreen(new Vector2(11, Sim.H / 2)), MathF.Max(1f, Px(0.2f)), line);
            DrawCircle(ToScreen(new Vector2(Sim.W - 11, Sim.H / 2)), MathF.Max(1f, Px(0.2f)), line);
            DrawArc(ToScreen(new Vector2(11, Sim.H / 2)), Px(9.15f), -0.93f, 0.93f, 24, line, lw);
            DrawArc(ToScreen(new Vector2(Sim.W - 11, Sim.H / 2)), Px(9.15f), Mathf.Pi - 0.93f, Mathf.Pi + 0.93f, 24, line, lw);
            DrawGoal(0); DrawGoal(1);
        }

        void Box(Vector2 pos, Vector2 size, Color c, float w)
        {
            var a = ToScreen(pos);
            var b = ToScreen(pos + size);
            DrawRect(new Rect2(a, b - a), c, false, w);
        }

        void DrawGoal(int side)
        {
            float y0 = Sim.H / 2 - Sim.GoalW / 2;
            float x = side == 0 ? 0 : Sim.W;
            float dir = side == 0 ? -1 : 1;
            var net = new Color(1, 1, 1, 0.30f);
            var a = ToScreen(new Vector2(MathF.Min(x, x + dir * 2.4f), y0));
            var b = ToScreen(new Vector2(MathF.Max(x, x + dir * 2.4f), y0 + Sim.GoalW));
            DrawRect(new Rect2(a, b - a), new Color(0, 0, 0, 0.42f));
            float lw = MathF.Max(1f, Px(0.05f));
            for (int i = 0; i <= 8; i++)
            {
                float y = y0 + Sim.GoalW / 8 * i;
                DrawLine(ToScreen(new Vector2(x, y)), ToScreen(new Vector2(x + dir * 2.4f, y)), net, lw);
            }
            for (int j = 0; j <= 4; j++)
            {
                float xx = x + dir * (2.4f / 4) * j;
                DrawLine(ToScreen(new Vector2(xx, y0)), ToScreen(new Vector2(xx, y0 + Sim.GoalW)), net, lw);
            }
            var frame = new Color(0.96f, 0.97f, 1f);
            float fw = MathF.Max(1.5f, Px(0.18f));
            DrawLine(ToScreen(new Vector2(x, y0)), ToScreen(new Vector2(x + dir * 2.4f, y0)), frame, fw);
            DrawLine(ToScreen(new Vector2(x, y0 + Sim.GoalW)), ToScreen(new Vector2(x + dir * 2.4f, y0 + Sim.GoalW)), frame, fw);
            DrawLine(ToScreen(new Vector2(x + dir * 2.4f, y0)), ToScreen(new Vector2(x + dir * 2.4f, y0 + Sim.GoalW)), frame, fw);
        }

        void DrawLive()
        {
            foreach (var p in S.Players) DrawPlayer(p, p.Id == S.CtrlId && p.Team == S.UserTeam);
            float sp = S.BallVel.Length();
            if (sp > 5 && S.BallOwner < 0) { _trail.Add(S.Ball); if (_trail.Count > 9) _trail.RemoveAt(0); }
            else if (_trail.Count > 0) _trail.RemoveAt(0);
            for (int i = 0; i < _trail.Count; i++)
            {
                float a = (i + 1f) / _trail.Count;
                DrawCircle(ToScreen(_trail[i]), Px(0.20f) * a, new Color(1, 1, 1, 0.22f * a));
            }
            DrawBall(S.Ball, S.BallZ, S.BallSpin);
        }

        void DrawReplayFrame()
        {
            var fr = _frames[_replayIdx];
            var ballInfo = _frameBalls[_replayIdx];
            int n = fr.Length / 6;
            for (int i = 0; i < n && i < S.Players.Count; i++)
                DrawPlayerRaw(new Vector2(fr[i * 6], fr[i * 6 + 1]), fr[i * 6 + 2], (int)fr[i * 6 + 3], (int)fr[i * 6 + 4], fr[i * 6 + 5] > 0.5f, false, 100, S.Players[i]);
            DrawBall(ballInfo[0], ballInfo[1].X, 0);
        }

        void DrawPlayer(Player p, bool ctrl) => DrawPlayerRaw(p.Pos2, p.Face, p.Num, p.Team, p.IsGk, ctrl, p.Stamina, p);

        void DrawPlayerRaw(Vector2 pos, float face, int num, int team, bool gk, bool ctrl, float stamina, Player p)
        {
            var ta = team == 0 ? S.TeamA : S.TeamB;
            Color kit = gk ? ta.Gk : ta.C1;
            Color trim = gk ? ta.Gk2 : ta.C2;
            Color numCol = gk ? Colors.White : ta.Text;
            float r = Px(0.85f);
            var sp = ToScreen(pos);
            // soft shadow
            DrawSetTransform(sp + new Vector2(r * 0.24f, r * 0.36f), 0, new Vector2(1, 0.78f));
            DrawCircle(Vector2.Zero, r * 1.16f, new Color(0.01f, 0.07f, 0.04f, 0.32f));
            DrawSetTransform(sp + new Vector2(r * 0.24f, r * 0.36f), 0, new Vector2(1, 0.78f));
            DrawCircle(Vector2.Zero, r * 1.6f, new Color(0.01f, 0.07f, 0.04f, 0.12f));
            // body
            DrawSetTransform(sp, face, Vector2.One);
            DrawRect(new Rect2(-r * 1.0f, -r * 0.58f, r * 0.95f, r * 1.16f), Darken(kit, 0.55f));
            DrawCircle(Vector2.Zero, r, kit);
            DrawArc(Vector2.Zero, r * 0.98f, 0, Mathf.Tau, 26, trim, MathF.Max(1.2f, r * 0.14f));
            DrawCircle(new Vector2(0, -r * 0.88f), r * 0.26f, trim);
            DrawCircle(new Vector2(0, r * 0.88f), r * 0.26f, trim);
            if (gk)
            {
                DrawCircle(new Vector2(0, -r * 1.14f), r * 0.22f, Color.FromHtml("ff9a3d"));
                DrawCircle(new Vector2(0, r * 1.14f), r * 0.22f, Color.FromHtml("ff9a3d"));
            }
            DrawCircle(new Vector2(r * 0.30f, 0), r * 0.36f, Color.FromHtml("2a1810"));
            DrawCircle(new Vector2(r * 0.40f, 0), r * 0.27f, Color.FromHtml("e8b892"));
            DrawColoredPolygon(new[] {
                new Vector2(r * 1.26f, 0), new Vector2(r * 1.0f, -r * 0.20f), new Vector2(r * 1.0f, r * 0.20f)
            }, new Color(1, 1, 1, 0.78f));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            // number upright, screen space
            var numPos = sp + new Vector2(-MathF.Cos(face) * r * 0.74f, -MathF.Sin(face) * r * 0.74f);
            int fs = Math.Max(9, (int)(r * 0.62f));
            DrawString(Font, new Vector2(numPos.X - r, numPos.Y + fs * 0.36f), num.ToString(), HorizontalAlignment.Center, r * 2, fs, numCol);

            if (ctrl)
            {
                DrawArc(sp, r * 1.52f, 0, Mathf.Tau, 28, new Color(0, 0, 0, 0.42f), MathF.Max(1.5f, r * 0.2f));
                float st = stamina / 100f;
                DrawArc(sp, r * 1.52f, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * st, 28,
                    st > 0.45f ? Color.FromHtml("ffd400") : Color.FromHtml("ff6b4a"), MathF.Max(1.5f, r * 0.2f));
                DrawColoredPolygon(new[] {
                    sp + new Vector2(0, -r * 2.45f),
                    sp + new Vector2(-r * 0.5f, -r * 2.45f - r * 0.6f),
                    sp + new Vector2(r * 0.5f, -r * 2.45f - r * 0.6f)
                }, Color.FromHtml("ffd400"));
            }
        }

        void DrawBall(Vector2 pos, float z, float spin)
        {
            var sp = ToScreen(pos);
            float r = MathF.Max(3.2f, Px(0.20f));
            DrawSetTransform(sp + new Vector2(r * 0.3f, r * 0.45f), 0, new Vector2(1, 0.8f));
            DrawCircle(Vector2.Zero, r, new Color(0, 0, 0, 0.32f));
            DrawSetTransform(sp + new Vector2(0, -z * 0.55f * _zoom), 0, Vector2.One);
            DrawCircle(Vector2.Zero, r, Colors.White);
            float t = (float)Time.GetTicksMsec() / 600f;
            for (int i = 0; i < 3; i++)
            {
                float a = t + i * 2.1f;
                DrawCircle(new Vector2(MathF.Cos(a) * r * 0.42f, MathF.Sin(a) * r * 0.42f), r * 0.26f, Color.FromHtml("1a2233"));
            }
            if (MathF.Abs(spin) > 0.25f)
                DrawArc(Vector2.Zero, r * 1.5f, t * 2f, t * 2f + 1.1f, 12, new Color(1f, 0.83f, 0f, 0.85f), MathF.Max(1.2f, r * 0.22f));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }

        static Color Darken(Color c, float k) => new(c.R * k, c.G * k, c.B * k, 1f);

        void DrawHud()
        {
            float w = MathF.Min(320, _vp.X * 0.42f), h = 52;
            var box = new Rect2(_vp.X / 2 - w / 2, 10, w, h);
            DrawRect(box, new Color(0.02f, 0.04f, 0.09f, 0.82f));
            DrawRect(box, new Color(1, 1, 1, 0.12f), false, 1.5f);
            DrawString(Font, new Vector2(box.Position.X + 12, box.Position.Y + 34), S.TeamA.Short, HorizontalAlignment.Left, w * 0.3f, 18, Colors.White);
            DrawString(Font, new Vector2(box.Position.X + w * 0.7f - 12, box.Position.Y + 34), S.TeamB.Short, HorizontalAlignment.Right, w * 0.3f, 18, Colors.White);
            DrawString(Font, new Vector2(box.Position.X + w / 2 - 60, box.Position.Y + 32), $"{S.Score[0]} - {S.Score[1]}", HorizontalAlignment.Center, 120, 20, Color.FromHtml("ffd400"));
            float t = MathF.Min(S.T, S.Cfg.Length);
            DrawString(Font, new Vector2(box.Position.X + w / 2 - 60, box.Position.Y + 48), $"{(int)(t / 60):00}:{(int)(t % 60):00}", HorizontalAlignment.Center, 120, 11, new Color(1, 1, 1, 0.55f));

            if (_replayOn)
            {
                var rb = new Rect2(_vp.X / 2 - 72, 68, 144, 30);
                DrawRect(rb, new Color(0.02f, 0.04f, 0.09f, 0.8f));
                DrawRect(rb, new Color(1, 0.83f, 0, 0.5f), false, 1.5f);
                DrawString(Font, new Vector2(rb.Position.X, rb.Position.Y + 21), "إعادة الهدف", HorizontalAlignment.Center, 144, 15, Color.FromHtml("ffd400"));
            }
            if (S.State == MatchState.Goal && S.StateT > 0.6f)
            {
                DrawRect(new Rect2(0, _vp.Y / 2 - 64, _vp.X, 128), new Color(0, 0, 0, 0.35f));
                DrawString(Font, new Vector2(0, _vp.Y / 2 + 8), "هدف!", HorizontalAlignment.Center, _vp.X, 68, Color.FromHtml("ffd400"));
                if (S.Scorers.Count > 0)
                    DrawString(Font, new Vector2(0, _vp.Y / 2 + 40), S.Scorers[^1].Name, HorizontalAlignment.Center, _vp.X, 20, Colors.White);
            }
        }
    }
}
