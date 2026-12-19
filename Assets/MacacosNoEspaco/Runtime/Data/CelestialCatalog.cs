using System;
using System.Collections.Generic;
using UnityEngine;

namespace MacacosNoEspaco.Data
{
    /// <summary>
    /// Catálogo unificado de corpos celestes — fonte única de verdade.
    /// Contém dados reais (para UI/enciclopédia) e dados escalados (para física orbital).
    /// </summary>
    [CreateAssetMenu(menuName = "Macacos no Espaço/Celestial Catalog", fileName = "CelestialCatalog")]
    public sealed class CelestialCatalogAsset : ScriptableObject
    {
        public const double DefaultPhysicsScale = 0.1; // 1/10 do real para simulação
        public const double G = 6.67430e-11;

        [Serializable]
        public sealed class BodyData
        {
            // Identificação
            public string id;
            public string namePt;
            public string nameEn;
            public string parentId; // null para o Sol

            // Dados REAIS (valor real, escala 1.0) — para UI, enciclopédia, PlanetaryProfileCatalog
            public double realMassKg;
            public double realRadiusKm;
            public double realGravityMps2;
            public double realSemiMajorAxisKm;
            public double realOrbitalPeriodDays;
            public double realOrbitalInclinationDeg;
            public double realOrbitalEccentricity;
            public double realRotationPeriodHours;
            public double realAxialTiltDeg;
            public double realMeanDensityKgM3;
            public double realEscapeVelocityKmS;
            public double realMeanTemperatureC;
            public bool realHasTemperatureRange;
            public double realMinTemperatureC;
            public double realMaxTemperatureC;
            public bool realHasSolidSurface;
            public bool realHasSurfacePressure;
            public double realSurfacePressureKPa;
            public string realAtmosphereComposition;
            public string realInternalStructure;
            public string realSurfaceFeatures;
            public string realRings;
            public string realMagneticField;
            public string realRotationDirection;
            public bool realHasSolarDay;
            public double realSolarDayHours;

            // Dados de FÍSICA (escala configurável) — para OrbitSimulation, OrbitVessel, etc.
            // Calculados automaticamente a partir dos dados reais + scale
            [NonSerialized] public double physicsMassKg;
            [NonSerialized] public double physicsRadiusKm;
            [NonSerialized] public double physicsGravityMps2;
            [NonSerialized] public double physicsSemiMajorAxisKm;
            [NonSerialized] public double physicsGravitationalParameter;
            [NonSerialized] public double physicsSphereOfInfluenceKm;
            [NonSerialized] public double physicsOrbitalPeriodDays;
            [NonSerialized] public double physicsOrbitalInclinationDeg;
            [NonSerialized] public double physicsOrbitalEccentricity;
            [NonSerialized] public double physicsRotationPeriodSeconds;
            [NonSerialized] public double physicsAtmosphereDensityKgM3;
            [NonSerialized] public double physicsAtmosphereScaleHeightM;

            // Visual / render
            public string colorHex;
            public string skyColorHex;
            public bool isStar;
            public bool isGasGiant;
            public bool isTidallyLocked;

            // Dados orbitais completos (para Kepler)
            public double longitudeAscendingNodeDeg;
            public double argumentPeriapsisDeg;
            public double meanAnomalyAtEpochDeg;

