using System;
using System.Globalization;
using UnityEngine;

namespace MacacosNoEspaco.Menu
{
    public enum GameMode { Carreira, Ciencia, Livre }

    [Serializable]
    public class SaveData { public int country; public string name; public int mode; public double money; public double science; public int day; }

    public struct CountryInfo
    {
        public string Name, Bonus, Desc;
        public CountryInfo(string n, string b, string d) { Name = n; Bonus = b; Desc = d; }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameSession
    {
        public static readonly CountryInfo[] Countries =
        {
            new CountryInfo("Estados Unidos", "+10% de dinheiro em missões", "Indústria forte e muito patrocínio."),
            new CountryInfo("União Soviética", "Peças 10% mais baratas", "Foguetes robustos feitos em série."),
            new CountryInfo("China", "+15% de ciência recuperada", "Muitos cientistas e experimentos."),
            new CountryInfo("Europa", "+15% ao recuperar peças", "Engenharia cooperativa e reaproveitamento."),
        };

        public static int Country;
        public static string PlayerName = "Jogador";
        public static GameMode Mode;
        public static double Money = 25000, Science;
        public static int Day = 1;
        public static bool Started;
        public static bool Infinite { get { return Mode != GameMode.Carreira; } }
        public static readonly CultureInfo PT = new CultureInfo("pt-BR");
        const string Key = "MNE_Session";

        public static bool HasSave { get { return PlayerPrefs.HasKey(Key); } }

        public static void Begin(int country, string name, GameMode mode)
        {
            Country = country;
            PlayerName = string.IsNullOrWhiteSpace(name) ? "Jogador" : name.Trim();
            Mode = mode;
            Money = mode == GameMode.Carreira ? 25000 : double.PositiveInfinity;
            Science = 0; Day = 1; Started = true;
            Save();
        }

        public static void Save()
        {
            var d = new SaveData { country = Country, name = PlayerName, mode = (int)Mode, money = Infinite ? 0 : Money, science = Science, day = Day };
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        public static bool Load()
        {
            if (!HasSave) return false;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                Country = Mathf.Clamp(d.country, 0, Countries.Length - 1);
                PlayerName = d.name; Mode = (GameMode)d.mode;
                Money = Infinite ? double.PositiveInfinity : d.money;
                Science = d.science; Day = Mathf.Max(1, d.day); Started = true;
                return true;
            }
            catch { return false; }
        }

        public static string MoneyText { get { return Infinite ? "∞" : "$" + Money.ToString("N0", PT); } }
        public static string ScienceText { get { return Science.ToString("0.0", PT); } }
    }
}
