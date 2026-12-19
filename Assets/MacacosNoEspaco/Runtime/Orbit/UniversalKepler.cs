using System;

namespace MacacosNoEspaco.Orbit
{
    public static class UniversalKepler
    {
        const double G = OrbitGravitySolver.G;
public static bool Propagate(Vector3d r0, Vector3d v0, double mu, double dt, out Vector3d r, out Vector3d v)
        {
            r = r0;
            v = v0;
            double r0m = r0.Magnitude;
            if (!IsFinite(mu) || !IsFinite(dt) || !IsFinite(r0m) || mu <= 0 || r0m <= 0) return false;
            if (dt == 0) return IsFinite(v0.Magnitude);

            double sqrtMu = Math.Sqrt(mu);
            double vr0 = Dot(r0, v0) / r0m;
            double alpha = 2.0 / r0m - Dot(v0, v0) / mu;
            if (!IsFinite(vr0) || !IsFinite(alpha)) return false;
            double x = Math.Abs(alpha) < 1e-8 ? sqrtMu * dt / r0m : sqrtMu * Math.Abs(alpha) * dt;
            if (!IsFinite(x)) return false;

            bool converged = false;
            for (int i = 0; i < 200; i++)
            {
                double z = alpha * x * x;
                Stumpff(z, out double c, out double s);
                if (!IsFinite(c) || !IsFinite(s)) return false;
                double f = r0m * vr0 / sqrtMu * x * x * c
                         + (1 - alpha * r0m) * x * x * x * s + r0m * x - sqrtMu * dt;
                double fp = r0m * vr0 / sqrtMu * x * (1 - z * s)
                          + (1 - alpha * r0m) * x * x * c + r0m;
                if (!IsFinite(f) || !IsFinite(fp) || Math.Abs(fp) < 1e-14) return false;
                double dx = f / fp;
                if (!IsFinite(dx)) return false;
                x -= dx;
                if (!IsFinite(x)) return false;
                if (Math.Abs(dx) < 1e-9) { converged = true; break; }
            }
            if (!converged) return false;

            double zz = alpha * x * x;
            Stumpff(zz, out double cc, out double ss);
            if (!IsFinite(cc) || !IsFinite(ss)) return false;
            double fcoef = 1 - x * x / r0m * cc;
            double gcoef = dt - x * x * x / sqrtMu * ss;
            r = r0 * fcoef + v0 * gcoef;
            double rm = r.Magnitude;
            if (!IsFinite(rm) || rm <= 0) { r = r0; v = v0; return false; }
            double fdot = sqrtMu / (rm * r0m) * (alpha * x * x * x * ss - x);
            double gdot = 1 - x * x / rm * cc;
            v = r0 * fdot + v0 * gdot;
            if (!IsFinite(r.x) || !IsFinite(r.y) || !IsFinite(r.z) ||
                !IsFinite(v.x) || !IsFinite(v.y) || !IsFinite(v.z))
            {
                r = r0; v = v0;
                return false;
            }
            return true;
        }

        static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        static double Dot(Vector3d a, Vector3d b) => a.x*b.x+a.y*b.y+a.z*b.z;
static void Stumpff(double z, out double c, out double s)
        {
            if (z > 1e-8)
            {
                double q = Math.Sqrt(z);
                c = (1 - Math.Cos(q)) / z;
                s = (q - Math.Sin(q)) / (q * q * q);
            }
            else if (z < -2500)
            {
                c = double.NaN;
                s = double.NaN;
            }
            else if (z < -1e-8)
            {
                double q = Math.Sqrt(-z);
                c = (Math.Cosh(q) - 1) / (-z);
                s = (Math.Sinh(q) - q) / (q * q * q);
            }
            else
            {
                c = 0.5;
                s = 1.0 / 6.0;
            }
        }
    }
}