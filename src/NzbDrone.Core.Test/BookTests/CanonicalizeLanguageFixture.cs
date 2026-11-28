using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Test.Framework;
using CalibreExtensions = NzbDrone.Core.Books.Calibre.Extensions;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class CanonicalizeLanguageFixture : CoreTest
    {
        [TestCase("eng", "eng")]
        [TestCase("en", "eng")]
        [TestCase("en-US", "eng")]
        [TestCase("en_GB", "eng")]
        [TestCase("English", "eng")]
        [TestCase(" english ", "eng")]
        [TestCase("dut", "nld")]
        [TestCase("fre", "fra")]
        [TestCase("Dutch", "nld")]
        [TestCase("Catalan", "cat")]
        public void should_map_codes_and_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("Dutch; Flemish", "nld")]
        [TestCase("Catalan; Valencian", "cat")]
        [TestCase("Spanish; Castilian", "spa")]
        [TestCase("Panjabi; Punjabi", "pan")]
        [TestCase("Romanian; Moldavian; Moldovan", "ron")]
        [TestCase("Kirghiz; Kyrgyz", "kir")]
        [TestCase("Gaelic; Scottish Gaelic", "gla")]
        [TestCase("Bokmål, Norwegian; Norwegian Bokmål", "nob")]
        [TestCase("Norwegian Nynorsk; Nynorsk, Norwegian", "nno")]
        public void should_map_names_that_list_alternatives(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("Greek, Modern (1453-)", "ell")]
        [TestCase("Swahili", "swa")]
        [TestCase("Malay", "msa")]
        [TestCase("Central Khmer", "khm")]
        public void should_map_other_iso_639_2_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("null")]
        [TestCase("NULL")]
        [TestCase("not a language")]
        [TestCase("; ;")]
        [TestCase(", ,")]
        [TestCase("-en")]
        [TestCase("-")]
        [TestCase(".")]
        [TestCase("()")]
        [TestCase("(english)")]
        [TestCase("日本語")]
        [TestCase("Français")]
        [TestCase("Algonquian languages")]
        [TestCase("old english")]
        [TestCase("creoles and pidgins, english based")]
        public void should_return_null_when_unknown_or_empty(string raw)
        {
            raw.CanonicalizeLanguage().Should().BeNull();
        }

        [Test]
        public void should_return_null_for_very_long_values()
        {
            ("english " + new string('x', 10000)).CanonicalizeLanguage().Should().BeNull();
            string.Join(", ", Enumerable.Repeat("english", 2000)).CanonicalizeLanguage().Should().BeNull();
        }

        [Test]
        public void should_map_long_lists_within_the_limit()
        {
            (string.Join(", ", Enumerable.Repeat("xx", 40)) + ", english").CanonicalizeLanguage().Should().Be("eng");
        }

        [TestCase("en-", "eng")]
        [TestCase("EN", "eng")]
        [TestCase("  English  ", "eng")]
        [TestCase("english  (united   states)", "eng")]
        public void should_tolerate_case_whitespace_and_separators(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("iw", "heb")]
        [TestCase("in", "ind")]
        [TestCase("ji", "yid")]
        [TestCase("mo", "ron")]
        [TestCase("jw", "jav")]
        [TestCase("sh", "hbs")]
        [TestCase("iw-IL", "heb")]
        [TestCase("in_ID", "ind")]
        public void should_map_retired_two_letter_codes(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("English (US)")]
        [TestCase("English (UK)")]
        [TestCase("English (United States)")]
        [TestCase("English (United Kingdom)")]
        [TestCase("English (Australia)")]
        [TestCase("English (Canada)")]
        [TestCase("English (India)")]
        [TestCase("American English")]
        [TestCase("British English")]
        [TestCase("Australian English")]
        [TestCase("eng.")]
        [TestCase("Eng.")]
        [TestCase("English.")]
        public void should_map_english_variants(string raw)
        {
            raw.CanonicalizeLanguage().Should().Be("eng");
        }

        [TestCase("Farsi", "fas")]
        [TestCase("Mandarin", "cmn")]
        [TestCase("Cantonese", "yue")]
        [TestCase("Gaelic", "gla")]
        [TestCase("Flemish", "nld")]
        [TestCase("Castilian", "spa")]
        [TestCase("Valencian", "cat")]
        [TestCase("Brazilian Portuguese", "por")]
        [TestCase("Portuguese (Brazil)", "por")]
        [TestCase("Filipino", "fil")]
        [TestCase("Chinese (Simplified)", "zho")]
        public void should_map_informal_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("English, Spanish", "eng")]
        [TestCase("Spanish, English", "spa")]
        [TestCase("English and French", "eng")]
        [TestCase("Xyzzy, French", "fra")]
        [TestCase("English (US), Spanish", "eng")]
        [TestCase("Farsi, English", "fas")]
        [TestCase("Bokmål, Norwegian", "nob")]
        [TestCase("Nynorsk, Norwegian", "nno")]
        [TestCase("Greek, Modern (1453-)", "ell")]
        [TestCase("Gaelic, Scottish", "gla")]
        public void should_map_comma_lists_after_whole_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        // Labels seen in a real library's Editions table
        [TestCase("eng", "eng")]
        [TestCase("Dutch; Flemish", "nld")]
        [TestCase("Greek, Modern (1453-)", "ell")]
        [TestCase("Catalan; Valencian", "cat")]
        [TestCase("Bokmål, Norwegian; Norwegian Bokmål", "nob")]
        [TestCase("tur", "tur")]
        [TestCase("spa", "spa")]
        [TestCase("Asturian; Bable; Leonese; Asturleonese", "ast")]
        [TestCase("Adyghe; Adygei", "ady")]
        public void should_still_map_real_labels(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [Test]
        public void aliases_should_be_lowercase_and_map_to_known_codes()
        {
            CalibreExtensions.LanguageAliases.Should().NotBeEmpty();

            foreach (var alias in CalibreExtensions.LanguageAliases)
            {
                alias.Key.Should().Be(alias.Key.Trim().ToLowerInvariant());
                CalibreExtensions.KnownLanguages.Should().Contain(alias.Value, "alias '{0}' must map to a known ISO 639-3 code", alias.Key);
            }
        }

        [Test]
        public void every_alias_should_map_to_its_code()
        {
            foreach (var alias in CalibreExtensions.LanguageAliases)
            {
                alias.Key.CanonicalizeLanguage().Should().Be(alias.Value, "alias '{0}'", alias.Key);
            }
        }
    }
}
