using System.Collections.Generic;

namespace Cykelbud
{
    /// <summary>Türkçe / English / Dansk metinler.</summary>
    public static class Lang
    {
        public static int Current;
        public static readonly string[] Names = { "Türkçe", "English", "Dansk" };

        static readonly Dictionary<string, string[]> texts = new Dictionary<string, string[]>
        {
            { "subtitle",  new[] { "Kopenhag kurye yarışı — prototip 0.2", "Copenhagen courier race — prototype 0.2", "Københavnsk budløb — prototype 0.2" } },
            { "join",      new[] { "Katılmak için {0}", "Press {0} to join", "Tryk {0} for at deltage" } },
            { "player",    new[] { "Oyuncu {0}", "Player {0}", "Spiller {0}" } },
            { "controls",  new[] { "Sol çubuk: sür · {0}: sprint · {1}: fren · {2}: zil", "Left stick: ride · {0}: sprint · {1}: brake · {2}: bell", "Venstre stik: kør · {0}: spurt · {1}: brems · {2}: klokke" } },
            { "lang",      new[] { "{0}: dil", "{0}: language", "{0}: sprog" } },
            { "paused",    new[] { "DURAKLATILDI", "PAUSED", "PAUSE" } },
            { "resume",    new[] { "{0}: devam", "{0}: resume", "{0}: fortsæt" } },
            { "quit",      new[] { "{0}: çıkış", "{0}: quit", "{0}: afslut" } },
            { "quitHint",  new[] { "Esc: çıkış", "Esc: quit", "Esc: afslut" } },
            { "surface_bikelane", new[] { "Bisiklet yolu", "Bike lane", "Cykelsti" } },
            { "surface_road",     new[] { "Yol", "Road", "Vej" } },
            { "surface_sidewalk", new[] { "Kaldırım", "Sidewalk", "Fortov" } },
            { "surface_grass",    new[] { "Çimen", "Grass", "Græs" } },
            { "street",    new[] { "Valby Langgade", "Valby Langgade", "Valby Langgade" } },
        };

        public static string T(string key, params object[] args)
        {
            if (!texts.TryGetValue(key, out var arr)) return key;
            var s = arr[Current];
            return args != null && args.Length > 0 ? string.Format(s, args) : s;
        }

        public static void Next() => Current = (Current + 1) % Names.Length;
    }
}
