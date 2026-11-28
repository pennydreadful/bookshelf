using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Test.Framework;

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
        [TestCase("not a language")]
        [TestCase("; ;")]
        public void should_return_null_when_unknown_or_empty(string raw)
        {
            raw.CanonicalizeLanguage().Should().BeNull();
        }
    }
}
