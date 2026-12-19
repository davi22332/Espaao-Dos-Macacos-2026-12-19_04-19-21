# Comparar PlanetaryProfileCatalog (v1) vs OrbitBodyCatalogV2 (v2)

v1 = {
    "Sol": {
        "massKg": 1.9885e30, "meanRadiusKm": 695700, "gravityMps2": 274,
        "meanDensityKgM3": 1408, "escapeVelocityKmS": 617.7,
        "meanTemperatureC": 5500, "rotationHours": 600,
        "axialTiltDegrees": 7.25,
        "orbitalPeriodDays": None, "meanDistanceKm": None,
        "orbitalCenter": None, "orbitalInclinationDegrees": None, "orbitalEccentricity": None
    },
    "Mercurio": {
        "massKg": 3.3011e23, "meanRadiusKm": 2440, "gravityMps2": 3.7,
        "meanDensityKgM3": 5429, "escapeVelocityKmS": 4.3,
        "meanTemperatureC": 167, "rotationHours": 1407.6,
        "axialTiltDegrees": 0.034,
        "orbitalPeriodDays": 88, "meanDistanceKm": 57900000,
        "orbitalCenter": "Sol", "orbitalInclinationDegrees": 7.0, "orbitalEccentricity": 0.206
    },
    "Venus": {
        "massKg": 4.8675e24, "meanRadiusKm": 6052, "gravityMps2": 8.9,
        "meanDensityKgM3": 5243, "escapeVelocityKmS": 10.4,
        "meanTemperatureC": 464, "rotationHours": 5832.5,
        "axialTiltDegrees": 177.4,
        "orbitalPeriodDays": 224.7, "meanDistanceKm": 108200000,
        "orbitalCenter": "Sol", "orbitalInclinationDegrees": 3.4, "orbitalEccentricity": 0.007
    },
    "Terra": {
        "massKg": 5.9722e24, "meanRadiusKm": 6371, "gravityMps2": 9.8,
        "meanDensityKgM3": 5514, "escapeVelocityKmS": 11.2,
        "meanTemperatureC": 15, "rotationHours": 23.9,
        "axialTiltDegrees": 23.4,
        "orbitalPeriodDays": 365.25, "meanDistanceKm": 149600000,
        "orbitalCenter": "Sol", "orbitalInclinationDegrees": 0, "orbitalEccentricity": 0.017
    },
    "Lua": {
        "massKg": 7.346e22, "meanRadiusKm": 1737.4, "gravityMps2": 1.62,
        "meanDensityKgM3": 3344, "escapeVelocityKmS": 2.38,
        "meanTemperatureC": -20, "rotationHours": 655.72,
        "axialTiltDegrees": 6.68,
        "orbitalPeriodDays": 27.3217, "meanDistanceKm": 384400,
        "orbitalCenter": "Terra", "orbitalInclinationDegrees": 5.145, "orbitalEccentricity": 0.0549
    },
    "Marte": {
        "massKg": 6.4171e23, "meanRadiusKm": 3389.5, "gravityMps2": 3.7,
        "meanDensityKgM3": 3934, "escapeVelocityKmS": 5.0,
        "meanTemperatureC": -65, "rotationHours": 24.6,
        "axialTiltDegrees": 25.2,
        "orbitalPeriodDays": 687, "meanDistanceKm": 228000000,
        "orbitalCenter": "Sol", "orbitalInclinationDegrees": 1.8, "orbitalEccentricity": 0.094
    },
    "Jupiter": {
        "massKg": 1.8982e27, "meanRadiusKm": 69911, "gravityMps2": 23.1,
        "meanDensityKgM3": 1326, "escapeVelocityKmS": 59.5,
        "meanTemperatureC": -110, "rotationHours": 9.9,
        "axialTiltDegrees": 3.1,
        "orbitalPeriodDays": 4331, "meanDistanceKm": 778500000,
        "orbitalCenter": "Sol", "orbitalInclinationDegrees": 1.3, "orbitalEccentricity": 0.049
    },
    "Saturno": {
        "massKg": 5.6834e26, "meanRadiusKm": 58232, "gravityMps2": 9.0,
        "meanDensityKgM3": 687, "escapeVelocityKmS": 35.5,
        "meanTemperatureC": -140, "rotationHours": 10.7,
        "axialTiltDegrees": 26.7,
        "orbitalPeriodDays": 10747, "meanDistanceKm": 1432000000,
        "orbitalCenter": "Sol", "orbitalInclinationDegrees": 2.5, "orbitalEccentricity": 0.052
    }
}

# OrbitBodyCatalogV2 - dados reais (antes do DisplayScale=0.1)
G = 6.67430e-11
scale = 0.1

