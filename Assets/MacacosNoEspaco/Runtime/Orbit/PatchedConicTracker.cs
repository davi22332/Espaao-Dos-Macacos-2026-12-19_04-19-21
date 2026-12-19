using System;
using System.Collections.Generic;

namespace MacacosNoEspaco.Orbit
{
    public sealed class PatchedConicTracker
    {
        readonly Dictionary<string, string> activeParent = new Dictionary<string, string>(StringComparer.Ordinal);
        public const double EnterThreshold = 0.98;
        public const double ExitThreshold = 1.02;

public string UpdateVesselParent(OrbitVessel vessel, OrbitBody fallbackParent, IList<OrbitBody> bodies)
        {
            string currentId=string.IsNullOrEmpty(vessel.ReferenceBodyId)?fallbackParent.Id:vessel.ReferenceBodyId;
            OrbitBody current=Find(bodies,currentId)??fallbackParent;
            Vector3d absolute=vessel.PositionMeters+current.PositionMeters;
            if(current.ParentId!=null)
            {
                OrbitBody parent=Find(bodies,current.ParentId);
                double exitSoi=current.SphereOfInfluenceMeters(parent==null?0:parent.MassKg);
                if(parent!=null && (absolute-current.PositionMeters).Magnitude>exitSoi*ExitThreshold)
                    return parent.Id;
            }
            foreach(OrbitBody child in current.Children)
            {
                double enterSoi=child.SphereOfInfluenceMeters(current.MassKg);
                if(enterSoi>0 && (absolute-child.PositionMeters).Magnitude<enterSoi*EnterThreshold)
                    return child.Id;
            }
            return current.Id;
        }

        
public string UpdateParent(OrbitBody body, IList<OrbitBody> bodies)
        {
            string current;
            activeParent.TryGetValue(body.Id, out current);
            OrbitBody best = null;
            double bestRatio = double.PositiveInfinity;
            foreach (OrbitBody candidate in bodies)
            {
                if (candidate.Id == body.Id || candidate.MassKg <= body.MassKg) continue;
                double soi = body.SphereOfInfluenceMeters(candidate.MassKg);
                if (soi <= 0) continue;
                double distance = (body.PositionMeters - candidate.PositionMeters).Magnitude;
                double ratio = distance / soi;
                if (ratio < bestRatio) { bestRatio = ratio; best = candidate; }
            }

            if (best == null) { activeParent.Remove(body.Id); return null; }
            if (current == null)
            {
                if (bestRatio < EnterThreshold) current = best.Id;
            }
            else
            {
                OrbitBody parent = Find(bodies, current);
                double parentRatio = parent == null ? double.PositiveInfinity :
                    (body.PositionMeters - parent.PositionMeters).Magnitude / body.SphereOfInfluenceMeters(parent.MassKg);
                if (best.Id != current && bestRatio < EnterThreshold) current = best.Id;
                else if (parentRatio > ExitThreshold) current = bestRatio < ExitThreshold ? best.Id : null;
            }
            if (current == null) activeParent.Remove(body.Id); else activeParent[body.Id] = current;
            return current;
        }

        public static List<OrbitSegment> Predict(Func<double, Vector3d> positionAtSeconds, double totalSeconds, int segments = 5, int samplesPerSegment = 24)
        {
            var result = new List<OrbitSegment>();
            segments = Math.Max(1, Math.Min(5, segments));
            samplesPerSegment = Math.Max(2, samplesPerSegment);
            for (int s=0;s<segments;s++)
            {
                double t0=totalSeconds*s/segments, t1=totalSeconds*(s+1)/segments;
                var points=new List<Vector3d>();
                for(int i=0;i<=samplesPerSegment;i++) points.Add(positionAtSeconds(t0+(t1-t0)*i/samplesPerSegment));
                result.Add(new OrbitSegment(t0,t1,points));
            }
            return result;
        }

        static OrbitBody Find(IList<OrbitBody> bodies,string id)
        { for(int i=0;i<bodies.Count;i++) if(bodies[i].Id==id) return bodies[i]; return null; }
    }

    public sealed class OrbitSegment
    {
        public readonly double StartSeconds, EndSeconds;
        public readonly IReadOnlyList<Vector3d> Points;
        public OrbitSegment(double start,double end,IReadOnlyList<Vector3d> points)
        { StartSeconds=start; EndSeconds=end; Points=points; }
    }
}