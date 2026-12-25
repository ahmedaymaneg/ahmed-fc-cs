using Godot;
using System;

public partial class Main : Node2D
{
    private int _frames = 0;
    public override void _Ready()
    {
        GD.Print("AHMED FC boot OK, dotnet runtime " + System.Environment.Version);
        var args = OS.GetCmdlineUserArgs();
        foreach (var a in args) GD.Print("arg: " + a);
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color("#0a2a14"));
        DrawCircle(new Vector2(640, 360), 120, new Color("#ffd400"));
        DrawString(ThemeDB.FallbackFont, new Vector2(400, 200), "AHMED FC", HorizontalAlignment.Left, -1, 48, Colors.White);
    }
    public override void _Process(double delta)
    {
        _frames++;
        if (_frames == 5 && OS.GetCmdlineUserArgs().Length > 0 && OS.GetCmdlineUserArgs()[0] == "--shot")
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng("/tmp/godot-shot.png");
            GD.Print("saved shot");
            GetTree().Quit();
        }
    }
}
