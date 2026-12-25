using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public static class Sfx
    {
        const int Rate = 22050;
        static Node _root;
        static bool _on = true;
        static Dictionary<string, AudioStreamWav> _bank = new();
        static List<AudioStreamPlayer> _pool = new();
        static int _next;
        static AudioStreamPlayer _crowd;

        public static void Init(Node root)
        {
            _root = root;
            BuildBank();
            for (int i = 0; i < 8; i++)
            {
                var p = new AudioStreamPlayer { Bus = "Master", VolumeDb = -6 };
                root.AddChild(p);
                _pool.Add(p);
            }
            _crowd = new AudioStreamPlayer { Bus = "Master", VolumeDb = -22, Stream = MakeCrowd() };
            root.AddChild(_crowd);
            _crowd.Play();
        }

        public static void SetOn(bool on)
        {
            _on = on;
            if (_crowd != null) _crowd.VolumeDb = on ? -22 : -80;
        }
        public static bool IsOn => _on;

        public static void Play(string name, float power = 0.6f)
        {
            if (!_on || _root == null) return;
            if (!_bank.TryGetValue(name, out var st)) return;
            var p = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            p.Stream = st;
            p.VolumeDb = -8 + power * 8;
            p.Play();
        }

        static AudioStreamWav Wav(float[] data)
        {
            var bytes = new byte[data.Length * 2];
            for (int i = 0; i < data.Length; i++)
            {
                short v = (short)(Math.Clamp(data[i], -1f, 1f) * 32000);
                bytes[i * 2] = (byte)(v & 0xFF);
                bytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }
            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = Rate,
                Stereo = false,
                Data = bytes
            };
        }

        static float[] Buf(float seconds) => new float[(int)(seconds * Rate)];

        static void BuildBank()
        {
            var rnd = new Random(7);
            // kick
            {
                var b = Buf(0.20f);
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = MathF.Exp(-t * 26);
                    float tone = MathF.Sin(2 * Mathf.Pi * (170 + 90 * MathF.Exp(-t * 30)) * t);
                    float noise = (float)(rnd.NextDouble() * 2 - 1) * 0.25f;
                    b[i] = (tone * 0.7f + noise) * env * 0.9f;
                }
                _bank["kick"] = Wav(b);
            }
            // whistle
            {
                var b = Buf(0.45f);
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = MathF.Min(1, t * 40) * MathF.Exp(-t * 6);
                    float vib = MathF.Sin(2 * Mathf.Pi * 28 * t) * 60;
                    b[i] = MathF.Sin(2 * Mathf.Pi * (2350 + vib) * t) * env * 0.22f;
                }
                _bank["whistle"] = Wav(b);
            }
            {
                var b = Buf(0.16f);
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = MathF.Min(1, t * 60) * MathF.Exp(-t * 22);
                    b[i] = MathF.Sin(2 * Mathf.Pi * 2350 * t) * env * 0.14f;
                }
                _bank["whistle_soft"] = Wav(b);
            }
            {
                var b = Buf(0.8f);
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float env = MathF.Min(1, t * 30) * MathF.Exp(-t * 3.2f);
                    float vib = MathF.Sin(2 * Mathf.Pi * 26 * t) * 70;
                    b[i] = (MathF.Sin(2 * Mathf.Pi * (2350 + vib) * t) + 0.4f * MathF.Sin(2 * Mathf.Pi * (3100 + vib) * t)) * env * 0.18f;
                }
                _bank["whistle_long"] = Wav(b);
            }
            // goal roar + chord
            {
                var b = Buf(2.6f);
                float lp = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float n = (float)(rnd.NextDouble() * 2 - 1);
                    lp = lp * 0.92f + n * 0.08f;
                    float env = MathF.Min(1, t * 3f) * MathF.Exp(-t * 0.9f);
                    float chord = MathF.Sin(2 * Mathf.Pi * 523.25f * t) * 0.10f
                                + MathF.Sin(2 * Mathf.Pi * 659.25f * t) * 0.08f
                                + MathF.Sin(2 * Mathf.Pi * 783.99f * t) * 0.06f;
                    b[i] = (lp * 1.6f + chord) * env * 0.55f;
                }
                _bank["goal"] = Wav(b);
            }
            // save / tackle / bounce / click
            {
                var b = Buf(0.16f);
                float lp = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float n = (float)(rnd.NextDouble() * 2 - 1);
                    lp = lp * 0.7f + n * 0.3f;
                    b[i] = lp * MathF.Exp(-t * 26) * 0.5f;
                }
                _bank["save"] = Wav(b);
                _bank["tackle"] = Wav(b);
                _bank["bounce"] = Wav(b);
            }
            {
                var b = Buf(0.07f);
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    b[i] = MathF.Sin(2 * Mathf.Pi * 660 * t) * MathF.Exp(-t * 60) * 0.12f;
                }
                _bank["click"] = Wav(b);
            }
        }

        static AudioStreamWav MakeCrowd()
        {
            var rnd = new Random(11);
            var b = Buf(4f);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float n = (float)(rnd.NextDouble() * 2 - 1);
                lp = lp * 0.85f + n * 0.15f;
                lp2 = lp2 * 0.6f + lp * 0.4f;
                float mod = 0.75f + 0.25f * MathF.Sin(2 * Mathf.Pi * 0.23f * i / Rate);
                b[i] = lp2 * 0.5f * mod;
            }
            // fade the loop edges so it does not click
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                b[i] *= k;
                b[b.Length - 1 - i] *= k;
            }
            var w = Wav(b);
            w.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            w.LoopBegin = 0;
            w.LoopEnd = b.Length;
            return w;
        }
    }
}
