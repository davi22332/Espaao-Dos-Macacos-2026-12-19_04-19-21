using System;
using System.Collections.Generic;

namespace MacacosNoEspaco.Orbit
{
    public static class OrbitGravitySolver
    {
        public const double G = 6.67430e-11;
public static Vector3d AccelerationAt(Vector3d position, IList<OrbitBody> bodies, int selfIndex = -1)
        {
            Vector3d acceleration = Vector3d.zero;
            for (int i=0;i<bodies.Count;i++)
            {
                if(i==selfIndex || bodies[i].MassKg<=0) continue;
                Vector3d delta=bodies[i].PositionMeters-position;
                double r2=Math.Max(delta.SqrMagnitude,1.0);
                acceleration += delta * (G*bodies[i].MassKg/(r2*Math.Sqrt(r2)));
            }
            return acceleration;
        }

        public static double AdaptiveStep(IList<OrbitBody> bodies, double maxStep, double minStep)
        {
            double step = maxStep;
            for (int i = 0; i < bodies.Count; i++)
            {
                Vector3d a = AccelerationAt(bodies[i].PositionMeters, bodies, i);
                double scale = Math.Max(1.0, bodies[i].PositionMeters.Magnitude);
                double local = Math.Sqrt(0.01 * scale / Math.Max(a.Magnitude, 1e-12));
                step = Math.Min(step, local);
            }
            return Math.Max(minStep, step);
        }

        public static void VerletStep(IList<OrbitBody> bodies, double dt)
        {
            var accelerations = new Vector3d[bodies.Count];
            for (int i = 0; i < bodies.Count; i++)
                accelerations[i] = AccelerationAt(bodies[i].PositionMeters, bodies, i);
            for (int i = 0; i < bodies.Count; i++)
            {
                OrbitBody b = bodies[i];
                Vector3d next = b.PositionMeters + b.VelocityMetersPerSecond * dt + accelerations[i] * (0.5 * dt * dt);
                Vector3d nextA = AccelerationAt(next, bodies, i);
                b.VelocityMetersPerSecond += (accelerations[i] + nextA) * (0.5 * dt);
                b.PositionMeters = next;
            }
        }
    }
}