using Godot;
using System;

namespace AhmedFC
{
    public partial class Main : Node2D
    {
        App _app;
        float _shotT = -1;
        string _shotPath = "/tmp/godot-shot.png";

        public override void _Ready()
        {
            var args = OS.GetCmdlineUserArgs();
            Sfx.Init(this);
            if (Array.IndexOf(args, "--simtest") >= 0) { RunSimTests(); GetTree().Quit(); return; }

            _app = new App();
            AddChild(_app);

            string screen = Arg(args, "--screen");
            if (screen != null) _app.DebugGo(screen);
            if (Array.IndexOf(args, "--shot") >= 0)
            {
                string p = Arg(args, "--shotpath");
                if (p != null) _shotPath = p;
                _shotT = Arg(args, "--screen") != null ? 0.7f : 2.5f;
            }
        }

        static string Arg(string[] a, string key)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == key && i + 1 < a.Length) return a[i + 1];
                if (a[i].StartsWith(key + "=")) return a[i].Substring(key.Length + 1);
            }
            return null;
        }

        public override void _Process(double delta)
        {
            if (_shotT <= 0) return;
            _shotT -= (float)delta;
            if (_shotT <= 0)
            {
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng(_shotPath);
                GD.Print($"img {img.GetWidth()}x{img.GetHeight()} err {err} path {_shotPath} abs {ProjectSettings.GlobalizePath(_shotPath)}");
                GD.Print("saved shot " + _shotPath);
                GetTree().Quit();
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
                GD.Print($"match {i}: {sim.Score[0]}-{sim.Score[1]} shots {sim.Stats.Shots[0]}/{sim.Stats.Shots[1]}");
                goals += sim.Score[0] + sim.Score[1];
                shots += sim.Stats.Shots[0] + sim.Stats.Shots[1];
            }
            GD.Print($"AVG goals {goals / 6f:F2} shots {shots / 6f:F1}");
        }
    }
}