v2_raw = {
    "sol": {"axisKm": 0, "radiusKm": 696000, "gravity": 274, "rotation": 2200000, "rho0": 0, "height": 0, "kind": "sun"},
    "mercurio": {"axisKm": 57900000, "radiusKm": 2440, "gravity": 3.70, "rotation": 5070000, "rho0": 0, "height": 0, "kind": None},
    "venus": {"axisKm": 108200000, "radiusKm": 6052, "gravity": 8.87, "rotation": 21000000, "rho0": 30, "height": 7000, "kind": None},
    "terra": {"axisKm": 149600000, "radiusKm": 6371, "gravity": 9.81, "rotation": 86164, "rho0": 1.225, "height": 6000, "kind": None},
    "lua": {"axisKm": 384400, "radiusKm": 1737, "gravity": 1.62, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "marte": {"axisKm": 227900000, "radiusKm": 3390, "gravity": 3.72, "rotation": 88642, "rho0": 0.02, "height": 9000, "kind": None},
    "fobos": {"axisKm": 9376, "radiusKm": 11, "gravity": 0.0057, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "deimos": {"axisKm": 23458, "radiusKm": 6, "gravity": 0.003, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "jupiter": {"axisKm": 778500000, "radiusKm": 69911, "gravity": 24.79, "rotation": 35730, "rho0": 0.3, "height": 27000, "kind": "gas"},
    "io": {"axisKm": 421700, "radiusKm": 1822, "gravity": 1.80, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "europa": {"axisKm": 671100, "radiusKm": 1561, "gravity": 1.31, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "ganimedes": {"axisKm": 1070400, "radiusKm": 2634, "gravity": 1.43, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "calisto": {"axisKm": 1882700, "radiusKm": 2410, "gravity": 1.24, "rotation": 0, "rho0": 0, "height": 0, "kind": "lock"},
    "saturno": {"axisKm": 1433500000, "radiusKm": 58232, "gravity": 10.44, "rotation": 38362, "rho0": 0.3, "height": 59000, "kind": "gas"},
    "tita": {"axisKm": 1221870, "radiusKm": 2575, "gravity": 1.35, "rotation": 0, "rho0": 5.3, "height": 12000, "kind": "lock"},
    "urano": {"axisKm": 2872500000, "radiusKm": 25362, "gravity": 8.69, "rotation": 62064, "rho0": 0.3, "height": 27700, "kind": "gas"},
    "netuno": {"axisKm": 4495000000, "radiusKm": 24622, "gravity": 11.15, "rotation": 57996, "rho0": 0.3, "height": 19700, "kind": "gas"},
    "plutao": {"axisKm": 5906000000, "radiusKm": 1188, "gravity": 0.62, "rotation": 551857, "rho0": 0, "height": 0, "kind": None},
}

def calc_mass(gravity, radiusKm):
    r = radiusKm * 1000.0
    gm = gravity * r * r
    return gm / 6.67430e-11

print("=" * 120)
print(f"{'Corpo':<12} | {'Campo':<25} | {'v1 (PlanetaryProfile)':>25} | {'v2 (OrbitBodyCatalogV2)':>25} | {'Diferença %':>12} | {'Adotado':<10}")
print("=" * 120)

fields = [
    ("massKg", "Massa (kg)", lambda v: f"{v:.3e}"),
    ("meanRadiusKm", "Raio médio (km)", lambda v: f"{v:.1f}"),
    ("gravityMps2", "Gravidade (m/s²)", lambda v: f"{v:.2f}"),
    ("meanDensityKgM3", "Densidade média (kg/m³)", lambda v: f"{v:.0f}"),
    ("escapeVelocityKmS", "Vel. escape (km/s)", lambda v: f"{v:.1f}"),
    ("meanTemperatureC", "Temp. média (°C)", lambda v: f"{v:.0f}"),
    ("rotationHours", "Período rotação (h)", lambda v: f"{v:.1f}"),
    ("axialTiltDegrees", "Inclinação axial (°)", lambda v: f"{v:.2f}"),
    ("orbitalPeriodDays", "Período orbital (dias)", lambda v: f"{v:.2f}" if v else "N/A"),
    ("meanDistanceKm", "Dist. média (km)", lambda v: f"{v:.0f}" if v else "N/A"),
    ("orbitalInclinationDegrees", "Inclinação orbital (°)", lambda v: f"{v:.1f}" if v else "N/A"),
    ("orbitalEccentricity", "Excentricidade orbital", lambda v: f"{v:.3f}" if v else "N/A"),
]

for body_name, v1_data in v1.items():
    v2_key = body_name.lower()
    if v2_key not in v2_raw:
        continue
    
    v2 = v2_raw[v2_key]
    v2_mass = calc_mass(v2["gravity"], v2["radiusKm"])
    v2_radius = v2["radiusKm"]
    v2_gravity = v2["gravity"]
    v2_density = v2_mass / (4/3 * 3.14159 * (v2["radiusKm"]*1000)**3)
    v2_escape = (2 * 6.67430e-11 * v2_mass / (v2["radiusKm"]*1000))**0.5 / 1000
    v2_rotation_h = v2["rotation"] / 3600.0 if v2["rotation"] > 0 else 0
    
    for field_key, field_label, fmt in fields:
        v1_val = v1_data.get(field_key)
        if field_key == "massKg":
            v2_val = v2_mass
        elif field_key == "meanRadiusKm":
            v2_val = v2["radiusKm"]
        elif field_key == "gravityMps2":
            v2_val = v2["gravity"]
        elif field_key == "meanDensityKgM3":
            v2_val = v2_mass / (4/3 * 3.14159 * (v2["radiusKm"]*1000)**3)
        elif field_key == "escapeVelocityKmS":
            v2_val = (2 * 6.67430e-11 * v2_mass / (v2["radiusKm"]*1000))**0.5 / 1000
        elif field_key == "rotationHours":
            v2_val = v2["rotation"] / 3600.0 if v2["rotation"] > 0 else 0
        else:
            v2_val = None
        
        if v1_val is not None and v2_val is not None:
            diff_pct = abs(v1_val - v2_val) / max(abs(v1_val), abs(v2_val)) * 100
            adopted = "v1" if diff_pct < 1 else "PENDENTE"
            print(f"{body_name:<12} | {field_label:<25} | {fmt(v1_val):>25} | {fmt(v2_val):>25} | {diff_pct:>11.2f}% | {adopted:<10}")
        elif v1_val is not None:
            print(f"{body_name:<12} | {field_label:<25} | {fmt(v1_val):>25} | {'N/A (v2)':>25} | {'—':>12} | {'v1':<10}")
        elif v2_val is not None:
            print(f"{body_name:<12} | {field_label:<25} | {'N/A (v1)':>25} | {fmt(v2_val):>25} | {'—':>12} | {'v2':<10}")
    print("-" * 120)