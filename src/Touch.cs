using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    // On-screen controls: joystick + action buttons, multitouch aware.
    public partial class TouchPad : Control
    {
        public InputState St = new();
        public float UiScale = 1f;
        public bool LeftHand;

        class Ptr { public int Id; public Vector2 Pos; public int Btn = -1; public bool Joy; }

        readonly List<Ptr> _ptrs = new();
        float _charge;

        struct BtnDef { public string Key, Ar; public Color C; public Vector2 At; }
        BtnDef[] _btns;
        Vector2 _joy, _joyOut;
        bool _joyActive;
        int _joyId = -1;
        float R => 54f * UiScale;
        float BR => 40f * UiScale;

        public TouchPad()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsPreset(LayoutPreset.FullRect);
        }

        public override void _Ready()
        {
            Layout();
        }

        void Layout()
        {
            var vp = GetViewportRect().Size;
            float m = 1f;
            _joy = LeftHand ? new Vector2(vp.X - 120 * m, vp.Y - 130 * m) : new Vector2(120 * m, vp.Y - 130 * m);
            float bx = LeftHand ? 110f : vp.X - 110f;
            float dir = LeftHand ? 1f : -1f;
            float sp = BR * 2f + 10f * UiScale;
            _btns = new[]
            {
                new BtnDef { Key = "shoot", Ar = "تسديد", C = Color.FromHtml("facc15"), At = new Vector2(bx + dir * sp * 0.9f, vp.Y - 120 * m) },
                new BtnDef { Key = "pass",  Ar = "تمرير", C = Color.FromHtml("38bdf8"), At = new Vector2(bx + dir * sp * 1.95f, vp.Y - 96 * m) },
                new BtnDef { Key = "through", Ar = "خلفية", C = Color.FromHtml("a3e635"), At = new Vector2(bx + dir * sp * 0.55f, vp.Y - 215 * m) },
                new BtnDef { Key = "lob",   Ar = "عرضية", C = Color.FromHtml("f472b6"), At = new Vector2(bx + dir * sp * 1.7f, vp.Y - 196 * m) },
                new BtnDef { Key = "switch", Ar = "تبديل", C = Color.FromHtml("e2e8f0"), At = new Vector2(bx + dir * sp * 0.2f, vp.Y - 300 * m) },
                new BtnDef { Key = "sprint", Ar = "جري",  C = Color.FromHtml("fb923c"), At = new Vector2(bx + dir * sp * 1.35f, vp.Y - 300 * m) },
            };
        }

        public override void _Notification(int what)
        {
            if (what == (int)NotificationResized && _btns != null) Layout();
        }

        public void Reset()
        {
            St = new InputState();
            _ptrs.Clear(); _joyActive = false; _joyId = -1; _charge = 0;
        }

        // ---- input ----
        public override void _Input(InputEvent e)
        {
            if (!Visible) return;
            if (e is InputEventScreenTouch t)
            {
                if (t.Pressed) Down(t.Index, t.Position); else Up(t.Index);
            }
            else if (e is InputEventScreenDrag d)
            {
                Move(d.Index, d.Position);
            }
            else if (e is InputEventMouseButton mb)
            {
                if (mb.ButtonIndex == MouseButton.Left) { if (mb.Pressed) Down(-1, mb.Position); else Up(-1); }
            }
            else if (e is InputEventMouseMotion mm)
            {
                Move(-1, mm.Position);
            }
        }

        int BtnAt(Vector2 p)
        {
            for (int i = 0; i < _btns.Length; i++)
                if ((_btns[i].At - p).Length() < BR * 1.05f) return i;
            return -1;
        }

        void Down(int id, Vector2 p)
        {
            if ((p - _joy).Length() < R * 1.55f && !_joyActive)
            {
                _joyActive = true; _joyId = id; _joyOut = Vector2.Zero;
                _ptrs.Add(new Ptr { Id = id, Pos = p, Joy = true });
                QueueRedraw(); return;
            }
            int b = BtnAt(p);
            if (b < 0) return;
            _ptrs.Add(new Ptr { Id = id, Pos = p, Btn = b });
            switch (_btns[b].Key)
            {
                case "pass": St.Pass = true; Sfx.Play("click", .5f); break;
                case "through": St.Through = true; break;
                case "lob": St.Lob = true; break;
                case "switch": St.Switch = true; break;
                case "sprint": St.Sprint = true; break;
                case "shoot": _charge = 0.18f; break;
            }
            QueueRedraw();
        }

        void Move(int id, Vector2 p)
        {
            for (int i = 0; i < _ptrs.Count; i++)
            {
                if (_ptrs[i].Id != id) continue;
                _ptrs[i].Pos = p;
                if (_ptrs[i].Joy)
                {
                    var v = (p - _joy) / (R * 1.05f);
                    _joyOut = v.Length() > 1f ? v.Normalized() : v;
                    St.Move = new Vector2(_joyOut.X, _joyOut.Y);
                }
            }
        }

        void Up(int id)
        {
            for (int i = 0; i < _ptrs.Count; i++)
            {
                if (_ptrs[i].Id != id) continue;
                var pr = _ptrs[i];
                _ptrs.RemoveAt(i);
                if (pr.Joy) { _joyActive = false; _joyId = -1; _joyOut = Vector2.Zero; St.Move = Vector2.Zero; }
                else if (pr.Btn >= 0)
                {
                    var k = _btns[pr.Btn].Key;
                    if (k == "shoot") { St.ShootRelease = Math.Clamp(_charge, 0.25f, 1f); _charge = 0; }
                    if (k == "sprint") St.Sprint = false;
                }
                QueueRedraw();
                return;
            }
        }

        public override void _Process(double delta)
        {
            if (!Visible) { if (St.Move != Vector2.Zero) St.Move = Vector2.Zero; return; }
            bool charging = false;
            foreach (var p in _ptrs) if (p.Btn >= 0 && _btns[p.Btn].Key == "shoot") charging = true;
            if (charging) { _charge = MathF.Min(1f, _charge + (float)delta * 1.1f); QueueRedraw(); }
        }

        public override void _Draw()
        {
            var f = GD.Load<FontFile>("res://assets/fonts/Cairo-VF.ttf");
            // joystick
            var baseC = new Color(0.06f, 0.10f, 0.22f, 0.55f);
            DrawCircle(_joy, R * 1.15f, new Color(1, 1, 1, 0.10f));
            DrawArc(_joy, R * 1.15f, 0, MathF.Tau, 40, new Color(1, 1, 1, 0.35f), 2.5f);
            DrawCircle(_joy + _joyOut * R * 0.75f, R * 0.52f, baseC);
            DrawArc(_joy + _joyOut * R * 0.75f, R * 0.52f, 0, MathF.Tau, 28, new Color(0.98f, 0.83f, 0.15f, 0.9f), 3f);

            for (int i = 0; i < _btns.Length; i++)
            {
                var b = _btns[i];
                bool on = false;
                foreach (var p in _ptrs) if (p.Btn == i) on = true;
                float r = BR * (on ? 0.94f : 1f);
                DrawCircle(b.At, r, new Color(b.C.R, b.C.G, b.C.B, on ? 0.85f : 0.42f));
                DrawArc(b.At, r, 0, MathF.Tau, 32, new Color(b.C.R, b.C.G, b.C.B, 0.95f), 3f);
                if (f != null)
                {
                    int fs = (int)(17 * UiScale);
                    var sz = f.GetStringSize(b.Ar, HorizontalAlignment.Center, -1, fs);
                    DrawString(f, b.At + new Vector2(-sz.X / 2, sz.Y * 0.32f), b.Ar, HorizontalAlignment.Left, -1, fs, new Color(1, 1, 1, 0.95f));
                }
            }
            if (_charge > 0.01f)
            {
                var c = _btns[0].At;
                DrawArc(c, BR * 1.25f, -MathF.PI / 2, -MathF.PI / 2 + MathF.Tau * MathF.Min(1f, _charge), 40, new Color(1f, 0.35f, 0.2f, 0.95f), 6f);
            }
        }
    }
}
