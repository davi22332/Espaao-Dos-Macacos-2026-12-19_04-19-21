using System;
using Unity.Mathematics;

namespace MacacosNoEspaco.Orbital
{
    /// <summary>Elementos orbitais instantâneos no plano XZ (x,y do double2 = x,z do mundo).</summary>
    public struct OrbitInfo
    {
        public double Mu, Radius, Speed, SpecificEnergy, AngularMomentum;
        public double SemiMajor, Ecc, Periapsis, Apoapsis, Period, ArgPe, TrueAnomaly;
        public bool Bound;
        public double2 EccVec;
    }

    public static class OrbitMath
    {
        public const double Tau = Math.PI * 2.0;
        public const double G0 = 9.80665;

        public static OrbitInfo FromState(double2 r, double2 v, double mu)
        {
            var o = new OrbitInfo { Mu = mu };
            double rm = math.length(r), v2 = math.dot(v, v);
            o.Radius = rm; o.Speed = math.sqrt(v2);
            o.SpecificEnergy = v2 * 0.5 - mu / rm;
            o.AngularMomentum = r.x * v.y - r.y * v.x;
            double rv = math.dot(r, v);
            o.EccVec = ((v2 - mu / rm) * r - rv * v) / mu;
            o.Ecc = math.length(o.EccVec);
            o.ArgPe = math.atan2(o.EccVec.y, o.EccVec.x);
            o.Bound = o.SpecificEnergy < 0;
            if (Math.Abs(o.SpecificEnergy) > 1e-12)
            {
                o.SemiMajor = -mu / (2.0 * o.SpecificEnergy);
                o.Periapsis = o.SemiMajor * (1.0 - o.Ecc);
                if (o.Bound)
                {
                    o.Apoapsis = o.SemiMajor * (1.0 + o.Ecc);
                    o.Period = Tau * Math.Sqrt(o.SemiMajor * o.SemiMajor * o.SemiMajor / mu);
                }
                else { o.Apoapsis = double.PositiveInfinity; o.Period = double.PositiveInfinity; }
            }
            else
            {
                double p = o.AngularMomentum * o.AngularMomentum / mu;
                o.Periapsis = p / 2.0; o.Apoapsis = double.PositiveInfinity; o.Period = double.PositiveInfinity; o.SemiMajor = double.PositiveInfinity;
            }
            double ang = math.atan2(r.y, r.x) - o.ArgPe;
            if (o.Ecc < 1e-9) ang = 0;
            o.TrueAnomaly = ang;
            return o;
        }

        static void Stumpff(double z, out double c, out double s)
        {
            if (z > 1e-6) { double q = Math.Sqrt(z); c = (1 - Math.Cos(q)) / z; s = (q - Math.Sin(q)) / (q * q * q); }
            else if (z < -1e-6) { double q = Math.Sqrt(-z); c = (Math.Cosh(q) - 1) / -z; s = (Math.Sinh(q) - q) / (q * q * q); }
            else { c = 0.5 - z / 24.0 + z * z / 720.0; s = 1.0 / 6.0 - z / 120.0 + z * z / 5040.0; }
        }

        /// <summary>Propaga um estado kepleriano (variáveis universais com funções de Stumpff). Vale para elipse, parábola e hipérbole.</summary>
        public static void Kepler(double2 r0, double2 v0, double dt, double mu, out double2 r, out double2 v)
        {
            if (dt == 0) { r = r0; v = v0; return; }
            double r0m = math.length(r0), sq = Math.Sqrt(mu);
            double alpha = 2.0 / r0m - math.dot(v0, v0) / mu;
            double dot = math.dot(r0, v0);
            if (alpha > 1e-12)
            {
                double period = Tau / (Math.Sqrt(mu) * Math.Pow(alpha, 1.5));
                dt %= period;
                if (Math.Abs(dt) < 1e-9) { r = r0; v = v0; return; }
            }

            double chi = alpha > 1e-12 ? sq * dt * alpha : sq * dt / r0m;
            for (int i = 0; i < 100; i++)
            {
                double z = alpha * chi * chi;
                Stumpff(z, out double C, out double S);
                double F = dot / sq * chi * chi * C + (1 - alpha * r0m) * chi * chi * chi * S + r0m * chi - sq * dt;
                double dF = dot / sq * chi * (1 - z * S) + (1 - alpha * r0m) * chi * chi * C + r0m;
                if (dF == 0 || double.IsNaN(dF)) break;
                double step = F / dF;
                chi -= step;
                if (Math.Abs(step) < 1e-10 * Math.Max(1.0, Math.Abs(chi))) break;
            }
            {
                double z = alpha * chi * chi;
                Stumpff(z, out double C, out double S);
                double f = 1 - chi * chi / r0m * C;
                double g = dt - chi * chi * chi / sq * S;
                r = f * r0 + g * v0;
                double rm = math.length(r);
                double fd = sq / (rm * r0m) * chi * (z * S - 1);
                double gd = 1 - chi * chi / rm * C;
                v = fd * r0 + gd * v0;
            }
        }

        public static double CircularSpeed(double mu, double r) => Math.Sqrt(mu / r);
    }
}
