using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

[Serializable]
public sealed class CelestialBodyProfile
{
    public string bodyName;
    public string classification;
    public string summary;
    public double massKg;
    public double meanRadiusKm;
    public double meanDensityKgM3;
    public double gravityMps2;
    public string gravityReference;
    public double escapeVelocityKmS;
    public double meanTemperatureC;
    public bool hasTemperatureRange;
    public double minTemperatureC;
    public double maxTemperatureC;
    public string temperatureReference;
    public bool hasSolidSurface;
    public bool hasSurfacePressure;
    public double surfacePressureKPa;
    public string pressureReference;
    public string atmosphereComposition;
    public string internalStructure;
    public string surfaceFeatures;
    public string rings;
    public string magneticField;
    public double rotationHours;
    public string rotationDirection;
    public bool hasSolarDay;
    public double solarDayHours;
    public double axialTiltDegrees;
    public bool hasOrbitalData;
    public double orbitalPeriodDays;
    public double meanDistanceKm;
    public string orbitalCenter;
    public double orbitalInclinationDegrees;
    public double orbitalEccentricity;
}

[NoAutoStaticsCleanup]
public static class PlanetaryProfileCatalog
{
    private static readonly Dictionary<string, CelestialBodyProfile> profiles =
        new Dictionary<string, CelestialBodyProfile>(StringComparer.OrdinalIgnoreCase)
        {
            {
                "Sol",
                new CelestialBodyProfile
                {
                    bodyName = "Sol",
                    classification = "Estrela anã amarela, tipo G",
                    summary = "Estrela central; sua gravidade domina o sistema solar.",
                    massKg = 1.9885e30,
                    meanRadiusKm = 695700,
                    meanDensityKgM3 = 1408,
                    gravityMps2 = 274,
                    gravityReference = "Gravidade proxima a fotosfera; o Sol nao tem superficie solida.",
                    escapeVelocityKmS = 617.7,
                    meanTemperatureC = 5500,
                    temperatureReference = "Temperatura aproximada da fotosfera; núcleo ~15 milhoes °C.",
                    hasSolidSurface = false,
                    hasSurfacePressure = false,
                    pressureReference = "Nao existe superficie solida; o Sol e plasma.",
                    atmosphereComposition = "Plasma, principalmente hidrogenio e helio, com elementos mais pesados em tracos.",
                    internalStructure = "Nucleo de fusao, zona radiativa, zona convectiva, fotosfera, cromosfera e corona.",
                    surfaceFeatures = "Manchas solares, proeminencias, erupcoes e ejecoes de massa coronal.",
                    rings = "Sem aneis planetarios; existem estruturas de poeira ao longo de algumas orbitas.",
                    magneticField = "Campo magnetico variavel que impulsiona a atividade solar e o vento solar.",
                    rotationHours = 600,
                    rotationDirection = "Prograda; rotacao diferencial, cerca de 25 dias no equador e 36 nos polos.",
                    hasSolarDay = false,
                    axialTiltDegrees = 7.25,
                    hasOrbitalData = false
                }
            },
            {
                "Mercurio",
                new CelestialBodyProfile
                {
                    bodyName = "Mercurio",
                    classification = "Planeta terrestre rochoso",
                    summary = "Pequeno planeta craterado, com grande nucleo metalico e extremos termicos.",
                    massKg = 3.3011e23,
                    meanRadiusKm = 2440,
                    meanDensityKgM3 = 5429,
                    gravityMps2 = 3.7,
                    gravityReference = "Gravidade aproximada na superficie.",
                    escapeVelocityKmS = 4.3,
                    meanTemperatureC = 167,
                    hasTemperatureRange = true,
                    minTemperatureC = -180,
                    maxTemperatureC = 430,
                    temperatureReference = "A forte variacao ocorre por quase nao haver atmosfera.",
                    hasSolidSurface = true,
                    hasSurfacePressure = true,
                    surfacePressureKPa = 0,
                    pressureReference = "Exosfera extremamente tenue; pressao atmosferica praticamente nula.",
                    atmosphereComposition = "Exosfera de oxigenio, sodio, hidrogenio, helio e potassio.",
                    internalStructure = "Grande nucleo rico em ferro, envolvido por manto e crosta silicaticos.",
                    surfaceFeatures = "Crateras, escarpas antigas e gelo de agua em crateras polares permanentemente sombreadas.",
                    rings = "Nao possui aneis.",
                    magneticField = "Campo magnetico global fraco, cerca de 1% da intensidade do campo terrestre.",
                    rotationHours = 1407.6,
                    rotationDirection = "Prograda.",
                    hasSolarDay = true,
                    solarDayHours = 4222.6,
                    axialTiltDegrees = 0.034,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 88,
                    meanDistanceKm = 57900000,
                    orbitalCenter = "Sol",
                    orbitalInclinationDegrees = 7.0,
                    orbitalEccentricity = 0.206
                }
            },
            {
                "Venus",
                new CelestialBodyProfile
                {
                    bodyName = "Venus",
                    classification = "Planeta terrestre rochoso",
                    summary = "Mundo vulcanico sob uma atmosfera densa, corrosiva e de efeito estufa extremo.",
                    massKg = 4.8675e24,
                    meanRadiusKm = 6052,
                    meanDensityKgM3 = 5243,
                    gravityMps2 = 8.9,
                    gravityReference = "Gravidade aproximada na superficie.",
                    escapeVelocityKmS = 10.4,
                    meanTemperatureC = 464,
                    temperatureReference = "Superficie quase uniforme, aproximadamente 467 °C.",
                    hasSolidSurface = true,
                    hasSurfacePressure = true,
                    surfacePressureKPa = 9200,
                    pressureReference = "Pressao aproximada na superficie: 92 vezes a pressao terrestre ao nivel do mar.",
                    atmosphereComposition = "Cerca de 96,5% de CO2 e 3,5% de nitrogenio; nuvens de acido sulfurico.",
                    internalStructure = "Nucleo de ferro, manto rochoso quente e crosta.",
                    surfaceFeatures = "Planicies vulcanicas, vulcoes e grandes montanhas; forte efeito estufa.",
                    rings = "Nao possui aneis.",
                    magneticField = "Nao possui campo magnetico global intrinseco significativo.",
                    rotationHours = 5832.5,
                    rotationDirection = "Retrograda.",
                    hasSolarDay = true,
                    solarDayHours = 2802,
                    axialTiltDegrees = 177.4,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 224.7,
                    meanDistanceKm = 108200000,
                    orbitalCenter = "Sol",
                    orbitalInclinationDegrees = 3.4,
                    orbitalEccentricity = 0.007
                }
            },
            {
                "Terra",
                new CelestialBodyProfile
                {
                    bodyName = "Terra",
                    classification = "Planeta terrestre rochoso",
                    summary = "Mundo com agua liquida superficial, atmosfera respiravel e vida conhecida.",
                    massKg = 5.9722e24,
                    meanRadiusKm = 6371,
                    meanDensityKgM3 = 5514,
                    gravityMps2 = 9.8,
                    gravityReference = "Gravidade aproximada ao nivel medio do mar.",
                    escapeVelocityKmS = 11.2,
                    meanTemperatureC = 15,
                    temperatureReference = "Media global aproximada; clima e temperatura variam por local e estacao.",
                    hasSolidSurface = true,
                    hasSurfacePressure = true,
                    surfacePressureKPa = 101.325,
                    pressureReference = "Pressao media ao nivel do mar.",
                    atmosphereComposition = "Cerca de 78% de nitrogenio, 21% de oxigenio e 1% de outros gases.",
                    internalStructure = "Crosta, manto rochoso, nucleo externo liquido e nucleo interno solido de ferro e niquel.",
                    surfaceFeatures = "Oceanos cobrem cerca de 71% da superficie; tectonica de placas, agua liquida e vida.",
                    rings = "Nao possui aneis.",
                    magneticField = "Campo magnetico global gerado principalmente pelo nucleo externo metalico liquido.",
                    rotationHours = 23.9,
                    rotationDirection = "Prograda.",
                    hasSolarDay = true,
                    solarDayHours = 24,
                    axialTiltDegrees = 23.4,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 365.25,
                    meanDistanceKm = 149600000,
                    orbitalCenter = "Sol",
                    orbitalInclinationDegrees = 0,
                    orbitalEccentricity = 0.017
                }
            },
            {
                "Lua",
                new CelestialBodyProfile
                {
                    bodyName = "Lua",
                    classification = "Satelite natural rochoso da Terra",
                    summary = "Corpo craterado, com regiao polar permanentemente sombreada que pode conter gelo.",
                    massKg = 7.346e22,
                    meanRadiusKm = 1737.4,
                    meanDensityKgM3 = 3344,
                    gravityMps2 = 1.62,
                    gravityReference = "Gravidade aproximada na superficie.",
                    escapeVelocityKmS = 2.38,
                    meanTemperatureC = -20,
                    hasTemperatureRange = true,
                    minTemperatureC = -178,
                    maxTemperatureC = 117,
                    temperatureReference = "Faixa diurna noturna equatorial; crateras polares podem ser ainda mais frias.",
                    hasSolidSurface = true,
                    hasSurfacePressure = true,
                    surfacePressureKPa = 0,
                    pressureReference = "Exosfera variavel e extremamente tenue; pressao superficial praticamente nula.",
                    atmosphereComposition = "Exosfera com helio, neon, hidrogenio e argon; inclui tracos de outros gases.",
                    internalStructure = "Crosta e manto silicaticos envolvendo um nucleo pequeno, rico em ferro.",
                    surfaceFeatures = "Regolito e crateras de impacto; gelo de agua em algumas crateras polares sombreadas.",
                    rings = "Nao possui aneis nem luas proprias.",
                    magneticField = "Nao possui campo magnetico global atual; ha magnetizacao localizada na crosta.",
                    rotationHours = 655.72,
                    rotationDirection = "Prograda e sincronizada com sua orbita, mantendo a mesma face voltada para a Terra.",
                    hasSolarDay = true,
                    solarDayHours = 708.7,
                    axialTiltDegrees = 6.68,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 27.3217,
                    meanDistanceKm = 384400,
                    orbitalCenter = "Terra",
                    orbitalInclinationDegrees = 5.145,
                    orbitalEccentricity = 0.0549
                }
            },
            {
                "Marte",
                new CelestialBodyProfile
                {
                    bodyName = "Marte",
                    classification = "Planeta terrestre rochoso",
                    summary = "Deserto frio e empoeirado, com calotas de gelo, vulcoes extintos e canions.",
                    massKg = 6.4171e23,
                    meanRadiusKm = 3389.5,
                    meanDensityKgM3 = 3934,
                    gravityMps2 = 3.7,
                    gravityReference = "Gravidade aproximada na superficie.",
                    escapeVelocityKmS = 5.0,
                    meanTemperatureC = -65,
                    hasTemperatureRange = true,
                    minTemperatureC = -153,
                    maxTemperatureC = 20,
                    temperatureReference = "Valores variam com latitude, estacao, horario e altitude.",
                    hasSolidSurface = true,
                    hasSurfacePressure = true,
                    surfacePressureKPa = 0.6,
                    pressureReference = "Pressao media aproximada; muda com altitude, estacao e gelo de CO2.",
                    atmosphereComposition = "Predominantemente CO2 (~95%), com nitrogenio (~2,7%) e argonio (~1,6%).",
                    internalStructure = "Nucleo rico em ferro, niquel e enxofre, manto e crosta silicaticos.",
                    surfaceFeatures = "Olympus Mons, Valles Marineris, tempestades de poeira e gelo de agua nos polos e subsuperficie.",
                    rings = "Nao possui aneis atualmente.",
                    magneticField = "Nao possui campo magnetico global atual; a crosta guarda magnetizacao antiga.",
                    rotationHours = 24.6,
                    rotationDirection = "Prograda.",
                    hasSolarDay = true,
                    solarDayHours = 24.7,
                    axialTiltDegrees = 25.2,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 687,
                    meanDistanceKm = 228000000,
                    orbitalCenter = "Sol",
                    orbitalInclinationDegrees = 1.8,
                    orbitalEccentricity = 0.094
                }
            },
            {
                "Jupiter",
                new CelestialBodyProfile
                {
                    bodyName = "Jupiter",
                    classification = "Gigante gasoso",
                    summary = "Planeta sem superficie solida, com atmosfera turbulenta e poderosissima magnetosfera.",
                    massKg = 1.8982e27,
                    meanRadiusKm = 69911,
                    meanDensityKgM3 = 1326,
                    gravityMps2 = 23.1,
                    gravityReference = "Valor de referencia no nivel de 1 bar; nao ha superficie solida.",
                    escapeVelocityKmS = 59.5,
                    meanTemperatureC = -110,
                    temperatureReference = "Estimativa nas camadas superiores de nuvens; nao ha superficie solida.",
                    hasSolidSurface = false,
                    hasSurfacePressure = false,
                    pressureReference = "Pressao depende da profundidade; nao existe uma superficie definida para pouso.",
                    atmosphereComposition = "Principalmente hidrogenio e helio; nuvens de amonia, hidrossulfeto de amonio e agua.",
                    internalStructure = "Hidrogenio molecular e metalico envolvendo um nucleo central difuso, rico em elementos pesados.",
                    surfaceFeatures = "Faixas de nuvens, tempestades e a Grande Mancha Vermelha; atmosfera torna-se mais quente e densa em profundidade.",
                    rings = "Sistema tenue de aneis escuros, compostos principalmente por poeira.",
                    magneticField = "Magnetosfera extremamente intensa, a maior entre os planetas do sistema solar.",
                    rotationHours = 9.9,
                    rotationDirection = "Prograda.",
                    hasSolarDay = true,
                    solarDayHours = 9.9,
                    axialTiltDegrees = 3.1,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 4331,
                    meanDistanceKm = 778500000,
                    orbitalCenter = "Sol",
                    orbitalInclinationDegrees = 1.3,
                    orbitalEccentricity = 0.049
                }
            },
            {
                "Saturno",
                new CelestialBodyProfile
                {
                    bodyName = "Saturno",
                    classification = "Gigante gasoso",
                    summary = "Gigante de baixa densidade, sem superficie solida, famoso pelo extenso sistema de aneis.",
                    massKg = 5.6834e26,
                    meanRadiusKm = 58232,
                    meanDensityKgM3 = 687,
                    gravityMps2 = 9.0,
                    gravityReference = "Valor de referencia nas camadas superiores; nao ha superficie solida.",
                    escapeVelocityKmS = 35.5,
                    meanTemperatureC = -140,
                    temperatureReference = "Estimativa nas camadas superiores de nuvens; nao ha superficie solida.",
                    hasSolidSurface = false,
                    hasSurfacePressure = false,
                    pressureReference = "Pressao depende da profundidade; nao existe uma superficie definida para pouso.",
                    atmosphereComposition = "Principalmente hidrogenio e helio, com tracos de metano, amonia e outros compostos.",
                    internalStructure = "Nucleo denso de metais e rocha, envolvido por camadas de hidrogenio liquido e metalico.",
                    surfaceFeatures = "Faixas de nuvens, ventos extremos e hexagono atmosferico persistente no polo norte.",
                    rings = "Aneis A, B e C brilhantes de gelo e rocha; a Divisao de Cassini separa A e B.",
                    magneticField = "Magnetosfera forte, com auroras e interacao com particulas de suas luas.",
                    rotationHours = 10.7,
                    rotationDirection = "Prograda.",
                    hasSolarDay = true,
                    solarDayHours = 10.7,
                    axialTiltDegrees = 26.7,
                    hasOrbitalData = true,
                    orbitalPeriodDays = 10747,
                    meanDistanceKm = 1432000000,
                    orbitalCenter = "Sol",
                    orbitalInclinationDegrees = 2.5,
                    orbitalEccentricity = 0.052
                }
            }
        };

    public static bool TryGetProfile(string bodyName, out CelestialBodyProfile profile)
    {
        profile = null;
        return !string.IsNullOrWhiteSpace(bodyName) && profiles.TryGetValue(bodyName, out profile);
    }

    public static CelestialBodyProfile GetRequiredProfile(string bodyName)
    {
        if (TryGetProfile(bodyName, out CelestialBodyProfile profile))
            return profile;

        throw new KeyNotFoundException("Perfil celeste nao cadastrado: " + bodyName);
    }
}
