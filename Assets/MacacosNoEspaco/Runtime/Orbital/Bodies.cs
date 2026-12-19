using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace MacacosNoEspaco.Orbital
{
    /// <summary>
    /// Corpo celeste. Distâncias e raios em 1/10 do real (km reais ×100 = metros do jogo), gravidade de superfície real.
    /// Plano orbital XZ. Os corpos andam em órbitas circulares analíticas: fase − n·t, sentido horário (como no jogo HTML).
    /// </summary>
    public sealed class Body
    {
        public string Id, Name;
        public Body Parent;
        public readonly List<Body> Children = new List<Body>();
        public int Index;
        public double A, R, G, GM, Rot, Rho0, H, AtmTop, Soi, N, Phase, W;
        public bool Gas, Sun, Locked, Land;
        public Color Color, Sky;

        public bool HasAtmosphere => Rho0 > 0;

        public double2 RelPos(double t) { double a = Phase - N * t; return A * new double2(math.cos(a), math.sin(a)); }
        public double2 RelVel(double t) { double a = Phase - N * t; double s = A * N; return s * new double2(math.sin(a), -math.cos(a)); }

        public double2 AbsPos(double t)
        {
            double2 p = double2.zero;
            for (var b = this; b != null; b = b.Parent) p += b.RelPos(t);
            return p;
        }

        public double2 AbsVel(double t)
        {
            double2 v = double2.zero;
            for (var b = this; b != null; b = b.Parent) v += b.RelVel(t);
            return v;
        }

        /// <summary>Ângulo do solo (rad) no instante t para um ponto que estava em theta0 em t=0. Rotação horária.</summary>
        public double SurfaceAngle(double theta0, double t) => theta0 - W * t;

        /// <summary>Velocidade do ar/solo girando com o corpo no ponto r (relativo ao corpo).</summary>
        public double2 SurfaceVelocity(double2 r) => W * new double2(r.y, -r.x);

        public double Density(double alt) => (Rho0 > 0 && alt < AtmTop) ? Rho0 * math.exp(-alt / H) : 0.0;

        public double Gravity(double r) => GM / (r * r);
        public bool IsAncestorOf(Body b) { for (var x = b.Parent; x != null; x = x.Parent) if (x == this) return true; return false; }
        public override string ToString() => Name;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Bodies
    {
        public const double Tau = Math.PI * 2.0;
        public static readonly List<Body> All = new List<Body>();
        static readonly Dictionary<string, Body> byId = new Dictionary<string, Body>();

        public static Body Get(string id) => byId[id];
        public static Body Sun => byId["sol"];
        public static Body Earth => byId["terra"];
        public static Body Moon => byId["lua"];

        // id, nome, pai, a (km reais), R (km reais), g, rotação (s), rho0, H, cor, céu, tipo
        static readonly object[][] defs =
        {
            new object[]{"sol","Sol",null,0.0,696000.0,274.0,2.2e6,0.0,0.0,"#ffcf4a",null,"sun"},
            new object[]{"mercurio","Mercúrio","sol",57.9e6,2440.0,3.70,5.07e6,0.0,0.0,"#9b8f86",null,""},
            new object[]{"venus","Vênus","sol",108.2e6,6052.0,8.87,2.1e7,30.0,7000.0,"#c99a55","#e9c07a",""},
            new object[]{"terra","Terra","sol",149.6e6,6371.0,9.81,86164.0,1.225,6000.0,"#3f8f4f","#4aa3ff",""},
            new object[]{"lua","Lua","terra",384400.0,1737.0,1.62,0.0,0.0,0.0,"#aeb0b5",null,"lock"},
            new object[]{"marte","Marte","sol",227.9e6,3390.0,3.72,88642.0,0.02,9000.0,"#c4623a","#d9a07a",""},
            new object[]{"fobos","Fobos","marte",9376.0,11.0,0.0057,0.0,0.0,0.0,"#8a7f78",null,"lock"},
            new object[]{"deimos","Deimos","marte",23458.0,6.0,0.003,0.0,0.0,0.0,"#9a9088",null,"lock"},
            new object[]{"jupiter","Júpiter","sol",778.5e6,69911.0,24.79,35730.0,0.3,27000.0,"#d8a874","#d9b88a","gas"},
            new object[]{"io","Io","jupiter",421700.0,1822.0,1.80,0.0,0.0,0.0,"#e6d36a",null,"lock"},
            new object[]{"europa","Europa","jupiter",671100.0,1561.0,1.31,0.0,0.0,0.0,"#cfc6b5",null,"lock"},
            new object[]{"ganimedes","Ganimedes","jupiter",1070400.0,2634.0,1.43,0.0,0.0,0.0,"#9a8f84",null,"lock"},
            new object[]{"calisto","Calisto","jupiter",1882700.0,2410.0,1.24,0.0,0.0,0.0,"#6f655e",null,"lock"},
            new object[]{"saturno","Saturno","sol",1433.5e6,58232.0,10.44,38362.0,0.3,59000.0,"#e3cf9a","#e8d8a8","gas"},
            new object[]{"tita","Titã","saturno",1221870.0,2575.0,1.35,0.0,5.3,12000.0,"#c08a35","#c78b2c","lock"},
            new object[]{"urano","Urano","sol",2872.5e6,25362.0,8.69,62064.0,0.3,27700.0,"#8fd8e0","#9fe0e8","gas"},
            new object[]{"netuno","Netuno","sol",4495e6,24622.0,11.15,57996.0,0.3,19700.0,"#4a6ee0","#5a7ef0","gas"},
            new object[]{"plutao","Plutão","sol",5906e6,1188.0,0.62,551857.0,0.0,0.0,"#b79f8d",null,""},
        };

        static Color Hex(string h, Color fallback)
        {
            if (string.IsNullOrEmpty(h)) return fallback;
            return ColorUtility.TryParseHtmlString(h, out var c) ? c : fallback;
        }

        static Bodies()
        {
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string kind = (string)d[11];
                var b = new Body
                {
                    Id = (string)d[0], Name = (string)d[1], Index = i,
                    A = (double)d[3] * 100.0, R = (double)d[4] * 100.0, G = (double)d[5], Rot = (double)d[6],
                    Rho0 = (double)d[7], H = (double)d[8],
                    Color = Hex((string)d[9], Color.gray), Sky = Hex((string)d[10], Color.black),
                    Gas = kind == "gas", Sun = kind == "sun", Locked = kind == "lock",
                    Phase = (i * 2.399963 + 0.7) % Tau,
                };
                b.GM = b.G * b.R * b.R;
                b.AtmTop = b.Rho0 > 0 ? b.H * Math.Log(1e4) : 0.0;
                b.Land = !b.Gas && !b.Sun;
                All.Add(b); byId[b.Id] = b;
            }
            for (int i = 0; i < defs.Length; i++)
            {
                var b = All[i];
                string pid = (string)defs[i][2];
                if (pid != null)
                {
                    b.Parent = byId[pid];
                    b.Parent.Children.Add(b);
                    b.N = Math.Sqrt(b.Parent.GM / (b.A * b.A * b.A));
                    b.Soi = Math.Max(b.A * Math.Pow(b.GM / b.Parent.GM, 0.4), b.R * 12.0);
                }
                else { b.N = 0; b.Soi = double.PositiveInfinity; }
                b.W = b.Locked ? b.N : (b.Rot > 0 ? Tau / b.Rot : 0.0);
            }
            byId["lua"].Phase = 1.2;
            byId["terra"].Phase = 0.3;
        }
    }
}
