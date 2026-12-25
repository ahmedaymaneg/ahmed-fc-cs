using Godot;
using System;
using System.Collections.Generic;

namespace AhmedFC
{
    public class Team
    {
        public string Id, Ar, En, Short, Form;
        public Color C1, C2, Text, Gk, Gk2 = Color.FromHtml("0b1736");
        public int Str;
    }

    public class PlayerDef
    {
        public string Name, Pos;
        public int Num, Pace, Shoot, Pass, Defend, Physical, Ovr;
    }

    public class Difficulty
    {
        public string Key, Ar;
        public float React, Speed, PassErr, Tackle, Keeper, ShootW, Press;
    }

    public static class Data
    {
        static Color C(string hex) => Color.FromHtml(hex);

        static Team T(string id, string ar, string en, string sh, string c1, string c2, string text, string gk, string form, int str)
            => new Team { Id = id, Ar = ar, En = en, Short = sh, C1 = C(c1), C2 = C(c2), Text = C(text), Gk = C(gk), Form = form, Str = str };

        public static readonly Team[] Teams =
        {
            T("ahmed","أحمد إف سي","AHMED FC","AHM","ffd400","0b1736","0b1736","22c55e","4-3-3",4),
            T("cairo","نجوم القاهرة","CAIRO STARS","CAI","d81f3d","ffffff","ffffff","f59e0b","4-3-3",4),
            T("alex","نسور الإسكندرية","ALEX EAGLES","ALX","1d4ed8","ffffff","ffffff","eab308","4-4-2",4),
            T("south","صقور الجنوب","SOUTH FALCONS","SOU","6d28d9","e9d5ff","ffffff","22d3ee","4-3-3",3),
            T("delta","أسود الدلتا","DELTA LIONS","DLT","141414","f59e0b","f59e0b","ef4444","4-2-3-1",5),
            T("canal","فرسان القناة","CANAL KNIGHTS","CNL","059669","ffffff","ffffff","f97316","4-4-2",3),
            T("coast","شباب الساحل","COAST YOUTH","CST","0891b2","0b1736","e6faff","facc15","4-3-3",3),
            T("oasis","أبطال الواحة","OASIS HEROES","OAS","ea580c","111827","ffffff","38bdf8","4-1-4-1",2),
            T("west","سهام الغرب","WEST ARROWS","WST","9f1239","93c5fd","ffe4e6","4ade80","4-3-3",3),
            T("sinai","نسور سيناء","SINAI EAGLES","SIN","7c2d12","fed7aa","fff7ed","a3e635","4-4-2",2),
            T("nile","نادي النيل","NILE CLUB","NIL","0e7490","ecfeff","ecfeff","fb923c","4-3-3",3),
            T("giza","أهرامات الجيزة","GIZA PYRAMIDS","GIZ","b45309","fffbeb","fffbeb","34d399","4-2-3-1",4),
            T("tanta","طنطا الرياضي","TANTA SC","TNT","4338ca","c7d2fe","eef2ff","fbbf24","4-4-2",2),
            T("mansoura","المنصورة","MANSOURA","MAN","047857","d1fae5","ecfdf5","f472b6","4-3-3",3),
            T("aswan","أسوان الرياضي","ASWAN SC","ASW","be123c","fecdd3","fff1f2","60a5fa","4-1-4-1",2),
            T("portsaid","بورسعيد","PORT SAID","PSD","1e40af","fbbf24","eff6ff","a78bfa","4-4-2",3),
            T("fayoum","الفيوم","FAYOUM","FAY","4d7c0f","ecfccb","f7fee7","f87171","4-3-3",1),
            T("ismailia","الإسماعيلية","ISMAILIA","ISM","0f766e","ccfbf1","f0fdfa","fb7185","4-2-3-1",2),
            T("luxor","نجوم الأقصر","LUXOR STARS","LUX","7e22ce","f3e8ff","faf5ff","facc15","4-3-3",2),
            T("matruh","ساحل مطروح","MATRUH COAST","MTR","0369a1","e0f2fe","f0f9ff","f59e0b","4-4-2",1),
            T("sharkia","شرقية","SHARKIA","SHK","a16207","fef9c3","fefce8","22d3ee","4-1-4-1",2),
            T("behira","بحيرة","BEHIRA","BHR","155e75","a5f3fc","ecfeff","fbbf24","4-3-3",1),
            T("qena","قنا","QENA","QNA","86198f","fae8ff","fdf4ff","4ade80","4-4-2",1),
            T("redsea","البحر الأحمر","RED SEA","RED","b91c1c","fee2e2","fef2f2","38bdf8","4-3-3",2)
        };

