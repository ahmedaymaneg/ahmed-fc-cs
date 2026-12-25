using Godot;
using System;

namespace AhmedFC
{
    public static class UI
    {
        public static readonly Color Navy = Color.FromHtml("0b1736");
        public static readonly Color Navy2 = Color.FromHtml("132a52");
        public static readonly Color Gold = Color.FromHtml("ffd400");
        public static readonly Color Ink = Color.FromHtml("0b1736");
        public static readonly Color White = Color.FromHtml("f4f7ff");
        public static Font Font;

        public static void Init()
        {
            if (Font == null) Font = GD.Load<FontFile>("res://assets/fonts/Cairo-VF.ttf");
            if (Font == null) Font = ThemeDB.FallbackFont;
        }

        public static StyleBoxFlat Box(Color bg, Color border, int bw = 2, int r = 16, int pad = 10)
        {
            var s = new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = border,
                CornerRadiusTopLeft = r, CornerRadiusTopRight = r,
                CornerRadiusBottomLeft = r, CornerRadiusBottomRight = r,
            };
            s.SetBorderWidthAll(bw);
            s.SetContentMarginAll(pad);
            s.ContentMarginLeft = pad + 6; s.ContentMarginRight = pad + 6;
            return s;
        }

        public static Label Lbl(string text, int size, Color col, bool center = true, bool bold = false)
        {
            var l = new Label { Text = text, HorizontalAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Right };
            l.AddThemeFontOverride("font", Font);
            l.AddThemeFontSizeOverride("font_size", size);
            l.AddThemeColorOverride("font_color", col);
            l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.45f));
            l.AddThemeConstantOverride("shadow_offset_y", 2);
            return l;
        }

        public static Button Btn(string text, Action cb, Color? accent = null, int size = 26, Color? bg = null)
        {
            var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 58), FocusMode = Control.FocusModeEnum.None };
            var a = accent ?? Gold;
            b.AddThemeFontOverride("font", Font);
            b.AddThemeFontSizeOverride("font_size", size);
            b.AddThemeColorOverride("font_color", bg.HasValue ? White : Ink);
            b.AddThemeColorOverride("font_hover_color", bg.HasValue ? Gold : Ink);
            b.AddThemeColorOverride("font_pressed_color", White);
            b.AddThemeStyleboxOverride("normal", Box(bg ?? a, bg ?? a, 2, 16, 12));
            b.AddThemeStyleboxOverride("hover", Box(bg ?? a.Lightened(0.12f), White, 2, 16, 12));
            b.AddThemeStyleboxOverride("pressed", Box(bg ?? a.Darkened(0.15f), White, 2, 16, 12));
            b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
            if (cb != null) b.Pressed += cb;
            return b;
        }

        public static Button Chip(string text, bool on, Action cb, Color? accent = null, int size = 20, float minW = 150)
        {
            var a = accent ?? Gold;
            var b = Btn(text, cb, on ? a : Color.FromHtml("24365c"), size, on ? (Color?)null : Color.FromHtml("16233f"));
            b.CustomMinimumSize = new Vector2(minW, 50);
            b.AddThemeColorOverride("font_color", on ? Ink : White);
            return b;
        }

        public static VBoxContainer Col(int sep = 12)
        {
            var v = new VBoxContainer();
            v.AddThemeConstantOverride("separation", sep);
            return v;
        }

        public static HBoxContainer Row(int sep = 12)
        {
            var h = new HBoxContainer();
            h.AddThemeConstantOverride("separation", sep);
            return h;
        }

        public static Control Spacer(float h = 0, bool wide = false)
        {
            var c = new Control { CustomMinimumSize = new Vector2(wide ? 0 : 0, h) };
            if (wide) c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            return c;
        }
    }

    // Painted backdrop: night-pitch feel with floodlight glow and faint markings.
    public partial class Backdrop : Control
    {
        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw()
        {
            var s = GetViewportRect().Size;
            DrawRect(new Rect2(-500, -500, s.X + 1000, s.Y + 1000), UI.Navy);
            // vertical gradient bands
            for (int i = 0; i < 24; i++)
            {
                float t = i / 24f;
                var c = UI.Navy.Lerp(Color.FromHtml("06102a"), t);
                DrawRect(new Rect2(0, s.Y * t, s.X, s.Y / 24f + 1), c);
            }
            // pitch lines
            var line = new Color(1, 1, 1, 0.06f);
            DrawRect(new Rect2(s.X * 0.06f, s.Y * 0.12f, s.X * 0.88f, s.Y * 0.76f), line, false, 3f);
            DrawLine(new Vector2(s.X / 2, s.Y * 0.12f), new Vector2(s.X / 2, s.Y * 0.88f), line, 3f);
            DrawArc(new Vector2(s.X / 2, s.Y / 2), s.Y * 0.14f, 0, MathF.Tau, 60, line, 3f);
            // glow
            DrawCircle(new Vector2(s.X * 0.18f, -s.Y * 0.1f), s.X * 0.32f, new Color(0.98f, 0.83f, 0.15f, 0.05f));
            DrawCircle(new Vector2(s.X * 0.85f, -s.Y * 0.05f), s.X * 0.26f, new Color(0.25f, 0.65f, 1f, 0.05f));
        }
    }
}
