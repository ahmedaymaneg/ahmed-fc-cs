using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public partial class Sim
    {
        public void PrepareAi()
        {
            if (MathF.Abs(_aiStamp - T) < 0.0001f) return;
            _aiStamp = T;
            Chase0.Clear(); Chase1.Clear();
            var a = Players.FindAll(p => p.Team == 0 && !p.IsGk);
            var b = Players.FindAll(p => p.Team == 1 && !p.IsGk);
            a.Sort((x, y) => (x.Pos2 - Ball).LengthSquared().CompareTo((y.Pos2 - Ball).LengthSquared()));
            b.Sort((x, y) => (x.Pos2 - Ball).LengthSquared().CompareTo((y.Pos2 - Ball).LengthSquared()));
            int n = Mathf.Max(1, (int)Diff.Press);
            for (int i = 0; i < Math.Min(n, a.Count); i++) Chase0.Add(a[i]);
            for (int i = 0; i < Math.Min(n, b.Count); i++) Chase1.Add(b[i]);
        }

        bool IsChaser(Player p)
        {
            var list = p.Team == 0 ? Chase0 : Chase1;
            foreach (var q in list) if (q.Id == p.Id) return true;
            return false;
        }

        void AiStep(Player p, float dt)
        {
            if (p.IsGk) { Keeper(p, dt); return; }
            float mul = Diff.Speed;
            if (BallOwner == p.Id) { WithBall(p, dt); return; }

            if (BallOwner >= 0 && Players[BallOwner].Team != p.Team)
            {
                var owner = Players[BallOwner];
                float dOwner = (owner.Pos2 - p.Pos2).Length();
                if (IsChaser(p) && dOwner < 22)
                {
                    float gx = p.Team == 0 ? 0 : W;
                    var av = new Vector2(owner.Pos2.X - gx, owner.Pos2.Y - H / 2);
                    float al = MathF.Max(0.001f, av.Length());
                    var target = owner.Pos2 + av / al * 0.5f;
                    MovePlayer(p, target, dt, 1.3f * mul);
                    if (dOwner < 1.7f && p.TackleCd <= 0) TackleAttempt(p, owner);
                    return;
                }
            }

            float dBall = (Ball - p.Pos2).Length();
            if (BallOwner < 0 && IsChaser(p))
            {
                MovePlayer(p, Ball + BallVel * 0.16f, dt, 1.35f * mul);
                return;
            }

            var home = HomeTarget(p);
            float dist = (home - p.Pos2).Length();
            float spd = dist > 12 ? 1.22f : dist > 4 ? 1f : 0.72f;
            MovePlayer(p, home, dt, spd * mul);

            if (p.Role == "FW" && BallOwner < 0 && dBall < 5 && BallZ < 2)
                MovePlayer(p, Ball, dt, 1.4f * mul);
        }

        Vector2 HomeTarget(Player p)
        {
            int attackDir = p.Team == 0 ? 1 : -1;
            bool hasPoss = PossTeam == p.Team;
            float shiftX = (Ball.X - W / 2) * (hasPoss ? 0.40f : 0.55f);
            float shiftY = (Ball.Y - H / 2) * (hasPoss ? 0.32f : 0.46f);
            float tx = p.Home.X + shiftX, ty = p.Home.Y + shiftY;
            if (hasPoss)
            {
                if (p.Role == "FW") tx += attackDir * 4.5f;
                if (p.Role == "MF") tx += attackDir * 2.2f;
            }
            else
            {
                if (p.Role == "FW") tx -= attackDir * 4f;
                if (p.Role == "DF") tx -= attackDir * 1.5f;
            }
            if (p.Role == "DF")
            {
                tx = Math.Clamp(tx, 3, W - 3);
                if (p.Team == 0) tx = MathF.Min(tx, MathF.Max(6, Ball.X + 12));
                else tx = MathF.Max(tx, MathF.Min(W - 6, Ball.X - 12));
            }
            Player near = null; float nd = 7;
            foreach (var q in Players)
            {
                if (q.Team != p.Team || q.Id == p.Id || q.IsGk) continue;
                float d = new Vector2(q.Pos2.X - tx, q.Pos2.Y - ty).Length();
                if (d < nd) { nd = d; near = q; }
            }
            if (near != null && nd < 6)
            {
                var av = new Vector2(tx - near.Pos2.X, ty - near.Pos2.Y);
                float al = MathF.Max(0.001f, av.Length());
                tx += av.X / al * (6 - nd) * 0.9f;
                ty += av.Y / al * (6 - nd) * 0.9f;
            }
            return new Vector2(Math.Clamp(tx, 1.5f, W - 1.5f), Math.Clamp(ty, 1.5f, H - 1.5f));
        }

        void Keeper(Player p, float dt)
        {
            float goalX = p.Team == 0 ? 0 : W;
            int dir = p.Team == 0 ? 1 : -1;

            if (BallOwner == p.Id)
            {
                p.Hold += dt;
                MovePlayer(p, new Vector2(goalX + dir * 2.5f, Math.Clamp(p.Pos2.Y, H / 2 - 8, H / 2 + 8)), dt, 0.6f);
                if (p.Hold > 0.75f)
                {
                    p.Hold = 0;
                    var mate = BestPass(p, false);
                    if (mate != null && GD.Randf() < 0.55f)
                    {
                        float d0 = (mate.Pos2 - p.Pos2).Length();
                        Kick(p, mate.Pos2, Math.Clamp(d0 * 1.4f, 12, 24), d0 > 24 ? 3.4f : 0f);
                        Stats.Passes[p.Team]++;
                    }
                    else
                    {
                        float tx0 = p.Team == 0 ? Rand(45, 70) : Rand(35, 60);
                        Kick(p, new Vector2(tx0, Rand(12, 56)), 24f, 7.5f);
                    }
                    Events.Add("kick");
                }
                return;
            }
            p.Hold = 0;

            bool incoming = false; float crossY = Ball.Y;
            if (BallOwner < 0)
            {
                float toLine = (goalX - Ball.X) * dir;
                float vAlong = BallVel.X * dir;
                if (vAlong > 4 && toLine > 0)
                {
                    float tHit = toLine / vAlong;
                    crossY = Ball.Y + BallVel.Y * tHit;
                    if (tHit < 0.9f && MathF.Abs(crossY - H / 2) < GoalW / 2 + 2.2f) incoming = true;
                }
            }

            if (incoming)
            {
                float ty = Math.Clamp(crossY, H / 2 - GoalW / 2 - 0.8f, H / 2 + GoalW / 2 + 0.8f);
                MovePlayer(p, new Vector2(goalX + dir * 0.7f, ty), dt, 1.55f);
                p.Face = dir > 0 ? 0 : MathF.PI;
            }
            else
            {
                bool ownPoss = BallOwner >= 0 && Players[BallOwner].Team == p.Team;
                float depth = ownPoss ? 1.2f : 1.6f;
                if (!ownPoss && MathF.Abs(Ball.X - goalX) < 26) depth = 2.4f;
                float ty = Math.Clamp(H / 2 + (Ball.Y - H / 2) * 0.42f, H / 2 - GoalW / 2 - 1.2f, H / 2 + GoalW / 2 + 1.2f);
                float dB = (Ball - p.Pos2).Length();
                if (!ownPoss && MathF.Abs(Ball.X - goalX) < 16 && MathF.Abs(Ball.Y - H / 2) < 18 && dB < 9 && BallZ < 2.5f)
                    MovePlayer(p, Ball, dt, 1.25f);
                else
                    MovePlayer(p, new Vector2(goalX + dir * depth, ty), dt, ownPoss ? 0.7f : 0.95f);
                p.Face = dir > 0 ? 0 : MathF.PI;
            }

            float d = (Ball - p.Pos2).Length();
            if (d < 2.0f && BallZ < 2.3f && BallOwner < 0)
            {
                float sp = BallVel.Length();
                if (sp > 3)
                {
                    bool towardGoal = BallVel.X * dir > 1;
                    if (towardGoal)
                    {
                        float chance = Diff.Keeper * (0.55f + MathF.Min(0.45f, sp / 60f));
                        if (GD.Randf() < chance)
                        {
                            Gain(p);
                            if (p.SaveCd <= 0) { Stats.Saves[p.Team]++; p.Saves++; p.SaveCd = 1.2f; }
                            Events.Add("save");
                            p.Cd = 0.55f;
                        }
                        else
                        {
                            var n = BallVel / sp;
                            BallVel = -n * sp * 0.35f + new Vector2(Rand(-3, 3), Rand(-4, 4));
                            BallVZ = Rand(1, 4);
                            LastTeam = p.Team; LastTouch = p.Id;
                            if (p.SaveCd <= 0) { Stats.Saves[p.Team]++; p.Saves++; p.SaveCd = 1.2f; }
                            Events.Add("save");
                        }
                    }
                    else if (sp < 12 && GD.Randf() < 0.7f) Gain(p);
                }
                else if (BallZ < 1.6f) Gain(p);
            }
        }

        void WithBall(Player p, float dt)
        {
            float mul = Diff.Speed;
            float oppDist; var opp = NearestOpp(p, out oppDist);
            float goalX = p.Team == 0 ? W : 0;
            float dGoal = new Vector2(goalX - p.Pos2.X, H / 2 - p.Pos2.Y).Length();

            p.Dec -= dt;
            if (p.Dec <= 0)
            {
                p.Dec = Diff.React * Rand(0.75f, 1.3f);
                if (dGoal < 25 && oppDist > 1.1f)
                {
                    float angle = MathF.Abs(p.Pos2.Y - H / 2);
                    if (angle < 16 || dGoal < 12)
                    {
                        if (GD.Randf() < Diff.ShootW * 0.55f)
                        {
                            ShootAi(p, Rand(0.55f, 1f), 0.55f + Diff.ShootW * 0.4f);
                            return;
                        }
                    }
                }
                var mate = BestPass(p, false);
                bool underPressure = oppDist < 2.4f;
                if (mate != null && (underPressure || GD.Randf() < 0.42f))
                {
                    float d = (mate.Pos2 - p.Pos2).Length();
                    float err = Diff.PassErr * (underPressure ? 1.3f : 1f);
                    var target = mate.Pos2 + new Vector2(Rand(-1, 1) * err * 9, Rand(-1, 1) * err * 9) + mate.Vel * 0.2f;
                    Kick(p, target, Math.Clamp(d * 1.4f, 11, 26), d > 24 ? 3.4f : 0f);
                    Stats.Passes[p.Team]++; p.Passes++;
                    Events.Add("kick");
                    p.Dec = 0.5f;
                    return;
                }
            }

            float aimX = goalX, aimY = H / 2 + (p.Pos2.Y - H / 2) * 0.35f;
            if (opp != null && oppDist < 4.5f)
            {
                var av = p.Pos2 - opp.Pos2;
                float al = MathF.Max(0.001f, av.Length());
                aimX += av.X / al * 7;
                aimY += av.Y / al * 9;
            }
            float spd = oppDist < 3 ? 1.28f : 1.05f;
            MovePlayer(p, new Vector2(aimX, aimY), dt, spd * mul);
            if (oppDist < 1.5f && GD.Randf() < 0.02f)
            {
                BallOwner = -1;
                BallVel = p.Vel * 0.8f + new Vector2(Rand(-2, 2), Rand(-2, 2));
                LastTeam = p.Team; LastTouch = p.Id;
                p.Cd = 0.3f;
            }
        }
    }
}
