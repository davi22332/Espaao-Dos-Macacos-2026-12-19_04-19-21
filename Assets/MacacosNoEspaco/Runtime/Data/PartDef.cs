using System;

namespace MacacosNoEspaco.Data
{
    public enum PartCategory { Command, Tank, Engine, Utility, Science }

    /// <summary>Definição de uma peça de foguete (dados portados de PARTS do jogo HTML).</summary>
    [Serializable]
    public sealed class PartDef
    {
        public string Id;
        public string Name;
        public PartCategory Category;
        public float Mass;            // massa seca (kg)
        public float Cost;
        public float Width;           // m
        public float Height;          // m
        public float Fuel;            // kg
        public float Thrust;          // N no vácuo
        public float IspAtmosphere;
        public float IspVacuum;
        public int Crew;
        public string TechId;
        public string Description;
        public string Experiment;
        public string[] Experiments;
        public bool IsProbe, IsSide, HasArm, IsComm, IsSolid, IsHidden, IsStabilizer;
        public float DragCoefficient;

        public float Radius => Width * 0.5f;
        public bool IsEngine => Category == PartCategory.Engine;
        public override string ToString() => Name;
    }

    /// <summary>Grupo de peças laterais presas a uma peça da pilha, repetidas em simetria.</summary>
    [Serializable]
    public sealed class SideGroup
    {
        public string Id;
        public int At;            // índice da peça da pilha (0 = topo)
        public int Count;
        public float Rotation;
        public float Offset;

        public SideGroup(string id, int at, int count = 1, float rotation = 0f, float offset = 0f)
        {
            Id = id; At = at; Count = count; Rotation = rotation; Offset = offset;
        }
    }

    [Serializable]
    public sealed class RocketDesign
    {
        public string Name;
        public string[] Stack;        // topo primeiro
        public SideGroup[] Sides;
        public string Note;
    }

    [Serializable]
    public sealed class TechDef
    {
        public string Id, Name, Description;
        public int Cost;
    }

    [Serializable]
    public sealed class CountryDef
    {
        public string Id, Name, Perk, Description, ColorHex;
    }
}
