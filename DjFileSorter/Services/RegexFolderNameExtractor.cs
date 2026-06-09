using System;
using System.IO;
using System.Text.RegularExpressions;

namespace DjFileSorter.Services
{
    public class RegexFolderNameExtractor : IFolderNameExtractor
    {
        // Erkennung: führende Ziffern + nächstes Zeichen (falls vorhanden)
        private static readonly Regex LeadingDigitsWithNext = new Regex(@"^(?<digits>\d+)(?<next>.?)", RegexOptions.Compiled);
        private static readonly Regex RemoveLeadingDigits = new Regex(@"^\d+", RegexOptions.Compiled);
        private static readonly Regex RemoveLeadingDot = new Regex(@"^\.", RegexOptions.Compiled);
        private static readonly Regex BeforeDash = new Regex(@"^(.*?)(?:-.*)?$", RegexOptions.Compiled);

        public string Extract(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return "UNKNOWN";

            string name = Path.GetFileNameWithoutExtension(fileName) ?? string.Empty;
            name = name.Trim();

            // Prüfe führende Ziffern und das folgende Zeichen
            var m = LeadingDigitsWithNext.Match(name);
            if (m.Success)
            {
                string next = m.Groups["next"].Value;
                // Behalten wenn nächstes Zeichen ein Komma ist
                // oder wenn kein Punkt folgt und kein Buchstabe folgt (z.B. Ende, Leerzeichen, Bindestrich)
                if (next == ","
                    || (next != "." && (next == string.Empty || !char.IsLetter(next, 0))))
                {
                    // behalten: nichts entfernen
                }
                else
                {
                    // entfernen: führende Ziffern (z.B. gefolgt von '.' oder Buchstabe)
                    name = RemoveLeadingDigits.Replace(name, string.Empty).TrimStart();
                }
            }

            // Falls nach Entfernen ein führender Punkt übrig bleibt -> entfernen
            name = RemoveLeadingDot.Replace(name, string.Empty);

            // Nur den Teil vor dem ersten '-' behalten
            var m2 = BeforeDash.Match(name);
            name = m2.Success ? m2.Groups[1].Value : name;

            name = name.Trim();

            if (string.IsNullOrEmpty(name))
                return "UNKNOWN";

            return name.ToUpperInvariant();
        }
    }
}
