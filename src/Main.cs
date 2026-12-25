using Godot;
using System;

namespace AhmedFC
{
    public partial class Main : Node2D
    {
        public override void _Ready()
        {
            var args = OS.GetCmdlineUserArgs();
            foreach (var a in args) GD.Print("arg: " + a);
            if (Array.IndexOf(args, "--simtest") >= 0) { RunSimTests(); GetTree().Quit(); return; }
            if (Array.IndexOf(args, "--shot") >= 0) { GetTree().CreateTimer(0.4).Timeout += () => { Shot("/tmp/godot-shot.png"); GetTree().Quit(); }; }
        }

        void Shot(string path)
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(path);
            GD.Print("saved " + path);
        }

        void RunSimTests()
        {
            int goals = 0, shots = 0;
            for (int i = 0; i < 6; i++)
            {
                var cfg = new MatchConfig { Length = 240f, Difficulty = "normal", TeamA = "ahmed", TeamB = "cairo" };
                var sim = new Sim(cfg) { UserActive = false, CtrlId = -1 };
                int guard = 0;
                while (!sim.Finished && guard < 60 * 60 * 8)
                {
                    sim.Step(1f / 60f);
                    sim.Events.Clear();
                    guard++;
                    foreach (var p in sim.Players)
                        if (!float.IsFinite(p.Pos2.X) || !float.IsFinite(p.Pos2.Y)) { GD.Print("NaN player"); return; }
                }
                float poss = sim.Stats.Poss[0] + sim.Stats.Poss[1];
                int pct = poss <= 0 ? 50 : (int)MathF.Round(100 * sim.Stats.Poss[0] / poss);
                GD.Print($"match {i}: {sim.Score[0]}-{sim.Score[1]} shots {sim.Stats.Shots[0]}/{sim.Stats.Shots[1]} saves {sim.Stats.Saves[0]}/{sim.Stats.Saves[1]} poss {pct}% fouls {sim.Stats.Fouls[0]}/{sim.Stats.Fouls[1]} subs {sim.SubsUsed[0]} bench {sim.Bench[0].Count}");
                goals += sim.Score[0] + sim.Score[1];
                shots += sim.Stats.Shots[0] + sim.Stats.Shots[1];
            }
            GD.Print($"AVG goals {goals / 6f:F2} shots {shots / 6f:F1}");
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(0, 0, 1280, 720), Color.FromHtml("0a2a14"));
            DrawString(ThemeDB.FallbackFont, new Vector2(400, 360), "AHMED FC", HorizontalAlignment.Left, -1, 64, Colors.White);
        }
    }
}