            public void RecalculatePhysics(double scale)
            {
                double r = realRadiusKm * 1000.0 * scale; // metros
                double a = realSemiMajorAxisKm * 1000.0 * scale; // metros
                double gm = realGravityMps2 * r * r; // m³/s²

                physicsMassKg = gm / G;
                physicsRadiusKm = realRadiusKm * scale;
                physicsGravityMps2 = realGravityMps2; // gravidade de superfície não escala
                physicsSemiMajorAxisKm = realSemiMajorAxisKm * scale;
                physicsGravitationalParameter = gm;
                physicsSphereOfInfluenceKm = (realSemiMajorAxisKm * scale) * Math.Pow(physicsMassKg / (G * GetParentMass(scale)), 0.4);
                physicsSphereOfInfluenceKm = Math.Max(physicsSphereOfInfluenceKm, physicsRadiusKm * 12.0);

                // Período orbital pela 3ª lei de Kepler: T = 2π * sqrt(a³ / GM_parent)
                double parentGM = GetParentGM(scale);
                if (parentGM > 0 && a > 0)
                {
                    physicsOrbitalPeriodDays = 2.0 * Math.PI * Math.Sqrt(a * a * a / parentGM) / 86400.0;
                }
                else
                {
                    physicsOrbitalPeriodDays = realOrbitalPeriodDays; // fallback
                }

                physicsOrbitalInclinationDeg = realOrbitalInclinationDeg;
                physicsOrbitalEccentricity = realOrbitalEccentricity;
                physicsRotationPeriodSeconds = realRotationPeriodHours * 3600.0;
                physicsAtmosphereDensityKgM3 = 0; // preenchido manualmente se necessário
                physicsAtmosphereScaleHeightM = 0;  // preenchido manualmente se necessário
            }

            double GetParentMass(double scale)
            {
                if (string.IsNullOrEmpty(parentId)) return 0;
                // Será resolvido pelo catálogo pai
                return 0;
            }

            double GetParentGM(double scale)
            {
                if (string.IsNullOrEmpty(parentId)) return 0;
                return 0; // resolvido pelo catálogo
            }
        }

        [SerializeField] private List<BodyData> bodies = new List<BodyData>();
        [SerializeField] private double physicsScale = DefaultPhysicsScale;

        public double PhysicsScale => physicsScale;
        public IReadOnlyList<BodyData> Bodies => bodies;

        private Dictionary<string, BodyData> byId;
        private Dictionary<string, BodyData> byNamePt;

        public void Initialize()
        {
            byId = new Dictionary<string, BodyData>(StringComparer.OrdinalIgnoreCase);
            byNamePt = new Dictionary<string, BodyData>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in bodies)
            {
                byId[b.id] = b;
                byNamePt[b.namePt] = b;
            }
            // Recalcular física para todos
            foreach (var b in bodies)
            {
                b.RecalculatePhysics(physicsScale);
            }
            // Segunda passada para resolver SOI (precisa da massa do pai)
            foreach (var b in bodies)
            {
                if (!string.IsNullOrEmpty(b.parentId) && byId.TryGetValue(b.parentId, out var parent))
                {
                    double parentGM = parent.physicsGravitationalParameter;
                    double a = b.realSemiMajorAxisKm * 1000.0 * physicsScale;
                    double r = b.physicsRadiusKm * 1000.0;
                    double soi = a * Math.Pow(b.physicsMassKg / parent.physicsMassKg, 0.4);
                    b.physicsSphereOfInfluenceKm = Math.Max(soi, r * 12.0 / 1000.0); // km
                }
            }
        }

        public bool TryGetById(string id, out BodyData body) => byId.TryGetValue(id, out body);
        public bool TryGetByNamePt(string namePt, out BodyData body) => byNamePt.TryGetValue(namePt, out body);
        public BodyData GetById(string id) => byId[id];
        public BodyData GetByNamePt(string namePt) => byNamePt[namePt];

        public static CelestialCatalogAsset LoadDefault()
        {
            var asset = Resources.Load<CelestialCatalogAsset>("CelestialCatalog");
            if (asset == null)
            {
                Debug.LogError("CelestialCatalog não encontrado em Resources. Criando padrão...");
                asset = CreateDefault();
            }
            asset.Initialize();
            return asset;
        }

