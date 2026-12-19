using System;

using MacacosNoEspaco.Data;
using System.Collections.Generic;

namespace MacacosNoEspaco.Orbit
{
public sealed class OrbitSimulation
    {
        public const double SecondsPerDay = 86400.0;
        public readonly List<OrbitBody> Bodies = new List<OrbitBody>();
        public readonly List<OrbitVessel> Vessels = new List<OrbitVessel>();
        public readonly FloatingOrigin Origin = new FloatingOrigin();
        public readonly PatchedConicTracker Patches = new PatchedConicTracker();
        public double TimeSeconds { get; private set; }
        public double MaxStepSeconds = 3600;
        public double MinStepSeconds = 0.02;
        public double TimeScale = 1;

public OrbitSimulation()
        {
            foreach (OrbitBody source in OrbitBodyCatalogV2.Bodies)
            {
                Bodies.Add(new OrbitBody
                {
                    Id=source.Id, Name=source.Name, ParentId=source.ParentId, MassKg=source.MassKg,
                    RadiusKm=source.RadiusKm, SemiMajorAxisKm=source.SemiMajorAxisKm,
                    SurfaceGravity=source.SurfaceGravity, RotationPeriodSeconds=source.RotationPeriodSeconds,
                    AtmosphereDensityKgM3=source.AtmosphereDensityKgM3, AtmosphereScaleHeightMeters=source.AtmosphereScaleHeightMeters,
                    GravitationalParameter=source.GravitationalParameter, SphereOfInfluenceRadiusMeters=source.SphereOfInfluenceRadiusMeters,
                    ColorHex=source.ColorHex, SkyColorHex=source.SkyColorHex, IsStar=source.IsStar, IsGasGiant=source.IsGasGiant,
                    IsLocked=source.IsLocked, MeanAnomalyAtEpochDegrees=source.MeanAnomalyAtEpochDegrees
                });
            }
            foreach(OrbitBody body in Bodies)
            {
                OrbitBody parent=Find(body.ParentId);
                if(parent!=null) parent.Children.Add(body);
            }
            InitializeEpoch();
        }

public OrbitVessel Launch(RocketDesign design, double altitudeMeters = 10)
        {
            OrbitBody earth = Find("terra");
            if (earth == null) throw new InvalidOperationException("Terra (id 'terra') não está no catálogo orbital.");
            Vector3d radial = new Vector3d(-1,0,0); // lado voltado ao Sol: lançamento de dia
            double radius = earth.RadiusKm * 1000.0 + altitudeMeters;
            Vector3d absolutePosition = earth.PositionMeters + radial * radius;
            var vessel = OrbitVessel.FromDesign(design, absolutePosition - earth.PositionMeters, Vector3d.zero);
            vessel.ReferenceBodyId = earth.Id;
            vessel.ThrustDirection = radial;
            vessel.Throttle = 0;
            vessel.LandedOnSurface = true;
            Vessels.Add(vessel);
            return vessel;
        }

public void Advance(double elapsedSeconds)
        {
            double remaining = Math.Max(0, elapsedSeconds * TimeScale);
            double t = TimeSeconds;
            int guard = 0;
            while (remaining > 0 && guard++ < 100000)
            {
                foreach (OrbitBody body in Bodies) UpdateBodyAnalytic(body, t);
                double dt = Math.Min(remaining, AdaptiveStepForVessels());
                for (int i = 0; i < Vessels.Count; i++) AdvanceVessel(Vessels[i], dt);
                t += dt;
                remaining -= dt;
            }
            TimeSeconds = t;
            foreach (OrbitBody body in Bodies) UpdateBodyAnalytic(body, TimeSeconds);
        }

double AdaptiveStepForVessels()
        {
            double step = MaxStepSeconds;
            foreach (OrbitVessel vessel in Vessels)
            {
                OrbitBody center = Find(vessel.ReferenceBodyId);
                if (center == null) continue;
                double radius = Math.Max(vessel.PositionMeters.Magnitude, 1.0);
                double acceleration = center.GravitationalParameter / (radius * radius);
                double local = Math.Sqrt(0.01 * radius / Math.Max(acceleration, 1e-12));
                step = Math.Min(step, local);
                if (vessel.LandedOnSurface) step = Math.Min(step, 0.1);
                double altitude = radius - center.RadiusKm * 1000.0;
                if (center.AtmosphereDensityKgM3 > 0 && altitude < Math.Max(center.AtmosphereScaleHeightMeters, 1.0) * 20.0)
                    step = Math.Min(step, 1.0);
            }
            return Math.Max(MinStepSeconds, step);
        }


void AdvanceVessel(OrbitVessel vessel, double dt)
        {
            if (vessel.Crashed) return;
            OrbitBody center = Find(vessel.ReferenceBodyId);
            if (center == null) return;
            double radius = Math.Max(vessel.PositionMeters.Magnitude, 1.0);
            Vector3d radial = vessel.PositionMeters / radius;

            if (vessel.LandedOnSurface)
            {
                double gravity = center.GravitationalParameter / (radius * radius);
                double radialAcceleration = vessel.EngineActive
                    ? vessel.ThrustNewtons * Math.Max(0, Math.Min(1, vessel.Throttle)) * Math.Cos(vessel.PitchRadians) / Math.Max(vessel.MassKg, 1e-9)
                    : 0;
                if (radialAcceleration <= gravity)
                {
                    vessel.PositionMeters = radial * (center.RadiusKm * 1000.0 + 10.0);
                    vessel.VelocityMetersPerSecond = Vector3d.zero;
                    return;
                }
                vessel.LandedOnSurface = false;
            }

            vessel.Burn(dt);
            double altitude = radius - center.RadiusKm * 1000.0;
            double scaleHeight = Math.Max(center.AtmosphereScaleHeightMeters, 1.0);
            double density = center.AtmosphereDensityKgM3 > 0 && altitude < scaleHeight * 20.0
                ? center.AtmosphereDensityKgM3 * Math.Exp(-Math.Max(0, altitude) / scaleHeight)
                : 0.0;
            double speed = vessel.VelocityMetersPerSecond.Magnitude;
            if (density > 0 && speed > 0 && vessel.DragAreaM2 > 0)
            {
                double k = 0.5 * density * vessel.DragAreaM2 / Math.Max(vessel.MassKg, 1e-9);
                double dragFraction = k * speed * dt / (1.0 + k * speed * dt);
                vessel.VelocityMetersPerSecond -= vessel.VelocityMetersPerSecond * dragFraction;
                double heatFlux = density * speed * speed * speed * 1.2e-8;
                vessel.Heat = Math.Max(0, vessel.Heat + (heatFlux - vessel.Heat * 0.04) * dt);
                if (vessel.Heat > vessel.HeatLimit)
                {
                    vessel.Crashed = true;
                    vessel.EngineActive = false;
                    vessel.Throttle = 0;
                    return;
                }
            }
            else vessel.Heat = Math.Max(0, vessel.Heat - 3.0 * dt);

            double r2 = Math.Max(vessel.PositionMeters.SqrMagnitude, 1);
            Vector3d a = vessel.PositionMeters * (-center.GravitationalParameter / (r2 * Math.Sqrt(r2)));
            Vector3d next = vessel.PositionMeters + vessel.VelocityMetersPerSecond * dt + a * (0.5 * dt * dt);
            double surfaceRadius = center.RadiusKm * 1000.0;
            if (next.Magnitude <= surfaceRadius)
            {
                double radialSpeed = Math.Abs(vessel.VelocityMetersPerSecond.x * radial.x +
                                              vessel.VelocityMetersPerSecond.y * radial.y +
                                              vessel.VelocityMetersPerSecond.z * radial.z);
                if (radialSpeed <= 14.0)
                {
                    vessel.LandedOnSurface = true;
                    vessel.PositionMeters = radial * (surfaceRadius + 10.0);
                    vessel.VelocityMetersPerSecond = Vector3d.zero;
                    vessel.Throttle = 0;
                    return;
                }
                vessel.Crashed = true;
                vessel.EngineActive = false;
                vessel.Throttle = 0;
                vessel.PositionMeters = radial * surfaceRadius;
                vessel.VelocityMetersPerSecond = Vector3d.zero;
                return;
            }
            double nr2 = Math.Max(next.SqrMagnitude, 1);
            Vector3d nextA = next * (-center.GravitationalParameter / (nr2 * Math.Sqrt(nr2)));
            vessel.VelocityMetersPerSecond += (a + nextA) * (0.5 * dt);
            vessel.PositionMeters = next;
            TransitionReference(vessel, center);
        }

