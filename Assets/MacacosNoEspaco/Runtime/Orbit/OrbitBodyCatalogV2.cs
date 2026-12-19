using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
namespace MacacosNoEspaco.Orbit
{
[NoAutoStaticsCleanup]
public static class OrbitBodyCatalogV2
{
public const double DisplayScale=0.1;
public static readonly IReadOnlyList<OrbitBody> Bodies=new List<OrbitBody>{
B("sol","Sol",null,0,696000,274,2200000,0,0,"#ffcf4a",null,"sun"),B("mercurio","Mercúrio","sol",57900000,2440,3.70,5070000,0,0,"#9b8f86",null,null),B("venus","Vênus","sol",108200000,6052,8.87,21000000,30,7000,"#c99a55","#e9c07a",null),B("terra","Terra","sol",149600000,6371,9.81,86164,1.225,6000,"#3f8f4f","#4aa3ff",null),B("lua","Lua","terra",384400,1737,1.62,0,0,0,"#aeb0b5",null,"lock"),B("marte","Marte","sol",227900000,3390,3.72,88642,.02,9000,"#c4623a","#d9a07a",null),B("fobos","Fobos","marte",9376,11,.0057,0,0,0,"#8a7f78",null,"lock"),B("deimos","Deimos","marte",23458,6,.003,0,0,0,"#9a9088",null,"lock"),B("jupiter","Júpiter","sol",778500000,69911,24.79,35730,.3,27000,"#d8a874","#d9b88a","gas"),B("io","Io","jupiter",421700,1822,1.80,0,0,0,"#e6d36a",null,"lock"),B("europa","Europa","jupiter",671100,1561,1.31,0,0,0,"#cfc6b5",null,"lock"),B("ganimedes","Ganimedes","jupiter",1070400,2634,1.43,0,0,0,"#9a8f84",null,"lock"),B("calisto","Calisto","jupiter",1882700,2410,1.24,0,0,0,"#6f655e",null,"lock"),B("saturno","Saturno","sol",1433500000,58232,10.44,38362,.3,59000,"#e3cf9a","#e8d8a8","gas"),B("tita","Titã","saturno",1221870,2575,1.35,0,5.3,12000,"#c08a35","#c78b2c","lock"),B("urano","Urano","sol",2872500000,25362,8.69,62064,.3,27700,"#8fd8e0","#9fe0e8","gas"),B("netuno","Netuno","sol",4495000000,24622,11.15,57996,.3,19700,"#4a6ee0","#5a7ef0","gas"),B("plutao","Plutão","sol",5906000000,1188,.62,551857,0,0,"#b79f8d",null,null)};
static OrbitBody B(string id,string name,string parent,double axisKm,double radiusKm,double gravity,double rotation,double rho0,double height,string color,string sky,string kind)
{
double r=radiusKm*1000*DisplayScale,a=axisKm*1000*DisplayScale,gm=gravity*r*r;
return new OrbitBody{Id=id,Name=name,ParentId=parent,MassKg=gm/OrbitGravitySolver.G,RadiusKm=radiusKm*DisplayScale,SemiMajorAxisKm=axisKm*DisplayScale,SurfaceGravity=gravity,RotationPeriodSeconds=rotation,AtmosphereDensityKgM3=rho0,AtmosphereScaleHeightMeters=height,GravitationalParameter=gm,SphereOfInfluenceRadiusMeters=r*12,ColorHex=color,SkyColorHex=sky??"#000000",IsStar=kind=="sun",IsGasGiant=kind=="gas",IsLocked=kind=="lock"};
}
}
}