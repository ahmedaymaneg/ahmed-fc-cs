using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public partial class Sim
    {
        public bool Finished => State == MatchState.FullTime;

        public void Step(float dt)
        {
            dt = MathF.Min(dt, 0.05f);
            T += dt;
            if (State == MatchState.FullTime) return;

            if (State == MatchState.Goal)
            {
                StateT -= dt;
                UpdateBall(dt);
                if (StateT <= 0) Kickoff(1 - GoalBy);
                return;
            }
            if (State == MatchState.Kickoff)
            {
                StateT -= dt;
                foreach (var p in Players) p.Vel *= 0.9f;
                if (StateT <= 0)
                {
                    State = MatchState.Play;
                    Player st = null;
                    foreach (var p in Players) if (p.Team == KickTeam && p.Role == "FW" && !p.IsGk) { st = p; break; }
                    if (st != null)
                    {
                        var mate = BestPass(st, true);
                        if (mate != null) Kick(st, mate.Pos2, 12f);
                    }
                }
                return;
            }
            if (State == MatchState.Restart)
            {
                StateT -= dt;
                foreach (var p in Players) p.Vel *= 0.85f;
                if (StateT <= 0) EndRestart();
                return;
            }
            if (State == MatchState.SetPiece)
            {
                StateT -= dt;
                foreach (var p in Players) p.Vel *= 0.85f;
                if (StateT <= 0) RunSetPiece();
                return;
            }

            if (T >= Cfg.Length)
            {
                State = MatchState.FullTime;
                Events.Add("whistle_long");
                return;
            }

            PrepareAi();
            foreach (var p in Players)
            {
                p.Cd = MathF.Max(0, p.Cd - dt);
                p.TackleCd = MathF.Max(0, p.TackleCd - dt);
                p.HoldCd = MathF.Max(0, p.HoldCd - dt);
                p.SaveCd = MathF.Max(0, p.SaveCd - dt);
                if (UserActive && p.Id == CtrlId && p.Team == UserTeam && !p.IsGk) UserStep(p, dt);
                else AiStep(p, dt);
            }
            Separate();
            UpdateBall(dt);

            if (BallOwner < 0 && BallZ < 1.4f)
            {
                Player cand = null; float bd = 1.05f;
                foreach (var p in Players)
                {
                    if (p.HoldCd > 0 || p.Cd > 0) continue;
                    float d = (p.Pos2 - Ball).Length();
                    if (d < bd) { bd = d; cand = p; }
                }
                if (cand != null) Gain(cand);
            }

            if (BallOwner >= 0)
            {
                var ow = Players[BallOwner];
                PossTeam = ow.Team;
                Stats.Poss[ow.Team] += dt;
                LastPossTeam = ow.Team;
                if (UserActive && ow.Team == UserTeam && ow.Id != CtrlId && !ow.IsGk) CtrlId = ow.Id;
            }
            else
            {
                PossTeam = -1;
                if (LastTeam == 0 || LastTeam == 1) { Stats.Poss[LastTeam] += dt; LastPossTeam = LastTeam; }
            }

            if (CheckGoal()) return;
            if (OutOfPlay()) return;
        }

        void UpdateBall(float dt)
        {
            if (BallOwner >= 0)
            {
                var o = Players[BallOwner];
                var f = new Vector2(MathF.Cos(o.Face), MathF.Sin(o.Face));
                Ball = o.Pos2 + f * 0.78f;
                BallZ = BallR;
                BallVel = o.Vel;
                return;
            }
            float sp = BallVel.Length();
            if (sp > 0.001f)
            {
                var acc = new Vector2(-BallSpin * BallVel.Y * 0.06f, BallSpin * BallVel.X * 0.06f);
                BallVel += acc * dt;
            }
            float drag = BallZ > BallR + 0.05f ? 0.10f : 0.62f;
            BallVel *= MathF.Exp(-drag * dt);
            Ball += BallVel * dt;
            if (BallZ > BallR || BallVZ > 0)
            {
                BallVZ -= Gravity * dt;
                BallZ += BallVZ * dt;
                if (BallZ <= BallR)
                {
                    BallZ = BallR;
                    if (MathF.Abs(BallVZ) > 1.6f) { BallVZ = -BallVZ * 0.48f; Events.Add("bounce"); }
                    else BallVZ = 0;
                }
            }
            BallSpin *= MathF.Exp(-1.6f * dt);
            float s2 = BallVel.Length();
            if (s2 > 42f) BallVel *= 42f / s2;
        }

        void Separate()
        {
            for (int i = 0; i < Players.Count; i++)
                for (int j = i + 1; j < Players.Count; j++)
                {
                    var a = Players[i]; var b = Players[j];
                    var d = b.Pos2 - a.Pos2;
                    float len = d.Length();
                    float min = PlayerR * 2;
                    if (len > 0.0001f && len < min)
                    {
                        var n = d / len;
                        float push = (min - len) * 0.5f;
                        a.Pos2 -= n * push; b.Pos2 += n * push;
                    }
                }
        }

        public void TackleAttempt(Player p, Player owner)
        {
            float baseChance = Diff.Tackle * (0.68f + p.Defend / 100f * 0.62f);
            float ang = MathF.Atan2(p.Pos2.Y - owner.Pos2.Y, p.Pos2.X - owner.Pos2.X);
            float behind = MathF.Cos(ang - owner.Face) < -0.2f ? 0.75f : 1f;
            p.TackleCd = 0.55f;
            Stats.Tackles[p.Team]++;
            p.Tackles++;
            Events.Add("tackle");
            if (GD.Randf() < baseChance * behind)
            {
                var n = owner.Pos2 - p.Pos2;
                float d = MathF.Max(0.001f, n.Length());
                BallOwner = -1;
                BallVel = n / d * 4f + new Vector2(Rand(-2, 2), Rand(-2, 2));
                BallZ = BallR;
                LastTeam = p.Team; LastTouch = p.Id;
                owner.Cd = 0.5f;
                p.HoldCd = 0.12f;
            }
            else
            {
                owner.Cd = 0.2f;
                if (GD.Randf() < 0.12f)
                {
                    Stats.Fouls[p.Team]++;
                    float defGoalX = owner.Team == 0 ? 0 : W;
                    bool inBox = MathF.Abs(owner.Pos2.X - defGoalX) < BoxW && MathF.Abs(owner.Pos2.Y - H / 2) < BoxH / 2;
                    if (inBox) Penalty(owner.Team);
                    else FreeKick(owner.Team, new Vector2(Math.Clamp(owner.Pos2.X, 2, W - 2), Math.Clamp(owner.Pos2.Y, 2, H - 2)));
                }
            }
        }

        bool CheckGoal()
        {
            if (Ball.X > -BallR && Ball.X < W + BallR) return false;
            float yc = MathF.Abs(Ball.Y - H / 2);
            if (yc < GoalW / 2 - 0.05f && BallZ < GoalH - 0.05f)
            {
                int team = Ball.X < 0 ? 1 : 0;
                Goal(team);
                return true;
            }
            return false;
        }

        bool OutOfPlay()
        {
            if (Ball.Y < -BallR || Ball.Y > H + BallR)
            {
                int toTeam = 1 - (LastTeam < 0 ? 0 : LastTeam);
                Restart("throw", toTeam, new Vector2(Math.Clamp(Ball.X, 2, W - 2), Ball.Y < 0 ? 0.6f : H - 0.6f));
                return true;
            }
            if (Ball.X < -BallR || Ball.X > W + BallR)
            {
                int attacker = Ball.X < 0 ? 1 : 0;
                int defender = 1 - attacker;
                if (LastTeam == defender)
                {
                    Stats.Corners[attacker]++;
                    Restart("corner", attacker, new Vector2(Ball.X < 0 ? 0.8f : W - 0.8f, Ball.Y < H / 2 ? 0.8f : H - 0.8f));
                }
                else Restart("goalkick", defender, new Vector2(Ball.X < 0 ? 5.5f : W - 5.5f, H / 2));
                return true;
            }
            return false;
        }

        public void Restart(string type, int team, Vector2 spot)
        {
            State = MatchState.Restart;
            StateT = type == "corner" ? 1.5f : 1.1f;
            RestartInfoCur = new RestartInfo { Type = type, Team = team, Spot = spot };
            Ball = spot; BallZ = BallR; BallVel = Vector2.Zero; BallVZ = 0; BallOwner = -1; BallSpin = 0; LastTeam = -1;
            foreach (var p in Players)
            {
                p.Vel = Vector2.Zero;
                if (p.Team == team && !p.IsGk && (p.Home - spot).Length() > 34) { p.Pos2 = p.Home; }
            }
            Events.Add("whistle_soft");
        }

        void EndRestart()
        {
            var r = RestartInfoCur;
            if (r == null) { State = MatchState.Play; return; }
            Player taker = null; float bd = 1e9f;
            foreach (var p in Players)
            {
                if (p.Team != r.Team || p.IsGk) continue;
                float d = (p.Pos2 - r.Spot).Length();
                if (d < bd) { bd = d; taker = p; }
            }
            if (taker != null)
            {
                taker.Pos2 = new Vector2(r.Spot.X - (r.Team == 0 ? 0.8f : -0.8f), r.Spot.Y);
                if (r.Type == "corner")
                {
                    float gx = r.Team == 0 ? W - 6 : 6;
                    float gy = H / 2 + Rand(-6, 6);
                    Kick(taker, new Vector2(gx, gy), 17f, 6.5f);
                }
                else if (r.Type == "goalkick")
                {
                    float tx = r.Team == 0 ? 52 : 53, ty = Rand(14, 54);
                    Kick(taker, new Vector2(tx, ty), 20f, 7f);
                }
                else
                {
                    var mate = BestPass(taker, true);
                    if (mate != null) Kick(taker, mate.Pos2, 15f);
                }
                LastTeam = r.Team;
                LastTouch = taker.Id;
            }
            RestartInfoCur = null;
            State = MatchState.Play;
        }

        public void SetPiece(string type, int team, Vector2 spot)
        {
            State = MatchState.SetPiece;
            StateT = type == "penalty" ? 2.2f : 1.6f;
            SetPieceInfo = new RestartInfo { Type = type, Team = team, Spot = spot };
            Ball = spot; BallZ = BallR; BallVel = Vector2.Zero; BallVZ = 0; BallOwner = -1; BallSpin = 0;
            Events.Add("whistle");
            if (type == "penalty")
            {
                foreach (var p in Players)
                {
                    if (p.IsGk) { p.Pos2 = new Vector2(p.Team == 0 ? 1.2f : W - 1.2f, H / 2); }
                    else if (p.Team != team && MathF.Abs(p.Pos2.X - spot.X) < 20)
                        p.Pos2 = new Vector2(p.Team == 0 ? 12 : W - 12, H / 2 + (p.Pos2.Y - H / 2) * 1.4f);
                }
            }
        }

        public void FreeKick(int team, Vector2 spot) => SetPiece("freekick", team, spot);
        public void Penalty(int team) => SetPiece("penalty", team, new Vector2(team == 0 ? W - 11 : 11, H / 2));

        void RunSetPiece()
        {
            var sp = SetPieceInfo;
            if (sp == null) { State = MatchState.Play; return; }
            var cands = Players.FindAll(p => p.Team == sp.Team && !p.IsGk);
            cands.Sort((a, b) => (b.Pass + b.Shoot) - (a.Pass + a.Shoot));
            if (cands.Count == 0) { State = MatchState.Play; return; }
            var taker = cands[0];
            taker.Pos2 = new Vector2(sp.Spot.X - (sp.Team == 0 ? 0.9f : -0.9f), sp.Spot.Y);
            float gx = sp.Team == 0 ? W + 0.8f : -0.8f;
            float d = new Vector2(gx - sp.Spot.X, H / 2 - sp.Spot.Y).Length();
            if (sp.Type == "penalty")
            {
                float py = H / 2 + Rand(-1, 1) * 2.6f;
                Kick(taker, new Vector2(gx, py), 26f, 0.4f, Rand(-0.3f, 0.3f));
                Stats.Shots[sp.Team]++; Stats.OnTarget[sp.Team]++;
                Events.Add("kick_hard");
            }
            else if (sp.Type == "freekick")
            {
                if (d < 30)
                {
                    float fy = H / 2 + Rand(-1, 1) * 2.2f;
                    Kick(taker, new Vector2(gx, fy), 24f, 2.2f, Rand(-1.4f, 1.4f));
                    Stats.Shots[sp.Team]++; Stats.OnTarget[sp.Team]++;
                    Events.Add("kick_hard");
                }
                else
                {
                    float boxX = sp.Team == 0 ? W - 12 : 12;
                    float boxY = H / 2 + Rand(-6, 6);
                    Kick(taker, new Vector2(boxX, boxY), 19f, 7.5f);
                    Events.Add("kick");
                }
            }
            SetPieceInfo = null;
            State = MatchState.Play;
        }

        public bool Sub(int team, int outId, int inId)
        {
            if (outId < 0 || outId >= Players.Count) return false;
            var outP = Players[outId];
            var bench = Bench[team];
            int bi = bench.FindIndex(p => p.Id == inId);
            if (bi < 0 || outP.Team != team || outP.IsGk) return false;
            var inp = bench[bi];
            bench.RemoveAt(bi);
            inp.Team = team; inp.Pos2 = outP.Pos2; inp.Home = outP.Home; inp.Vel = Vector2.Zero;
            inp.Id = outP.Id; inp.IsGk = false; inp.Stamina = MathF.Min(100, inp.Stamina + 25); inp.OnPitch = true;
            Players[outP.Id] = inp;
            SubsUsed[team]++;
            if (CtrlId == outP.Id) CtrlId = inp.Id;
            Events.Add("switch");
            return true;
        }

        public bool ThroughBall(Player from)
        {
            int dir = from.Team == 0 ? 1 : -1;
            Player best = null; float bs = -1e9f;
            foreach (var m in Players)
            {
                if (m.Team != from.Team || m.Id == from.Id || m.IsGk) continue;
                float ahead = (m.Pos2.X - from.Pos2.X) * dir;
                if (ahead < 2) continue;
                float nearOpp = 99;
                foreach (var q in Players)
                {
                    if (q.Team == m.Team) continue;
                    float dd = (q.Pos2 - new Vector2(m.Pos2.X + dir * 6, m.Pos2.Y)).Length();
                    if (dd < nearOpp) nearOpp = dd;
                }
                float sc = ahead * 0.5f + MathF.Min(nearOpp, 18) * 1.1f - (m.Pos2 - from.Pos2).Length() * 0.08f;
                if (sc > bs) { bs = sc; best = m; }
            }
            if (best == null) return false;
            var target = new Vector2(best.Pos2.X + dir * 9, best.Pos2.Y) + best.Vel * 0.4f;
            float d = (target - from.Pos2).Length();
            Kick(from, target, Math.Clamp(d * 1.15f, 13, 22));
            Stats.Passes[from.Team]++; from.Passes++;
            Events.Add("kick");
            return true;
        }

        public bool LobPass(Player from, Player mate = null)
        {
            var m = mate ?? BestPass(from, false);
            if (m == null) return false;
            float d = (m.Pos2 - from.Pos2).Length();
            Kick(from, m.Pos2 + m.Vel * 0.25f, Math.Clamp(d * 0.95f, 10, 20), 8.5f);
            Stats.Passes[from.Team]++; from.Passes++;
            Events.Add("kick");
            return true;
        }

        public bool FinesseShot(Player p, float power)
        {
            float gx = p.Team == 0 ? W + 0.8f : -0.8f;
            int side = p.Pos2.Y > H / 2 ? -1 : 1;
            float aimY = H / 2 + side * (GoalW * 0.42f);
            float acc = 0.35f + p.Shoot / 100f * 0.55f;
            aimY += Rand(-1, 1) * (1 - acc) * 4;
            float d = new Vector2(gx - p.Pos2.X, aimY - p.Pos2.Y).Length();
            if (d > 30) return false;
            Kick(p, new Vector2(gx, aimY), 17f + power * 8f, 1.0f, side * 1.6f);
            Stats.Shots[p.Team]++;
            if (MathF.Abs(aimY - H / 2) < GoalW / 2) Stats.OnTarget[p.Team]++;
            Events.Add("kick");
            p.Cd = 0.3f;
            return true;
        }

        public void ShootAi(Player p, float power, float accuracy)
        {
            float goalX = p.Team == 0 ? W + 0.6f : -0.6f;
            float aimY = H / 2 + Rand(-1, 1) * (GoalW * 0.62f);
            aimY += (1 - accuracy) * Rand(-6, 6);
            float d = new Vector2(goalX - p.Pos2.X, aimY - p.Pos2.Y).Length();
            if (d > 36) return;
            Kick(p, new Vector2(goalX, aimY), 22f + power * 13f, power > 0.7f ? 1.4f : 0f, Rand(-0.5f, 0.5f));
            Stats.Shots[p.Team]++;
            if (MathF.Abs(aimY - H / 2) < GoalW / 2) Stats.OnTarget[p.Team]++;
            Events.Add("kick_hard");
            p.Cd = 0.34f;
        }

        void UserStep(Player p, float dt)
        {
            var inp = Input;
            float mag = inp.Move.Length();
            bool sprint = inp.Sprint && p.Stamina > 8;
            if (mag > 0.12f)
            {
                float max = (sprint ? 7.55f : 5.35f) * (0.84f + p.Pace / 100f * 0.34f) * 1.03f;
                var dir = inp.Move / mag;
                var want = dir * (max * MathF.Min(1, mag));
                var dv = want - p.Vel;
                float dl = dv.Length(), maxA = 34f * dt;
                if (dl > maxA && dl > 0) dv *= maxA / dl;
                p.Vel += dv;
                p.Face = MathF.Atan2(dir.Y, dir.X);
                p.Stamina = Math.Clamp(p.Stamina + (sprint ? -8f : 3f) * dt, 10, 100);
            }
            else
            {
                p.Vel *= MathF.Exp(-8 * dt);
                p.Stamina = Math.Clamp(p.Stamina + 6 * dt, 10, 100);
            }
            p.Pos2 += p.Vel * dt;
            p.Pos2 = new Vector2(Math.Clamp(p.Pos2.X, -2, W + 2), Math.Clamp(p.Pos2.Y, -2, H + 2));

            bool hasBall = BallOwner == p.Id;
            if (inp.Through) { inp.Through = false; if (hasBall && p.Cd <= 0) ThroughBall(p); }
            if (inp.Lob) { inp.Lob = false; if (hasBall && p.Cd <= 0) LobPass(p); }
            if (inp.Finesse > 0)
            {
                float fw = Math.Clamp(inp.Finesse, 0.25f, 1f);
                inp.Finesse = 0;
                if (hasBall && p.Cd <= 0) FinesseShot(p, fw);
            }
            if (inp.Pass)
            {
                inp.Pass = false;
                if (hasBall && p.Cd <= 0)
                {
                    var mate = AimPass(p);
                    if (mate != null)
                    {
                        float d = (mate.Pos2 - p.Pos2).Length();
                        Kick(p, mate.Pos2 + mate.Vel * 0.18f, Math.Clamp(d * 1.35f, 11, 24), d > 22 ? 3.2f : 0f);
                        Stats.Passes[p.Team]++; p.Passes++;
                        Events.Add("kick");
                    }
                }
                else if (!hasBall) { CtrlId = PickCtrl(); Events.Add("switch"); }
            }
            if (inp.ShootRelease > 0 && hasBall && p.Cd <= 0)
            {
                float pw = Math.Clamp(inp.ShootRelease, 0.25f, 1f);
                inp.ShootRelease = 0;
                float gy = H / 2 + Rand(-1, 1) * (GoalW * 0.42f) * (1.15f - pw);
                float gx = p.Team == 0 ? W + 1 : -1;
                float dist = new Vector2(gx - p.Pos2.X, gy - p.Pos2.Y).Length();
                if (dist < 34)
                {
                    Kick(p, new Vector2(gx, gy), 21f + pw * 15f, pw > 0.75f ? 1.6f : 0f, Rand(-0.4f, 0.4f));
                    Stats.Shots[p.Team]++;
                    if (MathF.Abs(gy - H / 2) < GoalW / 2) Stats.OnTarget[p.Team]++;
                    Events.Add("kick_hard");
                    p.Cd = 0.3f;
                }
            }
            if (inp.Switch)
            {
                inp.Switch = false;
                int cur = CtrlId;
                Player best = null; float bd = 1e9f;
                foreach (var q in Players)
                {
                    if (q.Team != UserTeam || q.IsGk || q.Id == cur) continue;
                    float d = (q.Pos2 - Ball).Length();
                    if (d < bd) { bd = d; best = q; }
                }
                if (best != null) { CtrlId = best.Id; Events.Add("switch"); }
            }
        }

        Player AimPass(Player p)
        {
            var aim = Input.Move.Length() > 0.2f ? Input.Move.Normalized() : new Vector2(MathF.Cos(p.Face), MathF.Sin(p.Face));
            float aimAngle = MathF.Atan2(aim.Y, aim.X);
            Player best = null; float bs = -1e9f;
            foreach (var m in Players)
            {
                if (m.Team != p.Team || m.Id == p.Id) continue;
                float ang = MathF.Atan2(m.Pos2.Y - p.Pos2.Y, m.Pos2.X - p.Pos2.X);
                float da = MathF.Abs(MathF.Atan2(MathF.Sin(ang - aimAngle), MathF.Cos(ang - aimAngle)));
                float d = (m.Pos2 - p.Pos2).Length();
                float s = (MathF.PI - da) * 3.2f - d * 0.16f + (m.IsGk ? -4 : 0);
                if (s > bs) { bs = s; best = m; }
            }
            return best;
        }

        public static float Rand(float a, float b) => a + GD.Randf() * (b - a);
    }
}