        static readonly string[] First =
        {
            "كريم","مصطفى","زياد","أدهم","طارق","يوسف","سيف","حسام","بلال","رمزي",
            "نادر","عمر","مروان","شادي","حاتم","أيمن","فارس","جلال","نبيل","وليد",
            "إياد","صابر","منير","رامي","خالد","سامح","عصام","معاذ","بدر","تامر",
            "أمير","هاني","علي","محمود","إبراهيم","ياسين","أنس","مالك","طه","سليمان"
        };
        static readonly string[] Last =
        {
            "عبد الله","سالم","الشريف","فهمي","زكي","منصور","النجار","حمزة","راشد","سعيد",
            "الجندي","عوض","شعبان","الدسوقي","الطحاوي","قنديل","بدوي","السيد","عبد الرحمن","مهران",
            "الغزالي","حجازي","عبد العال","الشامي","بركات","سليمان","الأنصاري","خليل","مرسي","سيف الدين"
        };

        public static Team TeamById(string id)
        {
            foreach (var t in Teams) if (t.Id == id) return t;
            return Teams[0];
        }
        public static int IndexOf(string id)
        {
            for (int i = 0; i < Teams.Length; i++) if (Teams[i].Id == id) return i;
            return 0;
        }

        // deterministic 18-man squad: 2 GK, 6 DF, 6 MF, 4 FW
        public static List<PlayerDef> Squad(int teamIndex)
        {
            var team = Teams[teamIndex];
            uint s = (uint)(1000 + teamIndex * 7919) % 2147483647u;
            if (s == 0) s = 12345;
            Func<float> rnd = () =>
            {
                s = (uint)((ulong)s * 16807ul % 2147483647ul);
                return (s - 1) / 2147483646f;
            };
            int baseVal = 46 + team.Str * 7;
            string[] plan = { "GK","GK","DF","DF","DF","DF","DF","DF","MF","MF","MF","MF","MF","MF","FW","FW","FW","FW" };
            var used = new HashSet<string>();
            var list = new List<PlayerDef>();
            int num = 1;
            foreach (var pos in plan)
            {
                string name;
                int guard = 0;
                do
                {
                    name = First[(int)(rnd() * First.Length) % First.Length] + " " + Last[(int)(rnd() * Last.Length) % Last.Length];
                    guard++;
                } while (used.Contains(name) && guard < 200);
                used.Add(name);
                Func<int, int> a = (bonus) => Math.Clamp((int)MathF.Round(baseVal + bonus + (rnd() - 0.5f) * 14f), 38, 95);
                var p = new PlayerDef { Name = name, Pos = pos, Num = num };
                p.Pace = a(0); p.Shoot = a(0); p.Pass = a(0); p.Defend = a(0); p.Physical = a(0);
                if (pos == "GK") { p.Defend = a(12); p.Physical = a(6); p.Shoot = a(-25); p.Pace = a(-12); p.Pass = a(-8); }
                if (pos == "DF") { p.Defend = a(10); p.Physical = a(8); p.Shoot = a(-14); p.Pace = a(-2); }
                if (pos == "MF") { p.Pass = a(10); p.Physical = a(2); p.Shoot = a(-2); p.Pace = a(2); }
                if (pos == "FW") { p.Shoot = a(12); p.Pace = a(8); p.Defend = a(-16); p.Pass = a(-2); }
                p.Ovr = (p.Pace + p.Shoot + p.Pass + p.Defend + p.Physical) / 5;
                num = pos == "GK" ? (num == 1 ? 12 : num) : Math.Max(num, 2);
                if (pos != "GK") num++;
                list.Add(p);
            }
            // tidy numbers: GK 1, outfield 2..18
            int n = 2;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Pos == "GK") list[i].Num = i == 0 ? 1 : 12;
                else { if (n == 12) n = 13; list[i].Num = n++; }
            }
            return list;
        }

        public static readonly Dictionary<string, Difficulty> Diff = new()
        {
            ["easy"] = new Difficulty { Key = "easy", Ar = "سهل", React = 0.34f, Speed = 0.92f, PassErr = 0.30f, Tackle = 0.32f, Keeper = 0.54f, ShootW = 0.55f, Press = 1 },
            ["normal"] = new Difficulty { Key = "normal", Ar = "متوسط", React = 0.22f, Speed = 1.00f, PassErr = 0.18f, Tackle = 0.45f, Keeper = 0.68f, ShootW = 0.70f, Press = 2 },
            ["hard"] = new Difficulty { Key = "hard", Ar = "صعب", React = 0.14f, Speed = 1.07f, PassErr = 0.10f, Tackle = 0.60f, Keeper = 0.80f, ShootW = 0.85f, Press = 2 }
        };

        public static readonly int[] Lengths = { 2, 4, 6 };
    }
}
