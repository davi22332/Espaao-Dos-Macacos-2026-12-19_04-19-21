using System.Collections.Generic;
using UnityEngine;

namespace MacacosNoEspaco.Data
{
    public struct StageStats
    {
        public int Number;          // 1 = primeiro a queimar
        public float Thrust;        // N (vácuo)
        public float IspVac;
        public float Fuel;          // kg
        public float WetMass;       // kg (estágio + tudo acima)
        public float DeltaV;        // m/s
    }

    /// <summary>Massa, empuxo, TWR, Δv por estágio, custo e tripulação de um RocketDesign.</summary>
    public sealed class DesignStats
    {
        public const float G0 = 9.80665f;
        public float DryMass, WetMass, Cost, ThrustVac, TWR, DeltaV, FuelTotal;
        public int Crew, PartCount;
        public bool HasCommand, HasEngine, HasChute;
        public readonly List<StageStats> Stages = new List<StageStats>();
        public readonly List<string> Warnings = new List<string>();

        public static DesignStats Compute(RocketDesign d, float priceMultiplier = 1f)
        {
            var r = new DesignStats();
            int n = d.Stack.Length;
            if (n == 0) { r.Warnings.Add("Foguete vazio."); return r; }

            // segmentos separados por "dec" (o separador abre o estágio de baixo)
            var segOf = new int[n];
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0 && d.Stack[i] == "dec") seg++;
                segOf[i] = seg;
            }
            int segs = seg + 1;
            var wet = new float[segs]; var fuel = new float[segs]; var thr = new float[segs]; var ispW = new float[segs];

            void AddPart(PartDef p, int s, int count)
            {
                float m = p.Mass * count, f = p.Fuel * count;
                r.DryMass += m; r.FuelTotal += f; r.Cost += p.Cost * count; r.PartCount += count;
                r.Crew += p.Crew * count;
                wet[s] += m + f; fuel[s] += f;
                if (p.IsEngine) { float t = p.Thrust * count; thr[s] += t; ispW[s] += t * p.IspVacuum; r.ThrustVac += t; r.HasEngine = true; }
                if (p.Category == PartCategory.Command) r.HasCommand = true;
                if (p.Id == "chute") r.HasChute = true;
            }

            for (int i = 0; i < n; i++) AddPart(GameCatalog.Part(d.Stack[i]), segOf[i], 1);
            if (d.Sides != null)
                foreach (var s in d.Sides)
                    AddPart(GameCatalog.Part(s.Id), segOf[Mathf.Clamp(s.At, 0, n - 1)], Mathf.Max(1, s.Count));

            r.Cost *= priceMultiplier;
            r.WetMass = r.DryMass + r.FuelTotal;

            float above = 0f;
            var tmp = new List<StageStats>();
            for (int s = 0; s < segs; s++)
            {
                // s = 0 é o topo; precisamos do estágio de baixo (último) como nº 1
                float segWet = wet[s];
                if (thr[s] > 0 && fuel[s] > 0)
                {
                    float isp = ispW[s] / thr[s];
                    float m0 = 0f;
                    for (int k = 0; k <= s; k++) m0 += wet[k];
                    float m1 = m0 - fuel[s];
                    tmp.Add(new StageStats { Thrust = thr[s], IspVac = isp, Fuel = fuel[s], WetMass = m0, DeltaV = isp * G0 * Mathf.Log(m0 / Mathf.Max(1f, m1)) });
                }
                above += segWet;
            }
            tmp.Reverse();   // primeiro a queimar primeiro
            for (int i = 0; i < tmp.Count; i++) { var st = tmp[i]; st.Number = i + 1; r.Stages.Add(st); r.DeltaV += st.DeltaV; }

            // TWR no solo, com o estágio de baixo
            float bottomThrust = thr[segs - 1];
            if (bottomThrust <= 0) for (int s = segs - 1; s >= 0; s--) if (thr[s] > 0) { bottomThrust = thr[s]; break; }
            r.TWR = bottomThrust / (r.WetMass * G0);

            if (!r.HasCommand) r.Warnings.Add("Sem peça de comando (cápsula ou sonda).");
            if (!r.HasEngine) r.Warnings.Add("Sem motor.");
            else if (r.TWR < 1f) r.Warnings.Add("Empuxo/peso abaixo de 1: não decola da Terra.");
            if (r.Crew > 0 && !r.HasChute) r.Warnings.Add("Tripulado sem paraquedas.");
            return r;
        }
    }
}
