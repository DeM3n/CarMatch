using CarMatch.Core;
using UnityEngine;

namespace CarMatch.Gameplay
{
    public static class VisualPalette
    {
        public static readonly Color BackgroundColor = Hex("#151922");
        public static readonly Color RoadColor = Hex("#242B38");
        public static readonly Color GridBackgroundColor = Hex("#1C222D");
        public static readonly Color CellFloorColor = Hex("#2A3242");
        public static readonly Color CellFloorAltColor = Hex("#2E3748");
        public static readonly Color WallColor = Hex("#3F4C63");
        public static readonly Color CrateColor = Hex("#B88451");
        public static readonly Color TunnelColor = Hex("#141923");
        public static readonly Color ElevatorPlatformColor = Hex("#283E52");
        public static readonly Color ElevatorBorderColor = Hex("#4DA6FF");
        public static readonly Color SwitchColor = Hex("#F5C542");
        public static readonly Color SwitchLitColor = Hex("#2ECC71");
        public static readonly Color DarkZoneOverlayColor = new Color(0.05f, 0.07f, 0.12f, 0.90f);

        private static readonly Color[] DarkZoneAccentColors =
        {
            Hex("#F5C542"), // #1 Amber Yellow
            Hex("#38E8FF"), // #2 Electric Cyan
            Hex("#FF6BDB"), // #3 Neon Magenta
            Hex("#B8FF4A")  // #4 Lime
        };

        public static Color GetDarkZoneAccentColor(int zeroBasedIndex)
        {
            int idx = ((zeroBasedIndex % DarkZoneAccentColors.Length) + DarkZoneAccentColors.Length) % DarkZoneAccentColors.Length;
            return DarkZoneAccentColors[idx];
        }
        public static readonly Color MysteryCarColor = Hex("#636E7B");
        public static readonly Color TrayPanelColor = Hex("#1E2430");
        public static readonly Color TraySlotColor = Hex("#12161E");
        public static readonly Color TrayDangerColor = Hex("#E74C3C");

        public static Color GetCarColor(CarColor color)
        {
            switch (color)
            {
                case CarColor.Red: return Hex("#E74C3C");
                case CarColor.Blue: return Hex("#3498DB");
                case CarColor.Green: return Hex("#2ECC71");
                case CarColor.Yellow: return Hex("#F1C40F");
                case CarColor.Purple: return Hex("#9B59B6");
                case CarColor.Orange: return Hex("#E67E22");
                default: return Color.white;
            }
        }

        public static string GetColorShortCode(CarColor color)
        {
            switch (color)
            {
                case CarColor.Red: return "R";
                case CarColor.Blue: return "B";
                case CarColor.Green: return "G";
                case CarColor.Yellow: return "Y";
                case CarColor.Purple: return "P";
                case CarColor.Orange: return "O";
                default: return "?";
            }
        }

        public static Color GetRoofTint(Color bodyColor)
        {
            return Color.Lerp(bodyColor, Color.white, 0.32f);
        }

        public static Color GetBlockedTint(Color bodyColor)
        {
            return Color.Lerp(bodyColor, new Color(0.14f, 0.16f, 0.20f, 1f), 0.45f);
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed))
            {
                return parsed;
            }
            return Color.white;
        }
    }
}
