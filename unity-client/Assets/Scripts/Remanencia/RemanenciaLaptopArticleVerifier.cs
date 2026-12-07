using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MyVirtualCommunity.Client.Remanencia
{
    public sealed class ArticleVerificationResult
    {
        public IReadOnlyList<string> NewlyMatchedFacts { get; }
        public IReadOnlyList<string> AccumulatedFacts { get; }
        public bool IsThresholdMet { get; }
        public string VerificationState => IsThresholdMet ? "information_sufficient" : "information_insufficient";

        public ArticleVerificationResult(
            IReadOnlyList<string> newlyMatchedFacts,
            IReadOnlyList<string> accumulatedFacts,
            bool isThresholdMet)
        {
            NewlyMatchedFacts = newlyMatchedFacts;
            AccumulatedFacts = accumulatedFacts;
            IsThresholdMet = isThresholdMet;
        }
    }

    /// <summary>
    /// Authoritative, deterministic external-article verifier for Remanencia 07.42.
    /// Grounded strictly in the verified TV Azteca Ciudad Juárez report:
    /// https://www.aztecaciudadjuarez.com/noticias/cobalto-60-que-paso-el-hotel-abandonado-en-la-zona-pronaf-ciudad-juarez/
    /// Published: 2024-11-10 (10/11/2024 13:17) by Blaire Michel.
    ///
    /// Required acceptance threshold (Addendum & 07.42B):
    ///   F1 (Article-specific attribution claiming Hotel de las Palomas is in PRONAF; kept
    ///       conceptually separate from verified real-world Ciudad Juárez geography)
    ///   AND F3 (Cobalt-60 claim framed as unconfirmed rumor / urban legend)
    ///   AND F_DATE (Publication date November 10, 2024 -> canonical 2024-11-10)
    ///
    /// Operates purely on player-submitted messages without any LLM involvement.
    /// </summary>
    public static class RemanenciaLaptopArticleVerifier
    {
        public const string FactF1HotelPronaf = "F1";
        public const string FactF1HotelReference = "F1_HOTEL_REFERENCE";
        public const string FactF1PronafAttribution = "F1_PRONAF_ATTRIBUTION";
        public const string FactF3CobaltRumor = "F3";
        public const string FactF3CobaltReference = "F3_COBALT_REFERENCE";
        public const string FactF3UnconfirmedFraming = "F3_UNCONFIRMED_FRAMING";
        public const string FactFDatePublication = "F_DATE";
        public const string FactF2Abandoned90s = "F2";
        public const string FactF4Incident1983 = "F4";
        public const string FactF5Sold2024 = "F5";
        public const string FactOptionalTime = "F_TIME";
        public const string FactOptionalAuthor = "F_AUTHOR";
        public const string CanonicalPublicationDate = "2024-11-10";

        private struct FactRule
        {
            public string FactId;
            public Func<string, string, bool> Matcher; // (paddedWordText, rawAccentFoldedText) -> matched
        }

        private static readonly string[] CobaltTerms =
        {
            "cobalto 60",
            "cobalto60",
            "cobalt 60",
            "cobalt60",
            "co 60",
            "co60"
        };

        private static readonly string[] UnconfirmedFramingTerms =
        {
            "rumor", "rumores", "rumour", "rumours",
            "leyenda", "leyendas", "leyenda urbana", "urban legend", "legend", "legends",
            "mito", "mitos", "myth", "myths",
            "no confirmado", "no esta confirmado", "sin confirmar", "nunca confirmado", "nunca se confirmo", "no se confirmo", "jamás confirmado", "jamas confirmado", "jamas se confirmo",
            "sin pruebas", "no hay pruebas", "no existe documento", "no hay documento", "sin documento",
            "sin estudios", "no hay estudios", "no respalda", "sin respaldo",
            "supuesto", "supuesta", "supuestamente", "presunto", "presunta", "presuntamente",
            "version", "versiones", "dicen que", "se dice", "se cree",
            "unconfirmed", "not confirmed", "never confirmed", "unproven", "not proven", "unverified", "not verified",
            "no official", "no scientific", "no proof", "no evidence", "without proof", "without evidence",
            "alleged", "allegedly", "reported claim", "claims", "claimed", "hearsay"
        };

        private static readonly string[] AbandonmentVerbTerms =
        {
            "abandonado", "abandono", "abandoned", "inconcluso", "sin terminar", "unfinished", "closed", "cerrado", "detuvo", "halted"
        };

        private static readonly string[] NinetiesTerms =
        {
            "noventa", "noventas", "los 90", "anos 90", "los anos 90", "los noventa", "decada de los 90", "inicios de los 90",
            "90s", "1990", "1990s", "nineties", "early 90s"
        };

        private static readonly string[] SaleTerms =
        {
            "vendio", "vendido", "venta", "compro", "sold", "sale", "purchased", "retomar", "continuar", "resume", "rehabilitar", "reactivar"
        };

        private static readonly Regex IsoDateRegex = new Regex(@"\b2024[-/.]11[-/.]10\b", RegexOptions.Compiled);
        private static readonly Regex SpanishSlashDateRegex = new Regex(@"\b10[-/.]11[-/.]2024\b", RegexOptions.Compiled);
        private static readonly Regex SpanishDayMonthYearRegex = new Regex(
            @"\b(?:10|diez)\s+(?:de\s+)?(?:noviembre|nov\.?)\s+(?:de(?:l)?\s+)?2024\b",
            RegexOptions.Compiled);
        private static readonly Regex SpanishMonthDayYearRegex = new Regex(
            @"\b(?:noviembre|nov\.?)\s+(?:10|diez)(?:\s*,?\s*(?:de(?:l)?\s+)?)?2024\b",
            RegexOptions.Compiled);
        private static readonly Regex EnglishDayMonthYearRegex = new Regex(
            @"\b10(?:th)?\s+(?:of\s+)?(?:november|nov\.?)\s*,?\s*2024\b",
            RegexOptions.Compiled);
        private static readonly Regex EnglishMonthDayYearRegex = new Regex(
            @"\b(?:november|nov\.?)\s+10(?:th)?\s*,?\s*2024\b",
            RegexOptions.Compiled);
        private static readonly Regex Time1317Regex = new Regex(@"\b13[:h.]17\b", RegexOptions.Compiled);

        private static readonly string[] ArticleOrSourceContextTerms =
        {
            "articulo", "artículo", "nota", "noticia", "periodico", "periódico", "reportaje", "prensa", "medio",
            "dice", "dicen", "segun", "según", "menciona", "mencionan", "habla", "hablan", "afirma", "atribuye", "ubica", "ubicado", "senala",
            "article", "report", "news", "newspaper", "paper", "says", "states", "according", "mentions", "claims", "places", "located"
        };

        private static readonly string[] CobaltContextTerms =
        {
            "hotel", "palomas", "contamin", "radiac", "edificio", "construccion", "materiales", "estructura",
            "articulo", "nota", "noticia", "periodico", "reportaje", "article", "report", "news", "building", "structure"
        };
        private static readonly FactRule[] Rules =
        {
            new FactRule { FactId = FactFDatePublication, Matcher = MatchesFDateNov102024 },
            new FactRule { FactId = FactF2Abandoned90s, Matcher = MatchesF2AbandonedNineties },
            new FactRule { FactId = FactF4Incident1983, Matcher = MatchesF4Incident1983 },
            new FactRule { FactId = FactF5Sold2024, Matcher = MatchesF5Sold2024 },
            new FactRule { FactId = FactOptionalTime, Matcher = (_, folded) => Time1317Regex.IsMatch(folded) },
            new FactRule { FactId = FactOptionalAuthor, Matcher = (padded, _) => padded.Contains(" blaire michel ") },
        };

        public static bool IsThresholdSatisfied(IEnumerable<string> factIds)
        {
            if (factIds == null) return false;
            bool f1 = false, f3 = false, fDate = false;
            foreach (string id in factIds)
            {
                if (id == FactF1HotelPronaf) f1 = true;
                else if (id == FactF3CobaltRumor) f3 = true;
                else if (id == FactFDatePublication) fDate = true;
            }
            return f1 && f3 && fDate;
        }

        public static ArticleVerificationResult EvaluatePlayerMessage(
            string playerMessage,
            IEnumerable<string> previouslyVerifiedFacts = null)
        {
            var accumulated = new HashSet<string>(StringComparer.Ordinal);
            if (previouslyVerifiedFacts != null)
            {
                foreach (string f in previouslyVerifiedFacts)
                {
                    if (!string.IsNullOrWhiteSpace(f)) accumulated.Add(f.Trim());
                }
            }

            var newlyMatched = new List<string>();
            if (!string.IsNullOrWhiteSpace(playerMessage))
            {
                string folded = FoldAccentsLower(playerMessage);
                string padded = BuildWordPaddedString(folded);

                EvaluateF1Components(padded, accumulated, newlyMatched);
                EvaluateF3Components(padded, accumulated, newlyMatched);

                for (int i = 0; i < Rules.Length; i++)
                {
                    FactRule rule = Rules[i];
                    if (accumulated.Contains(rule.FactId)) continue;
                    if (rule.Matcher(padded, folded))
                    {
                        accumulated.Add(rule.FactId);
                        newlyMatched.Add(rule.FactId);
                    }
                }
            }

            var sortedAcc = new List<string>(accumulated);
            sortedAcc.Sort(StringComparer.Ordinal);
            bool sufficient = IsThresholdSatisfied(sortedAcc);
            return new ArticleVerificationResult(newlyMatched, sortedAcc, sufficient);
        }

        private static void EvaluateF1Components(string padded, HashSet<string> accumulated, List<string> newlyMatched)
        {
            if (accumulated.Contains(FactF1HotelPronaf)) return;

            bool hasHotelName =
                padded.Contains(" hotel de las palomas ") ||
                (padded.Contains(" hotel ") && padded.Contains(" palomas ")) ||
                padded.Contains(" posada pompa ") ||
                (padded.Contains(" hotel abandonado ") && padded.Contains(" juarez "));
            bool hasPronaf = ContainsAnyTerm(padded, new[] { "pronaf" });
            bool hasSourceContext = ContainsAnyTerm(padded, ArticleOrSourceContextTerms);

            if (!accumulated.Contains(FactF1HotelReference) && hasHotelName &&
                (hasPronaf || hasSourceContext || accumulated.Contains(FactF1PronafAttribution)))
            {
                accumulated.Add(FactF1HotelReference);
                newlyMatched.Add(FactF1HotelReference);
            }

            if (!accumulated.Contains(FactF1PronafAttribution) && hasPronaf &&
                (hasHotelName || hasSourceContext || accumulated.Contains(FactF1HotelReference)))
            {
                accumulated.Add(FactF1PronafAttribution);
                newlyMatched.Add(FactF1PronafAttribution);
            }

            if (accumulated.Contains(FactF1HotelReference) && accumulated.Contains(FactF1PronafAttribution) &&
                accumulated.Add(FactF1HotelPronaf))
            {
                newlyMatched.Add(FactF1HotelPronaf);
            }
        }

        private static void EvaluateF3Components(string padded, HashSet<string> accumulated, List<string> newlyMatched)
        {
            if (accumulated.Contains(FactF3CobaltRumor)) return;

            bool hasCobalt = ContainsAnyTerm(padded, CobaltTerms);
            bool hasUnconfirmed = ContainsAnyTerm(padded, UnconfirmedFramingTerms);
            bool hasCobaltContext = ContainsAnyTerm(padded, CobaltContextTerms);
            bool hasSourceContext = ContainsAnyTerm(padded, ArticleOrSourceContextTerms);

            if (!accumulated.Contains(FactF3CobaltReference) && hasCobalt &&
                (hasUnconfirmed || hasCobaltContext || hasSourceContext || accumulated.Contains(FactF3UnconfirmedFraming)))
            {
                accumulated.Add(FactF3CobaltReference);
                newlyMatched.Add(FactF3CobaltReference);
            }

            if (!accumulated.Contains(FactF3UnconfirmedFraming) && hasUnconfirmed &&
                (hasCobalt || hasSourceContext || accumulated.Contains(FactF3CobaltReference)))
            {
                accumulated.Add(FactF3UnconfirmedFraming);
                newlyMatched.Add(FactF3UnconfirmedFraming);
            }

            if (accumulated.Contains(FactF3CobaltReference) && accumulated.Contains(FactF3UnconfirmedFraming) &&
                accumulated.Add(FactF3CobaltRumor))
            {
                newlyMatched.Add(FactF3CobaltRumor);
            }
        }

        private static bool MatchesFDateNov102024(string padded, string folded)
        {
            if (IsoDateRegex.IsMatch(folded)) return true;
            if (SpanishDayMonthYearRegex.IsMatch(folded)) return true;
            if (SpanishMonthDayYearRegex.IsMatch(folded)) return true;
            if (EnglishDayMonthYearRegex.IsMatch(folded)) return true;
            if (EnglishMonthDayYearRegex.IsMatch(folded)) return true;

            // Source Spanish format 10/11/2024 is accepted, provided the message does not explicitly talk about October
            if (SpanishSlashDateRegex.IsMatch(folded))
            {
                bool mentionsOctober = ContainsAnyTerm(padded, new[] { "octubre", "october", "oct" });
                if (!mentionsOctober) return true;
            }

            return false;
        }

        private static bool MatchesF2AbandonedNineties(string padded, string _)
        {
            return ContainsAnyTerm(padded, AbandonmentVerbTerms) &&
                   ContainsAnyTerm(padded, NinetiesTerms);
        }

        private static bool MatchesF4Incident1983(string padded, string _)
        {
            bool hasYear = ContainsAnyTerm(padded, new[] { "1983", "1984", "anos 80", "ochentas" });
            bool hasOriginDetail = ContainsAnyTerm(padded, new[]
            {
                "hospital", "isotopo", "isotope", "camion", "truck",
                "materiales de construccion", "construction materials", "varilla", "rebar",
                "radioterapia", "chatarra"
            });
            return hasYear && hasOriginDetail;
        }

        private static bool MatchesF5Sold2024(string padded, string _)
        {
            bool mentions2024 = padded.Contains(" 2024 ");
            bool mentionsSale = ContainsAnyTerm(padded, SaleTerms);
            bool mentionsSubject = ContainsAnyTerm(padded, new[] { "hotel", "palomas", "proyecto", "project", "edificio", "predio" });
            return mentions2024 && mentionsSale && mentionsSubject;
        }

        private static bool ContainsAnyTerm(string padded, string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (padded.Contains(" " + terms[i] + " ")) return true;
            }
            return false;
        }

        private static string FoldAccentsLower(string input)
        {
            string decomposed = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            for (int i = 0; i < decomposed.Length; i++)
            {
                char ch = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string BuildWordPaddedString(string foldedLower)
        {
            var sb = new StringBuilder(foldedLower.Length + 2);
            sb.Append(' ');
            bool lastWasSpace = true;
            for (int i = 0; i < foldedLower.Length; i++)
            {
                char c = foldedLower[i];
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                    lastWasSpace = false;
                }
                else if (!lastWasSpace)
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }
            }
            if (!lastWasSpace) sb.Append(' ');
            return sb.ToString();
        }
    }
}
