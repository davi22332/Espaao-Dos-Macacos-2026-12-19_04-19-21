using System.Collections.Generic;

namespace MacacosNoEspaco.Data
{
    /// <summary>Catálogo do jogo: 40 peças, 7 tecnologias, 4 países, nomes e 8 foguetes prontos (10-data.js / hangar).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameCatalog
    {
        static readonly List<PartDef> parts = new List<PartDef>();
        static readonly Dictionary<string, PartDef> partById = new Dictionary<string, PartDef>();

        public static IReadOnlyList<PartDef> Parts => parts;
        public static PartDef Part(string id) => partById[id];
        public static bool TryPart(string id, out PartDef d) => partById.TryGetValue(id, out d);

        public static readonly TechDef[] Techs =
        {
            new TechDef { Id = "voo", Name = "Voo Básico", Cost = 10, Description = "Barômetro, Motor Mico-20, Tanque Mini, Booster Sólido Pequeno, Aleta" },
            new TechDef { Id = "prop", Name = "Propulsão", Cost = 20, Description = "Tanque Grande, Booster Sólido Médio, Adaptador, Treliça" },
            new TechDef { Id = "orbita", Name = "Órbita", Cost = 35, Description = "Antena, Gravímetro, Escudo Térmico, Painel Solar, Bateria" },
            new TechDef { Id = "explor", Name = "Exploração", Cost = 70, Description = "Cápsula Macaco-3, Motor Vácuo-V, Sismógrafo" },
            new TechDef { Id = "pesado", Name = "Foguetes Pesados", Cost = 140, Description = "Tanque Gigante, Motor Titã, Booster Sólido Grande" },
            new TechDef { Id = "avanc", Name = "Engenharia Avançada", Cost = 220, Description = "Módulo de Piloto, Motor Gorila-600, Booster Líquido" },
            new TechDef { Id = "estacao", Name = "Estações Espaciais", Cost = 320, Description = "Laboratório, Acoplador, Antena de Longo Alcance" },
        };

        public static readonly CountryDef[] Countries =
        {
            new CountryDef { Id = "eua", Name = "Estados Unidos", ColorHex = "#3c5fd0", Perk = "+10% de dinheiro em missões", Description = "Indústria forte e muito patrocínio." },
            new CountryDef { Id = "urss", Name = "União Soviética", ColorHex = "#d42a2a", Perk = "Peças 10% mais baratas", Description = "Foguetes robustos feitos em série." },
            new CountryDef { Id = "china", Name = "China", ColorHex = "#e2352b", Perk = "+15% de ciência recuperada", Description = "Muitos cientistas e experimentos." },
            new CountryDef { Id = "europa", Name = "Europa", ColorHex = "#2a4aa8", Perk = "+15% ao recuperar peças", Description = "Engenharia cooperativa e reaproveitamento." },
        };

        public static readonly string[] MonkeyNames =
        {
            "Bananildo", "Chico Astro", "Mico Armstrong", "Zazá Orbital", "Gorilo Glenn", "Sagui Sally",
            "Babuíno Buzz", "Mona Ride", "Cuca Lunar", "Tico Tarefa", "Neil Macaquinho", "Lara Cipó",
        };

        public static readonly string[] Roles = { "Piloto", "Engenheiro", "Cientista" };

        public static readonly RocketDesign[] Presets =
        {
            Design("Foguete de sondagem pequeno", "suborbital simples com aletas",
                new[] { "chute", "tkS", "engS" },
                new SideGroup("fin", 1, 4), new SideGroup("termo", 0), new SideGroup("baro", 0, 1, 3.14f)),
            Design("Sputnik: sonda sem tripulação (corrida espacial)", "coloca satélites em órbita",
                new[] { "probe", "dec", "tkM", "tkM", "eng30", "dec", "tkM", "tkM", "tkM", "eng90" },
                new SideGroup("termo", 0)),
            Design("Banana I: cápsula suborbital", "1 macaco",
                new[] { "cap1", "chute", "tkS", "eng30" },
                new SideGroup("termo", 0)),
            Design("Banana II: cápsula orbital com boosters", "órbita da Terra",
                new[] { "cap1", "chute", "dec", "tkM", "tkM", "eng30", "dec", "tkM", "tkM", "tkM", "eng90" },
                new SideGroup("srbS", 8, 2), new SideGroup("fin", 10, 4), new SideGroup("termo", 0)),
            Design("Módulo lunar (Pesquisa: Exploração)", "ida à Lua",
                new[] { "cap3", "chute", "dec", "tkM", "tkM", "legs", "engV", "dec", "tkG", "tkG", "eng90", "dec", "tkX", "tkX", "engT" },
                new SideGroup("sismo", 0)),
            Design("Módulo de estação (Pesquisa: Estações)", "lança, fica em órbita e recebe outros módulos por acoplamento",
                new[] { "lab", "bat", "dock", "dec", "tkG", "tkG", "engX" },
                new SideGroup("ant2", 0, 1, 1.57f, .3f), new SideGroup("solar2", 1, 2)),
            Design("Satélite relé de comunicação (Pesquisa: Estações)", "relé: dá sinal a naves e sondas do outro lado da Terra e da Lua",
                new[] { "probe", "dock", "dec", "tkM", "tkM", "eng30" },
                new SideGroup("ant3", 0, 1, 1.57f), new SideGroup("solar", 0, 2)),
            Design("Nave de reabastecimento e tripulação (Pesquisa: Estações)", "acopla na estação e leva macacos",
                new[] { "cap1", "chute", "dock", "dec", "tkM", "tkM", "eng30" }),
        };

        static RocketDesign Design(string name, string note, string[] stack, params SideGroup[] sides)
            => new RocketDesign { Name = name, Note = note, Stack = stack, Sides = sides };

        static GameCatalog()
        {
            const PartCategory C = PartCategory.Command, T = PartCategory.Tank, E = PartCategory.Engine,
                U = PartCategory.Utility, S = PartCategory.Science;

            // id, nome, categoria, massa, custo, largura, altura (+ opcionais)
            P("probe", "Núcleo Sonda (satélite)", C, 150, 300, .9f, .8f, desc: "sem tripulação: lança satélites", probe: true);
            P("cap1", "Cápsula Macaco-1", C, 800, 600, 1.25f, 1.6f, crew: 1, desc: "1 macaco");
            P("cap3", "Cápsula Macaco-3", C, 2000, 1800, 1.9f, 2.2f, crew: 3, tech: "explor", desc: "3 macacos");
            P("tkS", "Tanque Pequeno", T, 100, 200, 1.25f, 1.5f, fuel: 900);
            P("tkM", "Tanque Médio", T, 250, 450, 1.25f, 3f, fuel: 2250);
            P("tkG", "Tanque Grande", T, 600, 1000, 1.9f, 5f, fuel: 5400, tech: "prop");
            P("tkX", "Tanque Gigante", T, 1500, 2400, 2.5f, 9f, fuel: 13500, tech: "pesado");
            P("eng30", "Motor Banana-80", E, 450, 600, 1.25f, 1.4f, thrust: 80e3f, ispA: 270, ispV: 310, desc: "80 kN");
            P("eng90", "Motor Banana-350", E, 1500, 1800, 1.25f, 1.8f, thrust: 350e3f, ispA: 285, ispV: 325, desc: "350 kN");
            P("engV", "Motor Vácuo-V", E, 350, 1800, 1.25f, 1.5f, thrust: 50e3f, ispA: 140, ispV: 430, tech: "explor", desc: "50 kN, Isp 430 no vácuo");
            P("engT", "Motor Titã", E, 4500, 4500, 2.5f, 3f, thrust: 1000e3f, ispA: 290, ispV: 325, tech: "pesado", desc: "1000 kN");
            P("dec", "Separador", U, 50, 100, 1.25f, .25f, desc: "separa o estágio");
            P("chute", "Paraquedas", U, 100, 150, .9f, .6f, desc: "tecla P");
            P("legs", "Pernas de Pouso", U, 150, 250, 1.25f, .9f, desc: "aguenta pouso de até 14 m/s");
            P("shield", "Escudo Térmico", U, 400, 600, 1.35f, .35f, tech: "orbita", desc: "protege na reentrada");
            P("ant", "Antena", U, 20, 250, .5f, .8f, tech: "orbita", side: true, comm: true, desc: "transmite dados (T); alcance 2.000 km, não retransmite");
            P("termo", "Termômetro", S, 10, 200, .7f, .4f, side: true, arm: true, exp: "termo");
            P("baro", "Barômetro", S, 10, 300, .7f, .4f, tech: "voo", side: true, arm: true, exp: "baro");
            P("grav", "Gravímetro", S, 40, 500, .7f, .4f, tech: "orbita", side: true, arm: true, exp: "grav");
            P("sismo", "Sismógrafo", S, 80, 700, .8f, .5f, tech: "explor", side: true, arm: true, exp: "sismo");
            P("pod", "Módulo de Piloto", C, 1400, 2200, 1.25f, 1.4f, crew: 1, tech: "avanc", desc: "cabine com assento e painel; 1 macaco");
            P("tkMini", "Tanque Mini", T, 50, 120, .9f, 1f, fuel: 300, tech: "voo");
            P("engS", "Motor Mico-20", E, 150, 900, .9f, 1f, thrust: 20e3f, ispA: 250, ispV: 290, tech: "voo", desc: "20 kN, para sondas e foguetes pequenos");
            P("engX", "Motor Gorila-600", E, 2600, 7500, 2.5f, 2.4f, thrust: 600e3f, ispA: 295, ispV: 335, tech: "avanc", desc: "600 kN");
            P("adp", "Adaptador de Bocal", U, 80, 400, 1.9f, .5f, tech: "prop", desc: "liga peça larga a estreita");
            P("truss", "Treliça Estrutural", U, 120, 600, .8f, 2f, tech: "prop", desc: "suporte leve");
            P("dock", "Porta de Acoplagem", U, 80, 3500, 1.25f, .3f, tech: "estacao", desc: "acopla com outra nave (alvo G, acoplar U)");
            P("ant3", "Antena Parabólica (relé)", U, 120, 9000, 1f, .9f, tech: "estacao", side: true, comm: true, desc: "relé de longo alcance: retransmite sinais");
            P("solar", "Painel Solar", U, 40, 1500, .7f, .7f, tech: "orbita", side: true, arm: true, desc: "gera energia (visual por enquanto)");
            P("solar2", "Painel Solar Grande", U, 70, 2800, .9f, .9f, tech: "estacao", side: true, arm: true, desc: "painel duplo, 4 segmentos");
            P("bat", "Bateria", U, 60, 900, .8f, .6f, tech: "orbita", desc: "armazena energia (visual por enquanto)");
            P("ant2", "Antena de Longo Alcance", U, 40, 2500, .7f, 1f, tech: "estacao", side: true, comm: true, desc: "relé: retransmite sinais; alcance 1.000.000 km");
            P("acopl", "Acoplador", U, 90, 1800, 1.25f, .4f, tech: "estacao", desc: "porta de acoplamento");
            P("lab", "Laboratório Científico", S, 900, 6500, 1.9f, 2f, tech: "estacao", exp: "termo", exps: new[] { "termo", "baro" }, desc: "módulo de estação; carrega termômetro e barômetro");
            P("srbS", "Booster Sólido Pequeno", E, 140, 900, .5f, 2.6f, fuel: 700, thrust: 90e3f, ispA: 195, ispV: 215, tech: "voo", side: true, solid: true, desc: "lateral, não desliga; separador incluso");
            P("srbM", "Booster Sólido Médio", E, 330, 2400, .7f, 3.8f, fuel: 1900, thrust: 240e3f, ispA: 200, ispV: 225, tech: "prop", side: true, solid: true, desc: "lateral, não desliga; separador incluso");
            P("srbG", "Booster Sólido Grande", E, 800, 6200, 1f, 5.2f, fuel: 4800, thrust: 560e3f, ispA: 205, ispV: 230, tech: "pesado", side: true, solid: true, desc: "lateral, não desliga; separador incluso");
            P("lqb", "Booster Líquido", E, 420, 3800, .7f, 3.4f, fuel: 1500, thrust: 130e3f, ispA: 280, ispV: 315, tech: "avanc", side: true, desc: "lateral, regulável; separador incluso");
            P("fin", "Aleta Estabilizadora", U, 40, 250, .12f, 1.6f, tech: "voo", side: true, stab: true, desc: "lateral; estabiliza o voo na atmosfera");
            P("sdec", "Separador Lateral", U, 25, 0, .2f, .4f, hidden: true);
        }

        static void P(string id, string name, PartCategory cat, float mass, float cost, float w, float h,
            float fuel = 0, float thrust = 0, float ispA = 0, float ispV = 0, int crew = 0, string tech = null, string desc = null,
            bool probe = false, bool side = false, bool arm = false, bool comm = false, bool solid = false,
            bool hidden = false, bool stab = false, string exp = null, string[] exps = null)
        {
            float cd = id == "cap1" || id == "cap3" ? .28f
                : id == "pod" || id == "probe" ? .3f
                : id == "shield" ? .9f
                : id == "dec" ? .8f
                : id == "dock" ? .7f
                : cat == PartCategory.Engine ? .45f : .35f;
            var d = new PartDef
            {
                Id = id, Name = name, Category = cat, Mass = mass, Cost = cost, Width = w, Height = h,
                Fuel = fuel, Thrust = thrust, IspAtmosphere = ispA, IspVacuum = ispV, Crew = crew, TechId = tech,
                Description = desc, IsProbe = probe, IsSide = side, HasArm = arm, IsComm = comm, IsSolid = solid,
                IsHidden = hidden, IsStabilizer = stab, Experiment = exp, Experiments = exps, DragCoefficient = cd,
            };
            parts.Add(d);
            partById[id] = d;
        }
    }
}
