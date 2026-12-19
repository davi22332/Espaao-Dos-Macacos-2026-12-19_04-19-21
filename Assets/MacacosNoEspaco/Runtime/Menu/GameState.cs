using UnityEngine;

namespace MacacosNoEspaco.Menu
{
    /// Estado do jogo + bônus de país aplicados aos cálculos (fachada sobre GameSession).
    public static class GameState
    {
        static readonly string[] Ids = { "eua", "urss", "china", "europa" };

        public static string CountryId { get { return Ids[Mathf.Clamp(GameSession.Country, 0, Ids.Length - 1)]; } }
        public static string PlayerName { get { return GameSession.PlayerName; } }
        public static GameMode Mode { get { return GameSession.Mode; } }
        public static double Money { get { return GameSession.Money; } }
        public static double Science { get { return GameSession.Science; } }
        public static int Day { get { return GameSession.Day; } }

        /// EUA: +10% de dinheiro em missões.
        public static float MissionMoneyMult { get { return CountryId == "eua" ? 1.10f : 1f; } }
        /// URSS: peças 10% mais baratas.
        public static float PartPriceMult { get { return CountryId == "urss" ? 0.90f : 1f; } }
        /// China: +15% de ciência recuperada.
        public static float ScienceMult { get { return CountryId == "china" ? 1.15f : 1f; } }
        /// Europa: +15% ao recuperar peças.
        public static float PartRecoveryMult { get { return CountryId == "europa" ? 1.15f : 1f; } }

        public static bool CanAfford(double cost) { return GameSession.Infinite || GameSession.Money >= cost; }

        public static bool Spend(double cost)
        {
            if (!CanAfford(cost)) return false;
            if (!GameSession.Infinite) GameSession.Money -= cost;
            GameSession.Save(); return true;
        }

        /// Recompensa de missão, já com bônus do país.
        public static double EarnMission(double baseReward)
        {
            double v = baseReward * MissionMoneyMult;
            if (!GameSession.Infinite) GameSession.Money += v;
            GameSession.Save(); return v;
        }

        /// Ciência obtida em voo/experimento, já com bônus do país.
        public static double EarnScience(double baseScience)
        {
            double v = baseScience * ScienceMult;
            GameSession.Science += v; GameSession.Save(); return v;
        }

        /// Dinheiro ao recuperar peças (valor base das peças recuperadas).
        public static double RecoverParts(double baseValue)
        {
            double v = baseValue * PartRecoveryMult;
            if (!GameSession.Infinite) GameSession.Money += v;
            GameSession.Save(); return v;
        }

        public static void NextDay(int days = 1) { GameSession.Day += Mathf.Max(0, days); GameSession.Save(); }
    }
}
