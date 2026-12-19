using System;
using MacacosNoEspaco.Data;


    public sealed class OrbitStage
    {
        public double DryMassKg, FuelKg, ThrustNewtons, SpecificImpulseSeconds;
    }
namespace MacacosNoEspaco.Orbit
{
    public sealed class OrbitVessel
    {
        public string ReferenceBodyId = "terra";
        
public RocketDesign Design;
        public string Name;
        public Vector3d PositionMeters, VelocityMetersPerSecond, ThrustDirection;
        public double DryMassKg, FuelKg, ThrustNewtons, SpecificImpulseSeconds;
        public System.Collections.Generic.List<string> CrewNames = new System.Collections.Generic.List<string>();
        
        public bool LandedOnSurface;
public bool EngineActive;
        public double Throttle;
        public double PitchRadians;
        
        public readonly System.Collections.Generic.List<OrbitStage> Stages = new System.Collections.Generic.List<OrbitStage>();
        
        public bool StageStarted;
public int StageIndex;

        public double DragAreaM2;
        public double Heat;
        public double HeatLimit = 100;
        public bool Crashed;
public double InitialFuelKg;
        public double RemainingDeltaV => SpecificImpulseSeconds > 0 && MassKg > DryMassKg ? SpecificImpulseSeconds * DesignStats.G0 * Math.Log(MassKg / Math.Max(DryMassKg, 1e-9)) : 0;
        public double MassKg => DryMassKg + FuelKg;

public static OrbitVessel FromDesign(RocketDesign design, Vector3d position, Vector3d velocity)
        {
            DesignStats stats = DesignStats.Compute(design);
            if (!stats.HasCommand || !stats.HasEngine || stats.WetMass <= 0)
                throw new ArgumentException("O projeto precisa de comando, motor e massa positiva.");
            var vessel = new OrbitVessel
            {
                Name = design.Name, Design = design, PositionMeters = position, VelocityMetersPerSecond = velocity,
                DragAreaM2 = ComputeDragArea(design),
                DryMassKg = stats.DryMass, FuelKg = stats.FuelTotal, InitialFuelKg = stats.FuelTotal,
                EngineActive = false, Throttle = 0, PitchRadians = 0
            };
            for (int i = 0; i < stats.Stages.Count; i++)
            {
                StageStats source = stats.Stages[i];
                double upperMass = i + 1 < stats.Stages.Count ? stats.Stages[i + 1].WetMass : 0;
                double stageDry = Math.Max(0, source.WetMass - upperMass - source.Fuel);
                vessel.Stages.Add(new OrbitStage
                {
                    DryMassKg = stageDry, FuelKg = source.Fuel,
                    ThrustNewtons = source.Thrust, SpecificImpulseSeconds = source.IspVac
                });
            }
            if (vessel.Stages.Count > 0)
            {
                double accountedDry = 0;
                foreach (OrbitStage stage in vessel.Stages) accountedDry += stage.DryMassKg;
                vessel.Stages[vessel.Stages.Count - 1].DryMassKg += Math.Max(0, stats.DryMass - accountedDry);
                vessel.ThrustNewtons = vessel.Stages[0].ThrustNewtons;
                vessel.SpecificImpulseSeconds = vessel.Stages[0].SpecificImpulseSeconds;
            }
            else
            {
                vessel.ThrustNewtons = stats.ThrustVac;
                vessel.SpecificImpulseSeconds = stats.ThrustVac > 0 ? 1 : 0;
            }
            return vessel;
        }

static double ComputeDragArea(RocketDesign design)
        {
            double frontal = 0, lateral = 0;
            if (design.Stack != null)
                foreach (string id in design.Stack)
                    AddDragArea(GameCatalog.Part(id), 1, ref frontal, ref lateral);
            if (design.Sides != null)
                foreach (SideGroup side in design.Sides)
                    AddDragArea(GameCatalog.Part(side.Id), Math.Max(1, side.Count), ref frontal, ref lateral);
            return Math.Max(0.01, Math.PI * 0.25 * frontal + lateral * 0.1);
        }

