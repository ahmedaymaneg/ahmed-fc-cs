using Godot;
using System;

namespace AhmedFC
{
    public partial class Main : Node2D
    {
        MatchView _view;
        public override void _Ready()
        {
            var args = OS.GetCmdlineUserArgs();
            Sfx.Init(this);
            if (Array.IndexOf(args, "--simtest") >= 0) { RunSimTests(); GetTree().Quit(); return; }
            _view = new MatchView();
            AddChild(_view);
            var sim = new Sim(new MatchConfig { Length = 240f, Difficulty = "normal", TeamA = "ahmed", TeamB = "cairo" });
            sim.UserActive = false;
            _view.Start(sim);
            int frames = 0;
            if (Array.IndexOf(args, "--shot") >= 0)
            {
                // let the match run a few seconds then capture
                _shotTimer = 3.0f;
            }
        }

        float _shotTimer = -1;
        public override void _Process(double delta)
        {
            if (_shotTimer > 0)
            {
                _shotTimer -= (float)delta;
                if (_shotTimer <= 0)
                {
                    var img = GetViewport().GetTexture().GetImage();
                    img.SavePng("/tmp/godot-shot.png");
                    GD.Print("saved shot");
                    GetTree().Quit();
                }
            }
        }

        void RunSimTests()
        {
            int goals = 0, shots = 0;
            for (int i = 0; i < 6; i++)
            {
                var sim = new Sim(new MatchConfig { Length = 240f, Difficulty = "normal", TeamA = "ahmed", TeamB = "cairo" }) { UserActive = false, CtrlId = -1 };
                int guard = 0;
                while (!sim.Finished && guard < 60 * 60 * 8) { sim.Step(1f / 60f); sim.Events.Clear(); guard++; }
                GD.Print($"match {i}: {sim.Score[0]}-{sim.Score[1]} shots {sim.Stats.Shots[0]}/{sim.Stats.Shots[1]} poss {(int)(100 * sim.Stats.Poss[0] / MathF.Max(1, sim.Stats.Poss[0] + sim.Stats.Poss[1]))}%");
                goals += sim.Score[0] + sim.Score[1];
                shots += sim.Stats.Shots[0] + sim.Stats.Shots[1];
            }
            GD.Print($"AVG goals {goals / 6f:F2} shots {shots / 6f:F1}");
        }
    }
}
