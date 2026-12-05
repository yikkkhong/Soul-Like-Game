using UnityEngine;

namespace Soul
{
    public static class FortressProgress
    {
        const string Abilities = "AbilitiesUnlocked";
        const string Checkpoint = "BossCheckpointReached";

        public static bool AbilitiesUnlocked
        {
            get => PlayerPrefs.GetInt(Abilities, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Abilities, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        const string Started = "FortressJourneyStarted";
        public static bool CanContinue => PlayerPrefs.GetInt(Started, 0) == 1 || AtGate || AbilitiesUnlocked;

        public static bool AtGate => PlayerPrefs.GetInt(Checkpoint, 0) == 1;

        public static void ReachGate()
        {
            PlayerPrefs.SetInt(Abilities, AbilitiesUnlocked ? 1 : 0);
            PlayerPrefs.SetInt(Checkpoint, 1);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            PlayerPrefs.SetInt(Started, 1);
            PlayerPrefs.SetInt(Abilities, 0);
            PlayerPrefs.SetInt(Checkpoint, 0);
            PlayerPrefs.Save();
        }
    }
}
