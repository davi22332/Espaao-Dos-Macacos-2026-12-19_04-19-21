using System;
using System.Collections.Generic;
using MacacosNoEspaco.Data;
using MacacosNoEspaco.Orbit;
using UnityEngine;

namespace MacacosNoEspaco.Facilities
{
    [Serializable]
    public sealed class AstronautRecord
    {
        public string Name;
        public string Role;
        public bool Selected;
    }

    [Serializable]
    sealed class CareerSaveData
    {
        public int Science;
        public List<string> UnlockedTechs = new List<string>();
        public List<AstronautRecord> Crew = new List<AstronautRecord>();
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CareerProgression
    {
        const string SaveKey = "macacos.career.phaseD.v1";
        static CareerSaveData state;

        public static int Science => Data().Science;
        public static IReadOnlyList<AstronautRecord> Crew => Data().Crew;

        static CareerSaveData Data()
        {
            if (state != null) return state;
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { state = JsonUtility.FromJson<CareerSaveData>(PlayerPrefs.GetString(SaveKey)); }
                catch { state = null; }
            }

            if (state == null)
            {
                state = new CareerSaveData { Science = 35 };
                state.UnlockedTechs.Add("voo");
                string[] names = GameCatalog.MonkeyNames;
                string[] roles = GameCatalog.Roles;
                for (int i = 0; i < Math.Min(6, names.Length); i++)
                    state.Crew.Add(new AstronautRecord { Name = names[i], Role = roles[i % roles.Length], Selected = i == 0 });
                Save();
            }

            if (state.UnlockedTechs == null) state.UnlockedTechs = new List<string>();
            if (state.Crew == null) state.Crew = new List<AstronautRecord>();
            return state;
        }

        public static bool IsTechUnlocked(string techId)
        {
            if (string.IsNullOrEmpty(techId)) return true;
            return Data().UnlockedTechs.Contains(techId);
        }

        public static bool TryUnlock(TechDef tech)
        {
            if (tech == null || IsTechUnlocked(tech.Id) || Data().Science < tech.Cost) return false;
            state.Science -= tech.Cost;
            state.UnlockedTechs.Add(tech.Id);
            Save();
            return true;
        }

        public static bool IsCrewSelected(string name)
        {
            foreach (AstronautRecord member in Data().Crew)
                if (member.Name == name) return member.Selected;
            return false;
        }

        public static void SetCrewSelected(string name, bool selected)
        {
            foreach (AstronautRecord member in Data().Crew)
                if (member.Name == name) { member.Selected = selected; Save(); return; }
        }

        public static List<string> PrepareCrew(RocketDesign design)
        {
            var selected = new List<string>();
            if (design == null) return selected;
            int capacity = Math.Max(0, DesignStats.Compute(design).Crew);
            foreach (AstronautRecord member in Data().Crew)
            {
                if (!member.Selected || selected.Count >= capacity) continue;
                selected.Add(member.Name);
            }
            return selected;
        }

        static void Save()
        {
            if (state == null) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }
}