        static void AddDragArea(PartDef part, int count, ref double frontal, ref double lateral)
        {
            if (part == null || part.Width <= 0 || part.Height <= 0) return;
            double cd = Math.Max(0, part.DragCoefficient);
            double width = part.Width;
            double height = part.Height;
            if (part.IsSide)
            {
                lateral += 0.35 * count * (Math.PI * width * width * 0.25 + width * height * 0.06);
                frontal = Math.Max(frontal, cd * width * width * count * 0.35);
            }
            else
            {
                frontal = Math.Max(frontal, cd * width * width);
                lateral += cd * width * height;
            }
        }


public bool AdvanceStage()
        {
            if (!StageStarted)
            {
                StageStarted = true;
                if (Throttle <= 0) Throttle = 1;
                EngineActive = StageIndex < Stages.Count
                    ? Stages[StageIndex].FuelKg > 0 && Stages[StageIndex].ThrustNewtons > 0
                    : FuelKg > 0 && ThrustNewtons > 0;
                return EngineActive;
            }
            if (StageIndex + 1 >= Stages.Count)
            {
                EngineActive = false;
                Throttle = 0;
                return false;
            }
            OrbitStage discarded = Stages[StageIndex];
            DryMassKg = Math.Max(0, DryMassKg - discarded.DryMassKg);
            FuelKg = Math.Max(0, FuelKg - discarded.FuelKg);
            discarded.FuelKg = 0;
            StageIndex++;
            OrbitStage next = Stages[StageIndex];
            ThrustNewtons = next.ThrustNewtons;
            SpecificImpulseSeconds = next.SpecificImpulseSeconds;
            if (Throttle <= 0) Throttle = 1;
            EngineActive = next.FuelKg > 0 && next.ThrustNewtons > 0;
            return EngineActive;
        }


public void Burn(double dt)
        {
            if (!EngineActive || Throttle <= 0 || FuelKg <= 0 || ThrustNewtons <= 0 || SpecificImpulseSeconds <= 0 || MassKg <= 0) return;
            OrbitStage activeStage = StageIndex < Stages.Count ? Stages[StageIndex] : null;
            double availableFuel = activeStage != null ? Math.Min(FuelKg, activeStage.FuelKg) : FuelKg;
            if (availableFuel <= 1e-8)
            {
                EngineActive = false;
                if (StageIndex + 1 >= Stages.Count) Throttle = 0;
                return;
            }
            double effectiveThrust = ThrustNewtons * Math.Max(0, Math.Min(1, Throttle));
            double flow = effectiveThrust / (DesignStats.G0 * SpecificImpulseSeconds);
            double used = Math.Min(availableFuel, flow * dt);
            double actualDt = used / flow;
            double radius = Math.Max(PositionMeters.Magnitude, 1.0);
            Vector3d radial = PositionMeters / radius;
            Vector3d tangent = new Vector3d(-radial.y, radial.x, 0);
            ThrustDirection = radial * Math.Cos(PitchRadians) + tangent * Math.Sin(PitchRadians);
            VelocityMetersPerSecond += ThrustDirection * (effectiveThrust / Math.Max(MassKg, 1e-9) * actualDt);
            FuelKg = Math.Max(0, FuelKg - used);
            if (activeStage != null) activeStage.FuelKg = Math.Max(0, activeStage.FuelKg - used);
            if (activeStage != null && activeStage.FuelKg <= 1e-8)
            {
                activeStage.FuelKg = 0;
                EngineActive = false;
                if (StageIndex + 1 >= Stages.Count) Throttle = 0;
            }
            else if (FuelKg <= 1e-8)
            {
                FuelKg = 0;
                EngineActive = false;
                Throttle = 0;
            }
        }
    }
}