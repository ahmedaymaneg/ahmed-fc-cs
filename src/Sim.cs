using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public class Player
    {
        public int Id, Team, Num;
        public string Name, Pos, Role;
        public int Pace, Shoot, Pass, Defend, Physical, Ovr;
        public Vector2 Pos2, Vel, Home;
        public float Face, Stamina = 100f, Cd, TackleCd, HoldCd, Dec, Hold;
        public bool IsGk, OnPitch = true;
        public int Goals, Assists, Tackles, Saves, Passes;
        public float Rating = 6.2f;
        public float SaveCd;
        public float Rating2 => Rating;
    }

    public class MatchStats
    {
        public int[] Shots = new int[2];
        public int[] OnTarget = new int[2];
        public int[] Saves = new int[2];
        public int[] Corners = new int[2];
        public int[] Passes = new int[2];
        public int[] Tackles = new int[2];
        public int[] Fouls = new int[2];
        public float[] Poss = new float[2];
    }

    public class Scorer
    {
        public int Team, Minute;
        public string Name, Assist;
        public int Num;
        public bool Own;
    }

    public enum MatchState { Kickoff, Play, Goal, Restart, SetPiece, FullTime }

    public class RestartInfo
    {
        public string Type;      // throw, corner, goalkick, freekick, penalty
        public int Team;
        public Vector2 Spot;
    }

    public class MatchConfig
    {
        public float Length = 240f;
        public string Difficulty = "normal";
        public string TeamA = "ahmed", TeamB = "cairo";
        public bool Training;
    }

    public class InputState
    {
        public Vector2 Move;
        public bool Sprint, Pass, Through, Lob, Switch;
        public float ShootRelease, Finesse;
        public bool Mod;
    }

    public partial class Sim
    {
        public const float W = 105f, H = 68f, GoalW = 7.32f, GoalH = 2.44f;
        public const float BoxW = 16.5f, BoxH = 40.32f, SixW = 5.5f, SixH = 18.32f, CenterR = 9.15f;
        public const float PlayerR = 0.58f, BallR = 0.16f, Gravity = 17.5f;

        public MatchConfig Cfg = new();
        public Difficulty Diff;
        public Team TeamA, TeamB;
        public List<Player> Players = new();
        public List<Player>[] Bench = { new(), new() };
        public List<Scorer> Scorers = new();
        public MatchStats Stats = new();
        public int[] Score = new int[2];
        public int[] SubsUsed = new int[2];
        public float T;
        public MatchState State = MatchState.Kickoff;
        public float StateT = 1.4f;
        public RestartInfo RestartInfoCur;
        public RestartInfo SetPieceInfo;
        public int KickTeam, CtrlId = -1, PossTeam = -1, LastPossTeam = -1, LastPasser = -1, GoalBy;
        public bool UserActive = true;
        public int UserTeam = 0;
        public InputState Input = new();
        public List<string> Events = new();

        public Vector2 Ball, BallVel;
        public float BallZ = BallR, BallVZ, BallSpin;
        public int BallOwner = -1, LastTouch = -1, LastTeam = -1;

        public List<Player> Chase0 = new(), Chase1 = new();
        float _aiStamp = -1f;
        public float LastGoalTime = -99f;

        public Sim(MatchConfig cfg)
        {
            Cfg = cfg;
            Diff = Data.Diff[cfg.Difficulty] ?? Data.Diff["normal"];
            TeamA = Data.TeamById(cfg.TeamA);
            TeamB = Data.TeamById(cfg.TeamB);
            BuildTeam(0, TeamA, Data.IndexOf(TeamA.Id));
            BuildTeam(1, TeamB, Data.IndexOf(TeamB.Id));
            if (cfg.Training)
            {
                // training: keep only the opponent keeper
                var keep = new List<Player>();
                foreach (var p in Players) if (p.Team == 0 || p.IsGk) keep.Add(p);
                Players = keep;
                Bench[1].Clear();
            }
            Reindex();
            CtrlId = PickCtrl();
            Kickoff(0);
        }

        public void Reindex()
        {
            for (int i = 0; i < Players.Count; i++) Players[i].Id = i;
        }

        static readonly float[][] F433 =
        {
            new[]{0.045f,.5f}, new[]{0.20f,.14f}, new[]{0.17f,.38f}, new[]{0.17f,.62f}, new[]{0.20f,.86f},
            new[]{0.36f,.28f}, new[]{0.32f,.5f}, new[]{0.36f,.72f}, new[]{0.58f,.16f}, new[]{0.62f,.5f}, new[]{0.58f,.84f}
        };
        static readonly float[][] F442 =
        {
            new[]{0.045f,.5f}, new[]{0.20f,.14f}, new[]{0.17f,.38f}, new[]{0.17f,.62f}, new[]{0.20f,.86f},
            new[]{0.38f,.14f}, new[]{0.35f,.40f}, new[]{0.35f,.60f}, new[]{0.38f,.86f}, new[]{0.60f,.40f}, new[]{0.60f,.60f}
        };
        static readonly float[][] F4231 =
        {
            new[]{0.045f,.5f}, new[]{0.20f,.14f}, new[]{0.17f,.38f}, new[]{0.17f,.62f}, new[]{0.20f,.86f},
            new[]{0.32f,.38f}, new[]{0.32f,.62f}, new[]{0.48f,.18f}, new[]{0.46f,.5f}, new[]{0.48f,.82f}, new[]{0.62f,.5f}
        };
        static readonly float[][] F4141 =
        {
            new[]{0.045f,.5f}, new[]{0.20f,.14f}, new[]{0.17f,.38f}, new[]{0.17f,.62f}, new[]{0.20f,.86f},
            new[]{0.30f,.5f}, new[]{0.44f,.14f}, new[]{0.42f,.38f}, new[]{0.42f,.62f}, new[]{0.44f,.86f}, new[]{0.60f,.5f}
        };

        static float[][] FormSlots(string form) => form switch
        {
            "4-4-2" => F442,
            "4-2-3-1" => F4231,
            "4-1-4-1" => F4141,
            _ => F433
        };

        void BuildTeam(int side, Team team, int teamIndex)
        {
            var slots = FormSlots(team.Form);
            var need = team.Form.Split('-');
            int nd = need.Length > 0 ? int.Parse(need[0]) : 4;
            int nm = need.Length > 1 ? int.Parse(need[1]) : 3;
            var squad = Data.Squad(teamIndex);
            var gks = squad.FindAll(p => p.Pos == "GK");
            var dfs = squad.FindAll(p => p.Pos == "DF");
            var mfs = squad.FindAll(p => p.Pos == "MF");
            var fws = squad.FindAll(p => p.Pos == "FW");
            var xi = new List<PlayerDef>();
            if (gks.Count > 0) xi.Add(gks[0]);
            xi.AddRange(dfs.GetRange(0, Math.Min(nd, dfs.Count)));
            xi.AddRange(mfs.GetRange(0, Math.Min(nm, mfs.Count)));
            xi.AddRange(fws.GetRange(0, Math.Min(11 - xi.Count, fws.Count)));
            var used = new HashSet<PlayerDef>(xi);
            for (int i = 0; i < 11; i++)
            {
                var d = i < xi.Count ? xi[i] : squad[i];
                var s = slots[Math.Min(i, 10)];
                float x = side == 0 ? s[0] * W : (1 - s[0]) * W;
                float y = s[1] * H;
                string role = i == 0 ? "GK" : i <= nd ? "DF" : i <= nd + nm ? "MF" : "FW";
                var p = MakePlayer(d, side, role, new Vector2(x, y), i == 0);
                Players.Add(p);
            }
            foreach (var d in squad)
            {
                if (used.Contains(d) || (xi.Count < 11 && xi.Contains(d))) continue;
                var p = MakePlayer(d, side, d.Pos, new Vector2(side == 0 ? 18 : W - 18, H / 2), false);
                p.OnPitch = false;
                Bench[side].Add(p);
            }
        }

        Player MakePlayer(PlayerDef d, int side, string role, Vector2 pos, bool gk)
        {
            return new Player
            {
                Team = side, Num = d.Num, Name = d.Name, Pos = d.Pos, Role = role,
                Pace = d.Pace, Shoot = d.Shoot, Pass = d.Pass, Defend = d.Defend, Physical = d.Physical, Ovr = d.Ovr,
                Pos2 = pos, Home = pos, Face = side == 0 ? 0f : MathF.PI,
                IsGk = gk || d.Pos == "GK" && role == "GK"
            };
        }

        public int PickCtrl()
        {
            int best = -1; float bd = 1e9f;
            foreach (var p in Players)
            {
                if (p.Team != UserTeam || p.IsGk) continue;
                float d = (p.Pos2 - Ball).Length();
                if (d < bd) { bd = d; best = p.Id; }
            }
            return best;
        }

        public void Kickoff(int team)
        {
            State = MatchState.Kickoff;
            StateT = 1.4f;
            Ball = new Vector2(W / 2, H / 2);
            BallVel = Vector2.Zero; BallZ = BallR; BallVZ = 0; BallSpin = 0;
            BallOwner = -1; LastTeam = -1;
            foreach (var p in Players)
            {
                p.Pos2 = p.Home; p.Vel = Vector2.Zero; p.Cd = 0; p.TackleCd = 0; p.Dec = 0; p.Hold = 0;
                p.Face = p.Team == 0 ? 0f : MathF.PI;
            }
            Player st = null;
            foreach (var p in Players) if (p.Team == team && p.Role == "FW" && !p.IsGk) { st = p; break; }
            if (st != null) { st.Pos2 = new Vector2(W / 2 + (team == 0 ? -1.2f : 1.2f), H / 2); }
            KickTeam = team;
            CtrlId = PickCtrl();
            Events.Add("whistle_soft");
        }

        public void AddEvent(string e) => Events.Add(e);

        public void Goal(int team)
        {
            Score[team]++;
            State = MatchState.Goal;
            StateT = 3.4f;
            GoalBy = team;
            LastGoalTime = T;
            var sc = BallOwner >= 0 ? null : (LastTouch >= 0 ? Players[LastTouch] : null);
            if (sc != null)
            {
                if (sc.Team == team) { sc.Goals++; sc.Rating = MathF.Min(10f, sc.Rating + 1.3f); }
                else sc.Rating = MathF.Max(3f, sc.Rating - 1f);
                string assist = null;
                if (LastPasser >= 0 && LastPasser != sc.Id && LastPasser < Players.Count && Players[LastPasser].Team == team)
                {
                    assist = Players[LastPasser].Name;
                    Players[LastPasser].Assists++;
                    Players[LastPasser].Rating = MathF.Min(10f, Players[LastPasser].Rating + 0.7f);
                }
                Scorers.Add(new Scorer { Team = team, Name = sc.Name, Num = sc.Num, Minute = (int)(T / 60f) + 1, Own = sc.Team != team, Assist = assist });
            }
            Events.Add("goal");
        }

        public void Gain(Player p)
        {
            BallOwner = p.Id;
            LastTouch = p.Id; LastTeam = p.Team;
            BallVel = Vector2.Zero; BallZ = BallR; BallVZ = 0; BallSpin = 0;
            p.HoldCd = 0.18f;
            PossTeam = p.Team;
        }

        public void Kick(Player from, Vector2 target, float speed, float loft = 0, float spin = 0)
        {
            var d = target - from.Pos2;
            float len = MathF.Max(0.001f, d.Length());
            var n = d / len;
            BallOwner = -1;
            Ball = from.Pos2 + n * 0.85f;
            BallVel = n * speed;
            BallVZ = loft;
            BallSpin = spin;
            LastTouch = from.Id; LastTeam = from.Team;
            LastPasser = from.Id;
            from.HoldCd = 0.32f; from.Cd = 0.22f;
        }

        public Player NearestOpp(Player p, out float dist)
        {
            Player best = null; float bd = 1e9f;
            foreach (var q in Players)
            {
                if (q.Team == p.Team) continue;
                float d = (q.Pos2 - p.Pos2).Length();
                if (d < bd) { bd = d; best = q; }
            }
            dist = bd;
            return best;
        }

        public Player BestPass(Player from, bool safeOnly)
        {
            Player best = null; float bs = safeOnly ? -6f : 1.5f;
            foreach (var m in Players)
            {
                if (m.Team != from.Team || m.Id == from.Id) continue;
                float s = PassScore(from, m);
                if (s > bs) { bs = s; best = m; }
            }
            return best;
        }

        public float PassScore(Player from, Player mate)
        {
            float d = (mate.Pos2 - from.Pos2).Length();
            if (d < 3 || d > 45) return -99;
            float forward = (mate.Pos2.X - from.Pos2.X) * (from.Team == 0 ? 1 : -1);
            float nearest = 99, block = 0;
            foreach (var q in Players)
            {
                if (q.Team == from.Team) continue;
                float dd = (q.Pos2 - mate.Pos2).Length();
                if (dd < nearest) nearest = dd;
                var ax = mate.Pos2 - from.Pos2;
                float t = (q.Pos2 - from.Pos2).Dot(ax) / ax.LengthSquared();
                if (t > 0.05f && t < 0.95f)
                {
                    var px = from.Pos2 + ax * t;
                    if ((q.Pos2 - px).Length() < 1.6f) block += 1;
                }
            }
            float s = forward * 0.55f + MathF.Min(nearest, 14) * 0.9f - d * 0.14f - block * 6;
            if (mate.IsGk) s -= 12;
            return s;
        }

        public void MovePlayer(Player p, Vector2 target, float dt, float speedMul)
        {
            var d = target - p.Pos2;
            float dist = d.Length();
            bool sprint = speedMul > 1;
            float paceK = 0.84f + p.Pace / 100f * 0.34f;
            float max = (sprint ? 7.55f : 5.35f) * paceK * speedMul * (0.72f + 0.28f * p.Stamina / 100f);
            float want = dist > 0.4f ? max : 0;
            var dir = dist > 0.001f ? d / dist : Vector2.Zero;
            var dv = dir * want - p.Vel;
            float dl = dv.Length();
            float maxA = 30f * dt;
            if (dl > maxA && dl > 0) dv *= maxA / dl;
            p.Vel += dv;
            p.Pos2 += p.Vel * dt;
            if (p.Vel.Length() > 0.6f) p.Face = MathF.Atan2(p.Vel.Y, p.Vel.X);
            p.Stamina = Math.Clamp(p.Stamina + (sprint && dist > 1 ? -7f : 5f) * dt, 12f, 100f);
            p.Pos2 = new Vector2(Math.Clamp(p.Pos2.X, -2, W + 2), Math.Clamp(p.Pos2.Y, -2, H + 2));
        }
    }
}
