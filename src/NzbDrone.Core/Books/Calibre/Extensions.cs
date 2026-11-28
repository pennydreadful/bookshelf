using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Books.Calibre
{
    public static class Extensions
    {
        // Longer values are descriptions, not language names, and are not worth parsing
        private const int MaxLanguageLength = 200;

        private static readonly Dictionary<string, string> TwoToThree;
        private static readonly Dictionary<string, string> ByThree;
        private static readonly Dictionary<string, string> NameMap;
        private static readonly Dictionary<string, string> Aliases;

        private static readonly Regex WhitespaceRegex = new (@"\s+", RegexOptions.Compiled);
        private static readonly Regex TrailingParenthesesRegex = new (@"\s*\([^()]*\)$", RegexOptions.Compiled);
        private static readonly Regex ListSeparatorRegex = new (@",|;| and ", RegexOptions.Compiled);

        // Words that name a variety of a language, as in "american english" or "brazilian portuguese"
        private static readonly string[] RegionalAdjectives =
        {
            "american", "australian", "austrian", "belgian", "brazilian", "british", "canadian", "european",
            "indian", "international", "irish", "latin american", "mexican", "new zealand", "south african",
            "swiss", "uk", "us"
        };

        // generated from https://www.loc.gov/standards/iso639-2/ISO-639-2_utf-8.txt
        public static readonly Dictionary<string, string> BtoTmap = new ()
        {
            { "alb", "sqi" },
            { "arm", "hye" },
            { "baq", "eus" },
            { "bur", "mya" },
            { "chi", "zho" },
            { "cze", "ces" },
            { "dut", "nld" },
            { "fre", "fra" },
            { "geo", "kat" },
            { "ger", "deu" },
            { "gre", "ell" },
            { "ice", "isl" },
            { "mac", "mkd" },
            { "mao", "mri" },
            { "may", "msa" },
            { "per", "fas" },
            { "rum", "ron" },
            { "slo", "slk" },
            { "tib", "bod" },
            { "wel", "cym" }
        };

        public static HashSet<string> KnownLanguages { get; }

        static Extensions()
        {
            var assembly = Assembly.GetExecutingAssembly();
            TwoToThree = InitializeDictionary(assembly, "2to3.json");
            ByThree = InitializeDictionary(assembly, "by3.json");
            NameMap = InitializeDictionary(assembly, "name_map.json");
            Aliases = InitializeDictionary(assembly, "language_aliases.json");

            KnownLanguages = ByThree.Keys.ToHashSet();
        }

        // Labels that metadata sources use but the ISO tables do not list: retired codes such as
        // "iw", regional and informal names such as "american english" or "farsi"
        public static IReadOnlyDictionary<string, string> LanguageAliases => Aliases;

        private static Dictionary<string, string> InitializeDictionary(Assembly assembly, string resource)
        {
            var resources = assembly.GetManifestResourceNames();
            var stream = assembly.GetManifestResourceStream(resources.Single(x => x.EndsWith(resource)));

            string data;
            using (var reader = new StreamReader(stream))
            {
                data = reader.ReadToEnd();
            }

            return JsonSerializer.Deserialize<Dictionary<string, string>>(data);
        }

        // Translated from https://github.com/kovidgoyal/calibre/blob/ba06b7452228cfde9114e4735fb8d5785fba4955/src/calibre/utils/localization.py#L430
        // Also accepts ISO 639-2 style names that list alternatives, such as "Dutch; Flemish" or
        // "Catalan; Valencian", which metadata sources pass through unchanged, the aliases in
        // language_aliases.json, and a few common forms: "English (United States)", "eng.",
        // "American English" and lists such as "English, Spanish" (the first language we know).
        public static string CanonicalizeLanguage(this string raw)
        {
            if (raw.IsNullOrWhiteSpace() || raw.Length > MaxLanguageLength)
            {
                return null;
            }

            raw = WhitespaceRegex.Replace(raw.Trim().ToLowerInvariant(), " ");

            // The whole value first: some names contain ',' or ';', for example "greek, modern (1453-)"
            var code = CanonicalizeName(raw);
            if (code != null)
            {
                return code;
            }

            // Names that list alternatives, "dutch; flemish", then lists of languages, "english, spanish"
            if (raw.Contains(';'))
            {
                code = FirstKnown(raw.Split(';'));
            }

            if (code == null && (raw.Contains(',') || raw.Contains(" and ")))
            {
                code = FirstKnown(ListSeparatorRegex.Split(raw));
            }

            return code;
        }

        private static string FirstKnown(IEnumerable<string> parts)
        {
            foreach (var part in parts)
            {
                var code = CanonicalizeName(part.Trim());
                if (code != null)
                {
                    return code;
                }
            }

            return null;
        }

        // One name or code, as given and then in a normalised form
        private static string CanonicalizeName(string raw)
        {
            if (raw.IsNullOrWhiteSpace())
            {
                return null;
            }

            var code = Aliases.GetValueOrDefault(raw) ?? CanonicalizeSingleLanguage(raw);
            if (code != null)
            {
                return code;
            }

            // "english (united states)", "portuguese (brazil)", "eng."
            var name = TrailingParenthesesRegex.Replace(raw, string.Empty).TrimEnd('.', ' ');
            if (name.IsNullOrWhiteSpace())
            {
                return null;
            }

            if (name != raw)
            {
                code = Aliases.GetValueOrDefault(name) ?? CanonicalizeSingleLanguage(name);
                if (code != null)
                {
                    return code;
                }
            }

            // "bokmål, norwegian" is listed as "norwegian bokmål"
            var inverted = name.Split(", ");
            if (inverted.Length == 2 && NameMap.TryGetValue($"{inverted[1]} {inverted[0]}", out var named))
            {
                return named;
            }

            // "american english"
            foreach (var adjective in RegionalAdjectives)
            {
                if (name.Length > adjective.Length + 1 && name.StartsWith(adjective + " ", StringComparison.Ordinal))
                {
                    var language = name.Substring(adjective.Length + 1);
                    code = Aliases.GetValueOrDefault(language) ?? CanonicalizeSingleLanguage(language);
                    if (code != null)
                    {
                        return code;
                    }
                }
            }

            return null;
        }

        private static string CanonicalizeSingleLanguage(string raw)
        {
            if (raw.IsNullOrWhiteSpace())
            {
                return null;
            }

            // A full name, which may itself contain '-', for example "greek, modern (1453-)"
            if (raw.Length > 3 && NameMap.TryGetValue(raw, out var named))
            {
                return named;
            }

            var tag = raw.Replace('_', '-').Split('-', 2)[0].Trim();

            if (tag.IsNullOrWhiteSpace())
            {
                return null;
            }

            // A retired code with a region, "iw-il"
            if (tag != raw && Aliases.TryGetValue(tag, out var alias))
            {
                return alias;
            }

            return tag.Length switch
            {
                2 when TwoToThree.TryGetValue(tag, out var lang) => lang,
                3 when ByThree.ContainsKey(tag) => tag,
                3 when BtoTmap.TryGetValue(tag, out var mapped) => mapped,
                _ => NameMap.GetValueOrDefault(tag) ?? NameMap.GetValueOrDefault(tag + " (macrolanguage)") ?? NameMap.GetValueOrDefault(InvertName(tag))
            };
        }

        // "scottish gaelic" is listed as "gaelic, scottish"
        private static string InvertName(string name)
        {
            var words = name.Split(' ');

            return words.Length == 2 ? $"{words[1]}, {words[0]}" : name;
        }
    }
}