        public static CelestialCatalogAsset CreateDefault()
        {
            var asset = CreateInstance<CelestialCatalogAsset>();
            asset.physicsScale = DefaultPhysicsScale;
            asset.bodies = new List<BodyData>
            {
                // SOL
                new BodyData
                {
                    id = "sol", namePt = "Sol", nameEn = "Sun", parentId = null,
                    realMassKg = 1.9885e30, realRadiusKm = 695700, realGravityMps2 = 274,
                    realSemiMajorAxisKm = 0, realOrbitalPeriodDays = 0, realOrbitalInclinationDeg = 0, realOrbitalEccentricity = 0,
                    realRotationPeriodHours = 600, realAxialTiltDeg = 7.25,
                    realMeanDensityKgM3 = 1408, realEscapeVelocityKmS = 617.7, realMeanTemperatureC = 5500,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = false, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "Plasma, principalmente hidrogênio e hélio",
                    realInternalStructure = "Núcleo de fusão, zona radiativa, zona convectiva, fotosfera, cromosfera e coroa",
                    realSurfaceFeatures = "Manchas solares, proeminências, erupções e ejeções de massa coronal",
                    realRings = "Sem anéis planetários", realMagneticField = "Campo magnético variável",
                    realRotationDirection = "Prograda; rotação diferencial", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#ffcf4a", skyColorHex = "#000000", isStar = true, isGasGiant = false, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 0, argumentPeriapsisDeg = 0, meanAnomalyAtEpochDeg = 0
                },
                // MERCÚRIO
                new BodyData
                {
                    id = "mercurio", namePt = "Mercúrio", nameEn = "Mercury", parentId = "sol",
                    realMassKg = 3.3011e23, realRadiusKm = 2440, realGravityMps2 = 3.70,
                    realSemiMajorAxisKm = 57900000, realOrbitalPeriodDays = 88, realOrbitalInclinationDeg = 7.0, realOrbitalEccentricity = 0.206,
                    realRotationPeriodHours = 1407.6, realAxialTiltDeg = 0.034,
                    realMeanDensityKgM3 = 5429, realEscapeVelocityKmS = 4.3, realMeanTemperatureC = 167,
                    realHasTemperatureRange = true, realMinTemperatureC = -180, realMaxTemperatureC = 430,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "Exosfera de oxigênio, sódio, hidrogênio, hélio e potássio",
                    realInternalStructure = "Grande núcleo rico em ferro, envolvido por manto e crosta silicáticos",
                    realSurfaceFeatures = "Crateras, escarpas antigas e gelo de água em crateras polares",
                    realRings = "Não possui anéis", realMagneticField = "Campo magnético global fraco (~1% da Terra)",
                    realRotationDirection = "Prograda", realHasSolarDay = true, realSolarDayHours = 4222.6,
                    colorHex = "#9b8f86", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 48.3, argumentPeriapsisDeg = 29.1, meanAnomalyAtEpochDeg = 174.8
                },
                // VÊNUS
                new BodyData
                {
                    id = "venus", namePt = "Vênus", nameEn = "Venus", parentId = "sol",
                    realMassKg = 4.8675e24, realRadiusKm = 6052, realGravityMps2 = 8.87,
                    realSemiMajorAxisKm = 108200000, realOrbitalPeriodDays = 224.7, realOrbitalInclinationDeg = 3.4, realOrbitalEccentricity = 0.007,
                    realRotationPeriodHours = 5832.5, realAxialTiltDeg = 177.4,
                    realMeanDensityKgM3 = 5243, realEscapeVelocityKmS = 10.4, realMeanTemperatureC = 464,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 9200,
                    realAtmosphereComposition = "96,5% CO2, 3,5% N2; nuvens de ácido sulfúrico",
                    realInternalStructure = "Núcleo de ferro, manto rochoso quente e crosta",
                    realSurfaceFeatures = "Planícies vulcânicas, vulcões e grandes montanhas",
                    realRings = "Não possui anéis", realMagneticField = "Sem campo magnético global intrínseco",
                    realRotationDirection = "Retrograda", realHasSolarDay = true, realSolarDayHours = 2802,
                    colorHex = "#c99a55", skyColorHex = "#e9c07a", isStar = false, isGasGiant = false, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 76.7, argumentPeriapsisDeg = 54.9, meanAnomalyAtEpochDeg = 50.4
                },
                // TERRA
                new BodyData
                {
                    id = "terra", namePt = "Terra", nameEn = "Earth", parentId = "sol",
                    realMassKg = 5.9722e24, realRadiusKm = 6371, realGravityMps2 = 9.81,
                    realSemiMajorAxisKm = 149600000, realOrbitalPeriodDays = 365.25, realOrbitalInclinationDeg = 0, realOrbitalEccentricity = 0.017,
                    realRotationPeriodHours = 23.9, realAxialTiltDeg = 23.4,
                    realMeanDensityKgM3 = 5514, realEscapeVelocityKmS = 11.2, realMeanTemperatureC = 15,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 101.325,
                    realAtmosphereComposition = "78% N2, 21% O2, 1% outros",
                    realInternalStructure = "Crosta, manto, núcleo externo líquido, núcleo interno sólido (Fe-Ni)",
                    realSurfaceFeatures = "Oceanos (71%), tectônica de placas, vida",
                    realRings = "Não possui anéis", realMagneticField = "Campo magnético global (núcleo externo líquido)",
                    realRotationDirection = "Prograda", realHasSolarDay = true, realSolarDayHours = 24,
                    colorHex = "#3f8f4f", skyColorHex = "#4aa3ff", isStar = false, isGasGiant = false, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 0, argumentPeriapsisDeg = 102.9, meanAnomalyAtEpochDeg = 357.5
                },
                // LUA
                new BodyData
                {
                    id = "lua", namePt = "Lua", nameEn = "Moon", parentId = "terra",
                    realMassKg = 7.346e22, realRadiusKm = 1737.4, realGravityMps2 = 1.62,
                    realSemiMajorAxisKm = 384400, realOrbitalPeriodDays = 27.3217, realOrbitalInclinationDeg = 5.145, realOrbitalEccentricity = 0.0549,
                    realRotationPeriodHours = 655.72, realAxialTiltDeg = 6.68,
                    realMeanDensityKgM3 = 3344, realEscapeVelocityKmS = 2.38, realMeanTemperatureC = -20,
                    realHasTemperatureRange = true, realMinTemperatureC = -178, realMaxTemperatureC = 117,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "Exosfera: He, Ne, H2, Ar",
                    realInternalStructure = "Crosta e manto silicáticos, núcleo pequeno de ferro",
                    realSurfaceFeatures = "Regolito, crateras, gelo em crateras polares",
                    realRings = "Não possui anéis", realMagneticField = "Sem campo global; magnetização crustal localizada",
                    realRotationDirection = "Prograda (síncrona)", realHasSolarDay = true, realSolarDayHours = 708.7,
                    colorHex = "#aeb0b5", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 125.1, argumentPeriapsisDeg = 318.2, meanAnomalyAtEpochDeg = 115.4
                },
                // MARTE
                new BodyData
                {
                    id = "marte", namePt = "Marte", nameEn = "Mars", parentId = "sol",
                    realMassKg = 6.4171e23, realRadiusKm = 3389.5, realGravityMps2 = 3.72,
                    realSemiMajorAxisKm = 227900000, realOrbitalPeriodDays = 687, realOrbitalInclinationDeg = 1.8, realOrbitalEccentricity = 0.094,
                    realRotationPeriodHours = 24.6, realAxialTiltDeg = 25.2,
                    realMeanDensityKgM3 = 3934, realEscapeVelocityKmS = 5.0, realMeanTemperatureC = -65,
                    realHasTemperatureRange = true, realMinTemperatureC = -153, realMaxTemperatureC = 20,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 0.6,
                    realAtmosphereComposition = "95% CO2, 2,7% N2, 1,6% Ar",
                    realInternalStructure = "Núcleo Fe-Ni-S, manto e crosta silicáticos",
                    realSurfaceFeatures = "Olympus Mons, Valles Marineris, calotas polares, tempestades de poeira",
                    realRings = "Não possui anéis", realMagneticField = "Sem campo global; magnetização crustal antiga",
                    realRotationDirection = "Prograda", realHasSolarDay = true, realSolarDayHours = 24.7,
                    colorHex = "#c4623a", skyColorHex = "#d9a07a", isStar = false, isGasGiant = false, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 49.6, argumentPeriapsisDeg = 286.5, meanAnomalyAtEpochDeg = 19.4
                },
                // FOBOS
                new BodyData
                {
                    id = "fobos", namePt = "Fobos", nameEn = "Phobos", parentId = "marte",
                    realMassKg = 1.0659e16, realRadiusKm = 11.27, realGravityMps2 = 0.0057,
                    realSemiMajorAxisKm = 9376, realOrbitalPeriodDays = 0.3189, realOrbitalInclinationDeg = 1.08, realOrbitalEccentricity = 0.0151,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 1876, realEscapeVelocityKmS = 0.011, realMeanTemperatureC = -40,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "Nenhuma", realInternalStructure = "Corpo pequeno irregular, poroso",
                    realSurfaceFeatures = "Cratera Stickney, sulcos", realRings = "Não", realMagneticField = "Não",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#8a7f78", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 0, argumentPeriapsisDeg = 0, meanAnomalyAtEpochDeg = 0
                },
                // DEIMOS
                new BodyData
                {
                    id = "deimos", namePt = "Deimos", nameEn = "Deimos", parentId = "marte",
                    realMassKg = 1.4762e15, realRadiusKm = 6.2, realGravityMps2 = 0.003,
                    realSemiMajorAxisKm = 23463, realOrbitalPeriodDays = 1.2624, realOrbitalInclinationDeg = 1.79, realOrbitalEccentricity = 0.0002,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 1471, realEscapeVelocityKmS = 0.006, realMeanTemperatureC = -40,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "Nenhuma", realInternalStructure = "Corpo pequeno irregular",
                    realSurfaceFeatures = "Crateras suaves", realRings = "Não", realMagneticField = "Não",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#9a9088", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 0, argumentPeriapsisDeg = 0, meanAnomalyAtEpochDeg = 0
                },
                // JÚPITER
                new BodyData
                {
                    id = "jupiter", namePt = "Júpiter", nameEn = "Jupiter", parentId = "sol",
                    realMassKg = 1.8982e27, realRadiusKm = 69911, realGravityMps2 = 24.79,
                    realSemiMajorAxisKm = 778500000, realOrbitalPeriodDays = 4331, realOrbitalInclinationDeg = 1.3, realOrbitalEccentricity = 0.049,
                    realRotationPeriodHours = 9.9, realAxialTiltDeg = 3.1,
                    realMeanDensityKgM3 = 1326, realEscapeVelocityKmS = 59.5, realMeanTemperatureC = -110,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = false, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "H2, He; nuvens de NH3, NH4SH, H2O",
                    realInternalStructure = "H2 molecular/metálico, núcleo difuso pesado",
                    realSurfaceFeatures = "Faixas, Grande Mancha Vermelha, tempestades",
                    realRings = "Sistema tenue de anéis escuros (poeira)", realMagneticField = "Magnetosfera mais forte do sistema solar",
                    realRotationDirection = "Prograda", realHasSolarDay = true, realSolarDayHours = 9.9,
                    colorHex = "#d8a874", skyColorHex = "#d9b88a", isStar = false, isGasGiant = true, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 100.5, argumentPeriapsisDeg = 273.9, meanAnomalyAtEpochDeg = 20.0
                },
                // IO
                new BodyData
                {
                    id = "io", namePt = "Io", nameEn = "Io", parentId = "jupiter",
                    realMassKg = 8.9319e22, realRadiusKm = 1821.6, realGravityMps2 = 1.80,
                    realSemiMajorAxisKm = 421700, realOrbitalPeriodDays = 1.769, realOrbitalInclinationDeg = 0.036, realOrbitalEccentricity = 0.0041,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 3528, realEscapeVelocityKmS = 2.56, realMeanTemperatureC = -130,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "SO2 tênue", realInternalStructure = "Núcleo Fe-FeS, manto silicático",
                    realSurfaceFeatures = "Vulcões ativos, lagos de lava, planícies de enxofre", realRings = "Não", realMagneticField = "Induzido por Júpiter",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#e6d36a", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 43.98, argumentPeriapsisDeg = 84.1, meanAnomalyAtEpochDeg = 171.0
                },
                // EUROPA
                new BodyData
                {
                    id = "europa", namePt = "Europa", nameEn = "Europa", parentId = "jupiter",
                    realMassKg = 4.7998e22, realRadiusKm = 1560.8, realGravityMps2 = 1.31,
                    realSemiMajorAxisKm = 671100, realOrbitalPeriodDays = 3.551, realOrbitalInclinationDeg = 0.466, realOrbitalEccentricity = 0.009,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 3013, realEscapeVelocityKmS = 2.02, realMeanTemperatureC = -160,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "O2 tênue", realInternalStructure = "Crosta de gelo, oceano subsuperficial, manto rochoso, núcleo metálico",
                    realSurfaceFeatures = "Superfície lisa de gelo, lineamentos, caos", realRings = "Não", realMagneticField = "Induzido",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#cfc6b5", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 219.1, argumentPeriapsisDeg = 88.97, meanAnomalyAtEpochDeg = 180.0
                },
                // GANÍMEDES
                new BodyData
                {
                    id = "ganimedes", namePt = "Ganimedes", nameEn = "Ganymede", parentId = "jupiter",
                    realMassKg = 1.4819e23, realRadiusKm = 2634.1, realGravityMps2 = 1.43,
                    realSemiMajorAxisKm = 1070400, realOrbitalPeriodDays = 7.155, realOrbitalInclinationDeg = 0.177, realOrbitalEccentricity = 0.0013,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 1942, realEscapeVelocityKmS = 2.74, realMeanTemperatureC = -160,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "O2 tênue", realInternalStructure = "Crosta de gelo, oceano, manto, núcleo Fe",
                    realSurfaceFeatures = "Terreno antigo craterado, sulcos, terreno jovem", realRings = "Não", realMagneticField = "Campo magnético próprio (única lua)",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#9a8f84", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 63.6, argumentPeriapsisDeg = 192.4, meanAnomalyAtEpochDeg = 317.5
                },
                // CALISTO
                new BodyData
                {
                    id = "calisto", namePt = "Calisto", nameEn = "Callisto", parentId = "jupiter",
                    realMassKg = 1.0759e23, realRadiusKm = 2410.3, realGravityMps2 = 1.24,
                    realSemiMajorAxisKm = 1882700, realOrbitalPeriodDays = 16.689, realOrbitalInclinationDeg = 0.192, realOrbitalEccentricity = 0.0074,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 1834, realEscapeVelocityKmS = 2.44, realMeanTemperatureC = -130,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "CO2 tênue", realInternalStructure = "Gelo/rocha não diferenciado totalmente",
                    realSurfaceFeatures = "Superfície muito craterada, bacias de impacto", realRings = "Não", realMagneticField = "Induzido",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#6f655e", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 298.8, argumentPeriapsisDeg = 52.6, meanAnomalyAtEpochDeg = 181.4
                },
                // SATURNO
                new BodyData
                {
                    id = "saturno", namePt = "Saturno", nameEn = "Saturn", parentId = "sol",
                    realMassKg = 5.6834e26, realRadiusKm = 58232, realGravityMps2 = 10.44,
                    realSemiMajorAxisKm = 1433500000, realOrbitalPeriodDays = 10747, realOrbitalInclinationDeg = 2.5, realOrbitalEccentricity = 0.052,
                    realRotationPeriodHours = 10.7, realAxialTiltDeg = 26.7,
                    realMeanDensityKgM3 = 687, realEscapeVelocityKmS = 35.5, realMeanTemperatureC = -140,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = false, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "H2, He, traços de CH4, NH3",
                    realInternalStructure = "Núcleo denso, H2 líquido/metálico",
                    realSurfaceFeatures = "Faixas, hexágono polar norte, tempestades", realRings = "Aneis A, B, C (gelo/rocha); Divisão de Cassini",
                    realMagneticField = "Magnetosfera forte, auroras",
                    realRotationDirection = "Prograda", realHasSolarDay = true, realSolarDayHours = 10.7,
                    colorHex = "#e3cf9a", skyColorHex = "#e8d8a8", isStar = false, isGasGiant = true, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 113.7, argumentPeriapsisDeg = 339.4, meanAnomalyAtEpochDeg = 317.0
                },
                // TITÃ
                new BodyData
                {
                    id = "tita", namePt = "Titã", nameEn = "Titan", parentId = "saturno",
                    realMassKg = 1.3452e23, realRadiusKm = 2574.7, realGravityMps2 = 1.35,
                    realSemiMajorAxisKm = 1221870, realOrbitalPeriodDays = 15.945, realOrbitalInclinationDeg = 0.348, realOrbitalEccentricity = 0.0288,
                    realRotationPeriodHours = 0, realAxialTiltDeg = 0,
                    realMeanDensityKgM3 = 1880, realEscapeVelocityKmS = 2.64, realMeanTemperatureC = -180,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 146.7,
                    realAtmosphereComposition = "95% N2, 5% CH4; neblina orgânica",
                    realInternalStructure = "Crosta de gelo, oceano subsuperficial, núcleo rochoso",
                    realSurfaceFeatures = "Lagos de metano/etano, dunas, rios", realRings = "Não", realMagneticField = "Não",
                    realRotationDirection = "Prograda (síncrono)", realHasSolarDay = false, realSolarDayHours = 0,
                    colorHex = "#c08a35", skyColorHex = "#c78b2c", isStar = false, isGasGiant = false, isTidallyLocked = true,
                    longitudeAscendingNodeDeg = 28.1, argumentPeriapsisDeg = 186.6, meanAnomalyAtEpochDeg = 163.3
                },
                // URANO
                new BodyData
                {
                    id = "urano", namePt = "Urano", nameEn = "Uranus", parentId = "sol",
                    realMassKg = 8.6810e25, realRadiusKm = 25362, realGravityMps2 = 8.69,
                    realSemiMajorAxisKm = 2872500000, realOrbitalPeriodDays = 30685, realOrbitalInclinationDeg = 0.77, realOrbitalEccentricity = 0.047,
                    realRotationPeriodHours = 17.2, realAxialTiltDeg = 97.8,
                    realMeanDensityKgM3 = 1270, realEscapeVelocityKmS = 21.3, realMeanTemperatureC = -195,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = false, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "H2, He, CH4", realInternalStructure = "Núcleo rochoso, manto de gelo, atmosfera H2/He",
                    realSurfaceFeatures = "Atmosfera azul-esverdeada, anéis escuros", realRings = "13 anéis estreitos escuros", realMagneticField = "Magnetosfera inclinada",
                    realRotationDirection = "Retrograda (inclinação 98°)", realHasSolarDay = true, realSolarDayHours = 17.2,
                    colorHex = "#8fd8e0", skyColorHex = "#9fe0e8", isStar = false, isGasGiant = true, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 74.0, argumentPeriapsisDeg = 96.7, meanAnomalyAtEpochDeg = 142.2
                },
                // NETUNO
                new BodyData
                {
                    id = "netuno", namePt = "Netuno", nameEn = "Neptune", parentId = "sol",
                    realMassKg = 1.0241e26, realRadiusKm = 24622, realGravityMps2 = 11.15,
                    realSemiMajorAxisKm = 4515000000, realOrbitalPeriodDays = 60190, realOrbitalInclinationDeg = 1.77, realOrbitalEccentricity = 0.009,
                    realRotationPeriodHours = 16.1, realAxialTiltDeg = 28.3,
                    realMeanDensityKgM3 = 1638, realEscapeVelocityKmS = 23.5, realMeanTemperatureC = -200,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = false, realHasSurfacePressure = false, realSurfacePressureKPa = 0,
                    realAtmosphereComposition = "H2, He, CH4", realInternalStructure = "Núcleo rochoso, manto de gelo, atmosfera",
                    realSurfaceFeatures = "Grande Mancha Escura, ventos supersônicos", realRings = "5 anéis principais fracos", realMagneticField = "Magnetosfera forte",
                    realRotationDirection = "Prograda", realHasSolarDay = true, realSolarDayHours = 16.1,
                    colorHex = "#4a6ee0", skyColorHex = "#5a7ef0", isStar = false, isGasGiant = true, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 131.8, argumentPeriapsisDeg = 273.2, meanAnomalyAtEpochDeg = 256.2
                },
                // PLUTÃO
                new BodyData
                {
                    id = "plutao", namePt = "Plutão", nameEn = "Pluto", parentId = "sol",
                    realMassKg = 1.303e22, realRadiusKm = 1188.3, realGravityMps2 = 0.62,
                    realSemiMajorAxisKm = 5906000000, realOrbitalPeriodDays = 90560, realOrbitalInclinationDeg = 17.16, realOrbitalEccentricity = 0.249,
                    realRotationPeriodHours = 153.3, realAxialTiltDeg = 122.5,
                    realMeanDensityKgM3 = 1854, realEscapeVelocityKmS = 1.23, realMeanTemperatureC = -230,
                    realHasTemperatureRange = false, realMinTemperatureC = 0, realMaxTemperatureC = 0,
                    realHasSolidSurface = true, realHasSurfacePressure = true, realSurfacePressureKPa = 0.001,
                    realAtmosphereComposition = "N2, CH4, CO", realInternalStructure = "Núcleo rochoso, manto de gelo",
                    realSurfaceFeatures = "Coração (Tombaugh Regio), montanhas de gelo, planícies", realRings = "Não", realMagneticField = "Não",
                    realRotationDirection = "Retrograda", realHasSolarDay = true, realSolarDayHours = 153.3,
                    colorHex = "#b79f8d", skyColorHex = "#000000", isStar = false, isGasGiant = false, isTidallyLocked = false,
                    longitudeAscendingNodeDeg = 110.3, argumentPeriapsisDeg = 113.8, meanAnomalyAtEpochDeg = 14.5
                }
            };
            return asset;
        }
    }

    /// <summary>
    /// Acesso estático ao catálogo carregado (inicialização preguiçosa).
    /// </summary>
    public static class CelestialCatalog
    {
        private static CelestialCatalogAsset _instance;
        private static bool _initialized;

        public static CelestialCatalogAsset Instance
        {
            get
            {
                if (!_initialized)
                {
                    _instance = CelestialCatalogAsset.LoadDefault();
                    _initialized = true;
                }
                return _instance;
            }
        }

        public static void Reset() { _instance = null; _initialized = false; }

        // Helpers de compatibilidade
        public static bool TryGetById(string id, out CelestialCatalogAsset.BodyData body)
            => Instance.TryGetById(id, out body);

        public static bool TryGetByNamePt(string namePt, out CelestialCatalogAsset.BodyData body)
            => Instance.TryGetByNamePt(namePt, out body);

        public static CelestialCatalogAsset.BodyData GetById(string id) => Instance.GetById(id);
        public static CelestialCatalogAsset.BodyData GetByNamePt(string namePt) => Instance.GetByNamePt(namePt);

        public static double PhysicsScale => Instance.PhysicsScale;
        public static IReadOnlyList<CelestialCatalogAsset.BodyData> AllBodies => Instance.Bodies;
    }
}