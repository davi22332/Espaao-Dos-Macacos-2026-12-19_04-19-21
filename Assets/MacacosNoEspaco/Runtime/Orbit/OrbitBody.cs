using System;
using UnityEngine;

namespace MacacosNoEspaco.Orbit
{
    [Serializable]
    public sealed class OrbitBody
    {
        public string Id;
        public string Name;
        public string ParentId;
        public double SurfaceGravity;
        public double RotationPeriodSeconds;
        public double AtmosphereDensityKgM3;
        public double AtmosphereScaleHeightMeters;
        public double GravitationalParameter;
        public double SphereOfInfluenceRadiusMeters;
        public string ColorHex;
        public string SkyColorHex;
        public bool IsGasGiant, IsStar, IsLocked;
        public readonly System.Collections.Generic.List<OrbitBody> Children = new System.Collections.Generic.List<OrbitBody>();
        
public double MassKg;
        public double RadiusKm;
        public double SemiMajorAxisKm;
        public double Eccentricity;
        public double InclinationDegrees;
        public double LongitudeAscendingNodeDegrees;
        public double ArgumentPeriapsisDegrees;
        public double MeanAnomalyAtEpochDegrees;
        public double OrbitalPeriodDays;
        public Vector3d PositionMeters;
        public Vector3d VelocityMetersPerSecond;

        public double SphereOfInfluenceMeters(double parentMassKg)
        {
            if (parentMassKg <= 0 || SemiMajorAxisKm <= 0) return 0;
            return Math.Max(SemiMajorAxisKm * 1000.0 * Math.Pow(GravitationalParameter / (6.67430e-11 * parentMassKg), 0.4), SphereOfInfluenceRadiusMeters);
        }
    }

    [Serializable]
    public struct Vector3d
    {
        public double x, y, z;
        public Vector3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3d zero => new Vector3d(0, 0, 0);
        public double SqrMagnitude => x * x + y * y + z * z;
        public double Magnitude => Math.Sqrt(SqrMagnitude);
        public Vector3 ToVector3() => new Vector3((float)x, (float)y, (float)z);
        public static Vector3d operator +(Vector3d a, Vector3d b) => new Vector3d(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3d operator -(Vector3d a, Vector3d b) => new Vector3d(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3d operator *(Vector3d a, double b) => new Vector3d(a.x*b,a.y*b,a.z*b);
        public static Vector3d operator /(Vector3d a, double b) => new Vector3d(a.x/b,a.y/b,a.z/b);
    }
}