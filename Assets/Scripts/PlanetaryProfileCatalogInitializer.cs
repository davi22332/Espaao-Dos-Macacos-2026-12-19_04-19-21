using System;
using System.Collections.Generic;
using UnityEngine;
using MacacosNoEspaco.Data;

namespace MacacosNoEspaco.LegacyAdapters
{
    /// <summary>
    /// Inicializador que popula o PlanetaryProfileCatalog (legado read-only)
    /// a partir do CelestialCatalog (nova fonte única de verdade).
    /// Executa automaticamente no RuntimeInitializeOnLoadMethod.
    /// NÃO altera a API pública do PlanetaryProfileCatalog.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlanetaryProfileCatalogInitializer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            try
            {
                var catalog = CelestialCatalog.Instance;
                if (catalog == null)
                {
                    Debug.LogWarning("[PlanetaryProfileCatalogInitializer] CelestialCatalog não encontrado. PlanetaryProfileCatalog usará dados hardcoded.");
                    return;
                }

                // Usar reflexão para acessar o dicionário privado 'profiles' do PlanetaryProfileCatalog
                var catalogType = typeof(PlanetaryProfileCatalog);
                var profilesField = catalogType.GetField("profiles", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

                if (profilesField == null)
                {
                    Debug.LogError("[PlanetaryProfileCatalogInitializer] Campo 'profiles' não encontrado no PlanetaryProfileCatalog.");
                    return;
                }

                var profilesDict = (Dictionary<string, CelestialBodyProfile>)profilesField.GetValue(null);
                if (profilesDict == null)
                {
                    Debug.LogError("[PlanetaryProfileCatalogInitializer] Dicionário profiles é null.");
                    return;
                }

                // Limpar e repopular com dados do CelestialCatalog
                // mantém perfis originais; só adiciona os que faltam

                foreach (var body in catalog.Bodies)
                {
                    if (body.isStar) continue; // Sol não tem perfil no PlanetaryProfileCatalog original

                    var profile = CreateProfileFromCatalog(body);
                    if (profile != null)
                    {
                        if (!profilesDict.ContainsKey(body.namePt)) profilesDict[body.namePt] = profile;
                    }
                }

                Debug.Log($"[PlanetaryProfileCatalogInitializer] PlanetaryProfileCatalog populado com {profilesDict.Count} corpos do CelestialCatalog.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[PlanetaryProfileCatalogInitializer] Falha ao inicializar: {e.Message}\n{e.StackTrace}");
            }
        }

        private static CelestialBodyProfile CreateProfileFromCatalog(CelestialCatalogAsset.BodyData body)
        {
            try
            {
                var profile = new CelestialBodyProfile
                {
                    bodyName = body.namePt,
                    classification = GetClassification(body),
                    summary = GetSummary(body),
                    massKg = body.realMassKg,
                    meanRadiusKm = body.realRadiusKm,
                    meanDensityKgM3 = body.realMeanDensityKgM3,
                    gravityMps2 = body.realGravityMps2,
                    gravityReference = $"Gravidade aproximada na superfície ({body.realGravityMps2:0.##} m/s²).",
                    escapeVelocityKmS = body.realEscapeVelocityKmS,
                    meanTemperatureC = body.realMeanTemperatureC,
                    hasTemperatureRange = body.realHasTemperatureRange,
                    minTemperatureC = body.realMinTemperatureC,
                    maxTemperatureC = body.realMaxTemperatureC,
                    temperatureReference = body.realHasTemperatureRange 
                        ? $"Variação diurna: {body.realMinTemperatureC}°C a {body.realMaxTemperatureC}°C." 
                        : $"Temperatura média: {body.realMeanTemperatureC}°C.",
                    hasSolidSurface = body.realHasSolidSurface,
                    hasSurfacePressure = body.realHasSurfacePressure,
                    surfacePressureKPa = body.realSurfacePressureKPa,
                    pressureReference = body.realHasSurfacePressure 
                        ? $"Pressão superficial: {body.realSurfacePressureKPa} kPa." 
                        : "Sem atmosfera significativa.",
                    atmosphereComposition = body.realAtmosphereComposition,
                    internalStructure = body.realInternalStructure,
                    surfaceFeatures = body.realSurfaceFeatures,
                    rings = body.realRings,
                    magneticField = body.realMagneticField,
                    rotationHours = body.realRotationPeriodHours,
                    rotationDirection = body.realRotationDirection,
                    hasSolarDay = body.realHasSolarDay,
                    solarDayHours = body.realSolarDayHours,
                    axialTiltDegrees = body.realAxialTiltDeg,
                    hasOrbitalData = !string.IsNullOrEmpty(body.parentId),
                    orbitalPeriodDays = body.realOrbitalPeriodDays,
                    meanDistanceKm = body.realSemiMajorAxisKm,
                    orbitalCenter = body.parentId ?? "Sol",
                    orbitalInclinationDegrees = body.realOrbitalInclinationDeg,
                    orbitalEccentricity = body.realOrbitalEccentricity
                };
                return profile;
            }
            catch (Exception e)
            {
                Debug.LogError($"[PlanetaryProfileCatalogInitializer] Erro ao criar perfil para {body.namePt}: {e.Message}");
                return null;
            }
        }

        private static string GetClassification(CelestialCatalogAsset.BodyData body)
        {
            if (body.isStar) return "Estrela anã amarela, tipo G";
            if (body.isGasGiant) return "Gigante gasoso";
            if (body.parentId != null && body.parentId != "sol") return "Satélite natural rochoso";
            return "Planeta terrestre rochoso";
        }

        private static string GetSummary(CelestialCatalogAsset.BodyData body)
        {
            if (body.isStar) return "Estrela central; sua gravidade domina o sistema solar.";
            if (body.isGasGiant) return "Planeta sem superfície sólida, com atmosfera turbulenta e magnetosfera poderosa.";
            if (body.parentId != null && body.parentId != "sol")
            {
                var parent = CelestialCatalog.Instance.GetById(body.parentId);
                return $"Satélite natural de {parent?.namePt ?? body.parentId}, corpo craterado com regiões polares que podem conter gelo.";
            }
            return "Mundo rochoso com características geológicas diversas.";
        }
    }
}