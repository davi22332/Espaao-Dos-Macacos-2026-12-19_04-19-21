using System;
using System.Collections.Generic;

namespace MacacosNoEspaco.Orbit
{
    public static class OrbitForecast
    {
public static List<OrbitSegment> Predict(OrbitVessel body, double mu, double seconds, int patches = 5, int samplesPerPatch = 24)
        {
            return PatchedConicTracker.Predict(delegate(double t)
            {
                Vector3d r, v;
                if (!UniversalKepler.Propagate(body.PositionMeters, body.VelocityMetersPerSecond, mu, t, out r, out v))
                    return body.PositionMeters;
                return r;
            }, seconds, patches, samplesPerPatch);
        }
    

public static List<OrbitSegment> PredictPatched(OrbitVessel vessel, OrbitBody startBody, IList<OrbitBody> bodies, double epochSeconds, double horizonSeconds, int maxPatches = 5, int samplesPerPatch = 24)
        {
            var result = new List<OrbitSegment>();
            if (startBody == null || horizonSeconds <= 0) return result;
            maxPatches = Math.Max(1, Math.Min(5, maxPatches));
            samplesPerPatch = Math.Max(2, samplesPerPatch);
            OrbitBody current = startBody;
            Vector3d r0 = vessel.PositionMeters, v0 = vessel.VelocityMetersPerSecond;
            double elapsed = 0;
            for (int patch = 0; patch < maxPatches && elapsed < horizonSeconds; patch++)
            {
                double patchStart = elapsed, remaining = horizonSeconds - elapsed;
                double step = remaining / samplesPerPatch;
                var points = new List<Vector3d>();
                points.Add(FuturePosition(current, bodies, epochSeconds + elapsed) + r0);
                bool changed = false;
                for (int i = 1; i <= samplesPerPatch; i++)
                {
                    double local = Math.Min(remaining, step * i);
                    if (!UniversalKepler.Propagate(r0, v0, current.GravitationalParameter, local, out Vector3d r, out Vector3d v)) break;
                    double absoluteTime = epochSeconds + patchStart + local;
                    Vector3d bodyPosition = FuturePosition(current, bodies, absoluteTime);
                    Vector3d bodyVelocity = FutureVelocity(current, bodies, absoluteTime);
                    Vector3d absolutePosition = bodyPosition + r, absoluteVelocity = bodyVelocity + v;
                    points.Add(absolutePosition);
                    OrbitBody next = null;
                    if (current.ParentId != null)
                    {
                        OrbitBody parent = FindBody(bodies, current.ParentId);
                        double soi = current.SphereOfInfluenceMeters(parent == null ? 0 : parent.MassKg);
                        if (parent != null && r.Magnitude > soi * PatchedConicTracker.ExitThreshold) next = parent;
                    }
                    if (next == null)
                        foreach (OrbitBody child in current.Children)
                        {
                            double soi = child.SphereOfInfluenceMeters(current.MassKg);
                            if (soi > 0 && (absolutePosition - FuturePosition(child, bodies, absoluteTime)).Magnitude < soi * PatchedConicTracker.EnterThreshold) { next = child; break; }
                        }
                    elapsed = patchStart + local;
                    if (next != null)
                    {
                        r0 = absolutePosition - FuturePosition(next, bodies, absoluteTime);
                        v0 = absoluteVelocity - FutureVelocity(next, bodies, absoluteTime);
                        current = next; changed = true; break;
                    }
                    if (local >= remaining) break;
                }
                result.Add(new OrbitSegment(patchStart, elapsed, points));
                if (!changed) break;
            }
            return result;
        }

        static OrbitBody FindBody(IList<OrbitBody> bodies, string id)
        {
            for (int i = 0; i < bodies.Count; i++) if (bodies[i].Id == id) return bodies[i];
            return null;
        }

        static Vector3d FuturePosition(OrbitBody body, IList<OrbitBody> bodies, double time)
        {
            if (body == null || body.ParentId == null) return Vector3d.zero;
            OrbitBody parent = FindBody(bodies, body.ParentId);
            if (parent == null) return Vector3d.zero;
            double radius = body.SemiMajorAxisKm * 1000.0;
            double n = Math.Sqrt(OrbitGravitySolver.G * parent.MassKg / (radius * radius * radius));
            double angle = body.MeanAnomalyAtEpochDegrees * Math.PI / 180.0 - n * time;
            double inc = body.InclinationDegrees * Math.PI / 180.0;
            Vector3d relative = new Vector3d(radius * Math.Cos(angle), radius * Math.Sin(angle) * Math.Cos(inc), radius * Math.Sin(angle) * Math.Sin(inc));
            return FuturePosition(parent, bodies, time) + relative;
        }

        static Vector3d FutureVelocity(OrbitBody body, IList<OrbitBody> bodies, double time)
        {
            if (body == null || body.ParentId == null) return Vector3d.zero;
            OrbitBody parent = FindBody(bodies, body.ParentId);
            if (parent == null) return Vector3d.zero;
            double radius = body.SemiMajorAxisKm * 1000.0;
            double n = Math.Sqrt(OrbitGravitySolver.G * parent.MassKg / (radius * radius * radius));
            double angle = body.MeanAnomalyAtEpochDegrees * Math.PI / 180.0 - n * time;
            double inc = body.InclinationDegrees * Math.PI / 180.0;
            Vector3d relative = new Vector3d(-radius * n * Math.Sin(angle), radius * n * Math.Cos(angle) * Math.Cos(inc), radius * n * Math.Cos(angle) * Math.Sin(inc));
            return FutureVelocity(parent, bodies, time) + relative;
        }
}
}