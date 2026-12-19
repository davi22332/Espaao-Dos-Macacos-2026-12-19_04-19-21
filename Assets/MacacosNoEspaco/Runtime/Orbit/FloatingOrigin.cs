using System;
using System.Collections.Generic;

namespace MacacosNoEspaco.Orbit
{
    public sealed class FloatingOrigin
    {
        public Vector3d OffsetMeters { get; private set; }
        public double ShiftDistanceMeters { get; set; } = 10000;
        public event Action<Vector3d> Shifted;

public bool Update(Vector3d observerPosition)
        {
            Vector3d localPosition = observerPosition - OffsetMeters;
            if (localPosition.Magnitude < ShiftDistanceMeters) return false;
            OffsetMeters += localPosition;
            Shifted?.Invoke(localPosition);
            return true;
        }

        public Vector3d ToLocal(Vector3d absolute) => absolute - OffsetMeters;
        public Vector3d ToAbsolute(Vector3d local) => local + OffsetMeters;
    }
}