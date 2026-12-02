using UnityEngine;

namespace Catnight
{
    // Hall & Chart at the table; warm coast and cool shadows on the island.
    public static class Palette
    {
        public static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var color); return color; }
        public static readonly Color Ink = Hex("#202728");
        public static readonly Color Oak = Hex("#29241D");
        public static readonly Color Brass = Hex("#D6B270");
        public static readonly Color Parchment = Hex("#EBDCB7");
        public static readonly Color Crimson = Hex("#943E38");
        public static readonly Color Sea = Hex("#218F9A");
        public static readonly Color[] Players = { Hex("#B84A3C"), Hex("#589BAE"), Hex("#EEE0BC"), Hex("#D98B3F") };

        internal static void AddGroundDetail(Material material)
        {
            material.SetFloat("_GroundDetail", 1);
            foreach (string layer in new[] { "Grass", "Soil", "Rock", "Sand" })
                material.SetTexture("_" + layer + "Detail", Resources.Load<Texture2D>("Generated/Textures/ground-" + layer.ToLowerInvariant()));
        }
        // Seat colours by the engine key (violet is shown as orange).
        public static Color Player(string key)
        {
            switch (key) { case "crimson": return Players[0]; case "frost": return Players[1]; case "bone": return Players[2]; default: return Players[3]; }
        }
        public static Color Terrain(string name)
        {
            switch (name)
            {
                case "witchwood": return Hex("#5C804A");
                case "ashen": return Hex("#B98659");
                case "moors": return Hex("#9DB66A");
                case "fields": return Hex("#D2B868");
                case "peaks": return Hex("#929991");
                default: return Hex("#D5C295");
            }
        }
    }
}