        void TransitionReference(OrbitVessel vessel, OrbitBody current)
        {
            OrbitBody next=Find(Patches.UpdateVesselParent(vessel,current,Bodies));
            if(next==null || next.Id==current.Id)return;
            Vector3d absolutePosition=vessel.PositionMeters+current.PositionMeters;
            Vector3d absoluteVelocity=vessel.VelocityMetersPerSecond+current.VelocityMetersPerSecond;
            vessel.PositionMeters=absolutePosition-next.PositionMeters;
            vessel.VelocityMetersPerSecond=absoluteVelocity-next.VelocityMetersPerSecond;
            vessel.ReferenceBodyId=next.Id;
        }

public List<OrbitSegment> PredictVessel(OrbitVessel vessel, int segments = 5, int samplesPerSegment = 24)
        {
            OrbitBody center = Find(vessel.ReferenceBodyId);
            if (center == null) return new List<OrbitSegment>();
            return OrbitForecast.PredictPatched(vessel, center, Bodies, TimeSeconds, SecondsPerDay * 30.0, segments, samplesPerSegment);
        }

        
public Vector3d ToScenePosition(OrbitBody body) => Origin.ToLocal(body.PositionMeters) / 1000.0;
        public Vector3d AbsolutePosition(OrbitVessel vessel) { OrbitBody center=Find(vessel.ReferenceBodyId); return vessel.PositionMeters+(center==null?Vector3d.zero:center.PositionMeters); }
        public Vector3d ToScenePosition(OrbitVessel vessel) => Origin.ToLocal(AbsolutePosition(vessel)) / 1000.0;

void InitializeEpoch()
        {
            foreach (OrbitBody body in Bodies)
                UpdateBodyAnalytic(body, 0);
        }

