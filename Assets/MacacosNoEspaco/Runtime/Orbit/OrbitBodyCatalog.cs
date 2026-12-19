
using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;

namespace MacacosNoEspaco.Orbit
{
    [NoAutoStaticsCleanup]
    
public static class OrbitBodyCatalog
    {
        public const double DisplayScale = 0.1;
        public static readonly IReadOnlyList<OrbitBody> Bodies = new List<OrbitBody>
        {
            B("Sun","Sol",null,1.9885e30,695700,0,0,0,0,0,0),
            B("Mercury","Mercúrio","Sun",3.3011e23,2440,57900000,.206,7.0,48.3,29.1,174.8),
            B("Venus","Vênus","Sun",4.8675e24,6052,108200000,.007,3.4,76.7,54.9,50.4),
            B("Earth","Terra","Sun",5.9722e24,6371,149600000,.017,0,0,102.9,357.5),
            B("Moon","Lua","Earth",7.346e22,1737.4,384400,.0549,5.145,125.1,318.2,115.4),
            B("Mars","Marte","Sun",6.4171e23,3389.5,228000000,.094,1.85,49.6,286.5,19.4),
            B("Phobos","Fobos","Mars",1.0659e16,11.27,9376,.0151,1.08,0,0,0),
            B("Deimos","Deimos","Mars",1.4762e15,6.2,23463,.0002,1.79,0,0,0),
            B("Jupiter","Júpiter","Sun",1.8982e27,69911,778500000,.049,1.3,100.5,273.9,20.0),
            B("Io","Io","Jupiter",8.9319e22,1821.6,421700,.0041,.036,43.98,84.1,171.0),
            B("Europa","Europa","Jupiter",4.7998e22,1560.8,671100,.009,.466,219.1,88.97,180.0),
            B("Ganymede","Ganimedes","Jupiter",1.4819e23,2634.1,1070400,.0013,.177,63.6,192.4,317.5),
            B("Callisto","Calisto","Jupiter",1.0759e23,2410.3,1882700,.0074,.192,298.8,52.6,181.4),
            B("Saturn","Saturno","Sun",5.6834e26,58232,1432000000,.052,2.49,113.7,339.4,317.0),
            B("Titan","Titã","Saturn",1.3452e23,2574.7,1221870,.0288,.348,28.1,186.6,163.3),
            B("Uranus","Urano","Sun",8.6810e25,25362,2867000000,.047,0.77,74.0,96.7,142.2),
            B("Neptune","Netuno","Sun",1.0241e26,24622,4515000000,.009,1.77,131.8,273.2,256.2),
            B("Pluto","Plutão","Sun",1.303e22,1188.3,5906000000,.249,17.16,110.3,113.8,14.5)
        };

        static OrbitBody B(string id,string name,string parent,double mass,double radiusKm,double aKm,double e,double inc,double lan,double arg,double mean)
        {
            return new OrbitBody { Id=id, Name=name, ParentId=parent, MassKg=mass, RadiusKm=radiusKm*DisplayScale,
                SemiMajorAxisKm=aKm*DisplayScale, Eccentricity=e, InclinationDegrees=inc,
                LongitudeAscendingNodeDegrees=lan, ArgumentPeriapsisDegrees=arg, MeanAnomalyAtEpochDegrees=mean };
        }
    }
}