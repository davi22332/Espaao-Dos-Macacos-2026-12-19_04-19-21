using UnityEngine;

namespace MacacosNoEspaco.SpaceCenter
{
    /// Pontos do jogador mostrados no HUD do Centro Espacial (ainda não existia no GameSession).
    public static class HubScore
    {
        const string Key = "MNE_Points";

        public static int Points { get { return PlayerPrefs.GetInt(Key, 0); } }

        public static void Add(int amount)
        {
            PlayerPrefs.SetInt(Key, Mathf.Max(0, Points + amount));
            PlayerPrefs.Save();
        }

        public static void Reset() { PlayerPrefs.SetInt(Key, 0); PlayerPrefs.Save(); }
    }
}