        static void RotateOrbital(OrbitBody b,double x,double y,double vx,double vy,out Vector3d p,out Vector3d v)
        {
            double d=Math.PI/180, O=b.LongitudeAscendingNodeDegrees*d, i=b.InclinationDegrees*d, w=b.ArgumentPeriapsisDegrees*d;
            double cO=Math.Cos(O),sO=Math.Sin(O),ci=Math.Cos(i),si=Math.Sin(i),cw=Math.Cos(w),sw=Math.Sin(w);
            double m00=cO*cw-sO*sw*ci, m01=-cO*sw-sO*cw*ci;
            double m10=sO*cw+cO*sw*ci, m11=-sO*sw+cO*cw*ci;
            double m20=sw*si, m21=cw*si;
            p=new Vector3d(m00*x+m01*y,m10*x+m11*y,m20*x+m21*y);
            v=new Vector3d(m00*vx+m01*vy,m10*vx+m11*vy,m20*vx+m21*vy);
        }

        OrbitBody Find(string id)
        { foreach(OrbitBody b in Bodies) if(b.Id==id) return b; return null; }
    

void UpdateBodyAnalytic(OrbitBody body, double time)
        {
            if (body.ParentId == null) { body.PositionMeters=Vector3d.zero; body.VelocityMetersPerSecond=Vector3d.zero; return; }
            OrbitBody parent=Find(body.ParentId);
            if(parent==null)return;
            double radius=body.SemiMajorAxisKm*1000.0;
            double n=Math.Sqrt(OrbitGravitySolver.G*parent.MassKg/(radius*radius*radius));
            double a=body.MeanAnomalyAtEpochDegrees*Math.PI/180.0-n*time;
            double inc=body.InclinationDegrees*Math.PI/180.0;
            Vector3d rel=new Vector3d(radius*Math.Cos(a),radius*Math.Sin(a)*Math.Cos(inc),radius*Math.Sin(a)*Math.Sin(inc));
            Vector3d vel=new Vector3d(-radius*n*Math.Sin(a),radius*n*Math.Cos(a)*Math.Cos(inc),radius*n*Math.Cos(a)*Math.Sin(inc));
            body.PositionMeters=parent.PositionMeters+rel;
            body.VelocityMetersPerSecond=parent.VelocityMetersPerSecond+vel;
        }
}
}