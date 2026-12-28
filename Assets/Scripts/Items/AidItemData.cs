using ForestGame.Managers;
using UnityEngine;

namespace ForestGame.Items
{
    public static class AidItemData
    {
        public static string GetDisplayName(AidItemType type)
        {
            switch (type)
            {
                case AidItemType.Apple: return "Apple (Heal)";
                case AidItemType.Shield: return "Shield (Defense)";
                case AidItemType.StrengthPotion: return "Power Potion";
                case AidItemType.SmokeBomb: return "Smoke Bomb";
                case AidItemType.FlightTool: return "Flight Wings";
                default: return "Item";
            }
        }

        public static string GetShortLabel(AidItemType type)
        {
            switch (type)
            {
                case AidItemType.Apple: return "Apple";
                case AidItemType.Shield: return "Shield";
                case AidItemType.StrengthPotion: return "Power";
                case AidItemType.SmokeBomb: return "Smoke";
                case AidItemType.FlightTool: return "Fly";
                default: return "Item";
            }
        }

        public static Color GetColor(AidItemType type)
        {
            switch (type)
            {
                case AidItemType.Apple: return new Color(0.92f, 0.20f, 0.20f);
                case AidItemType.Shield: return new Color(0.22f, 0.65f, 0.98f);
                case AidItemType.StrengthPotion: return new Color(0.98f, 0.52f, 0.12f);
                case AidItemType.SmokeBomb: return new Color(0.45f, 0.48f, 0.55f);
                case AidItemType.FlightTool: return new Color(1.0f, 0.85f, 0.22f);
                default: return Color.white;
            }
        }
    }
}
