// Royal Candy — Arabic reshaper for Unity legacy UI Text.
// Unity's legacy Text component renders glyphs left-to-right with no Arabic
// shaping and no bidi: raw Arabic comes out disconnected and reversed.
// ArabicText.Fix() converts every Arabic letter to its correct presentation
// form (isolated / initial / medial / final, including the lam-alef
// ligature) and then reorders each word so legacy Text displays it
// right-to-left. Digit / Latin runs are kept intact and in the right order
// (e.g. "+100" stays "+100", "المستوى 3" displays as "3 المستوى").
// No diacritic-heavy text is used by the game; combining marks are passed
// through unchanged.
using System.Collections.Generic;
using System.Text;

namespace RoyalCandy
{
    public static class ArabicText
    {
        // char -> isolated, initial, medial, final presentation forms.
        private struct Forms
        {
            public char Isolated, Initial, Medial, Final;
            public Forms(int iso, int ini, int med, int fin)
            {
                Isolated = (char)iso; Initial = (char)ini;
                Medial = (char)med; Final = (char)fin;
            }
        }

        private static readonly Dictionary<char, Forms> _forms =
            new Dictionary<char, Forms>
        {
            { '\u0621', new Forms(0xFE80, 0xFE80, 0xFE80, 0xFE80) }, // ء
            { '\u0622', new Forms(0xFE81, 0xFE81, 0xFE81, 0xFE82) }, // آ
            { '\u0623', new Forms(0xFE83, 0xFE83, 0xFE83, 0xFE84) }, // أ
            { '\u0624', new Forms(0xFE85, 0xFE85, 0xFE85, 0xFE86) }, // ؤ
            { '\u0625', new Forms(0xFE87, 0xFE87, 0xFE87, 0xFE88) }, // إ
            { '\u0626', new Forms(0xFE89, 0xFE8B, 0xFE8C, 0xFE8A) }, // ئ
            { '\u0627', new Forms(0xFE8D, 0xFE8D, 0xFE8D, 0xFE8E) }, // ا
            { '\u0628', new Forms(0xFE8F, 0xFE91, 0xFE92, 0xFE90) }, // ب
            { '\u0629', new Forms(0xFE93, 0xFE93, 0xFE93, 0xFE94) }, // ة
            { '\u062A', new Forms(0xFE95, 0xFE97, 0xFE98, 0xFE96) }, // ت
            { '\u062B', new Forms(0xFE99, 0xFE9B, 0xFE9C, 0xFE9A) }, // ث
            { '\u062C', new Forms(0xFE9D, 0xFE9F, 0xFEA0, 0xFE9E) }, // ج
            { '\u062D', new Forms(0xFEA1, 0xFEA3, 0xFEA4, 0xFEA2) }, // ح
            { '\u062E', new Forms(0xFEA5, 0xFEA7, 0xFEA8, 0xFEA6) }, // خ
            { '\u062F', new Forms(0xFEA9, 0xFEA9, 0xFEA9, 0xFEAA) }, // د
            { '\u0630', new Forms(0xFEAB, 0xFEAB, 0xFEAB, 0xFEAC) }, // ذ
            { '\u0631', new Forms(0xFEAD, 0xFEAD, 0xFEAD, 0xFEAE) }, // ر
            { '\u0632', new Forms(0xFEAF, 0xFEAF, 0xFEAF, 0xFEB0) }, // ز
            { '\u0633', new Forms(0xFEB1, 0xFEB3, 0xFEB4, 0xFEB2) }, // س
            { '\u0634', new Forms(0xFEB5, 0xFEB7, 0xFEB8, 0xFEB6) }, // ش
            { '\u0635', new Forms(0xFEB9, 0xFEBB, 0xFEBC, 0xFEBA) }, // ص
            { '\u0636', new Forms(0xFEBD, 0xFEBF, 0xFEC0, 0xFEBE) }, // ض
            { '\u0637', new Forms(0xFEC1, 0xFEC3, 0xFEC4, 0xFEC2) }, // ط
            { '\u0638', new Forms(0xFEC5, 0xFEC7, 0xFEC8, 0xFEC6) }, // ظ
            { '\u0639', new Forms(0xFEC9, 0xFECB, 0xFECC, 0xFECA) }, // ع
            { '\u063A', new Forms(0xFECD, 0xFECF, 0xFED0, 0xFECE) }, // غ
            { '\u0641', new Forms(0xFED1, 0xFED3, 0xFED4, 0xFED2) }, // ف
            { '\u0642', new Forms(0xFED5, 0xFED7, 0xFED8, 0xFED6) }, // ق
            { '\u0643', new Forms(0xFED9, 0xFEDB, 0xFEDC, 0xFEDA) }, // ك
            { '\u0644', new Forms(0xFEDD, 0xFEDF, 0xFEE0, 0xFEDE) }, // ل
            { '\u0645', new Forms(0xFEE1, 0xFEE3, 0xFEE4, 0xFEE2) }, // م
            { '\u0646', new Forms(0xFEE5, 0xFEE7, 0xFEE8, 0xFEE6) }, // ن
            { '\u0647', new Forms(0xFEE9, 0xFEEB, 0xFEEC, 0xFEEA) }, // ه
            { '\u0648', new Forms(0xFEED, 0xFEED, 0xFEED, 0xFEEE) }, // و
            { '\u0649', new Forms(0xFEEF, 0xFEEF, 0xFEEF, 0xFEF0) }, // ى
            { '\u064A', new Forms(0xFEF1, 0xFEF3, 0xFEF4, 0xFEF2) }, // ي
        };

        // Letters that connect to the FOLLOWING letter (dual-joining).
        // All others (ا أ إ آ ؤ ء د ذ ر ز و ة ى) connect only to the previous one.
        private static bool JoinsForward(char c)
        {
            switch (c)
            {
                case '\u0626': case '\u0628': case '\u062A': case '\u062B':
                case '\u062C': case '\u062D': case '\u062E': case '\u0633':
                case '\u0634': case '\u0635': case '\u0636': case '\u0637':
                case '\u0638': case '\u0639': case '\u063A': case '\u0641':
                case '\u0642': case '\u0643': case '\u0644': case '\u0645':
                case '\u0646': case '\u0647': case '\u064A': case '\u0640':
                    return true;
                default:
                    return false;
            }
        }

        // Letters that connect to the PREVIOUS letter (all except ء).
        private static bool JoinsBackward(char c)
        {
            return IsArabicLetter(c) && c != '\u0621';
        }

        public static bool IsArabicLetter(char c)
        {
            return _forms.ContainsKey(c) || c == '\u0640'; // + tatweel
        }

        private static bool IsArabicChar(char c)
        {
            // Arabic letters, presentation forms, Arabic punctuation/diacritics.
            return (c >= '\u0600' && c <= '\u06FF') ||
                   (c >= '\uFE80' && c <= '\uFEFF');
        }

        private static bool IsRtlPunctuation(char c)
        {
            return c == '!' || c == '?' || c == '\u060C' || c == '\u061F' ||
                   c == '\u061B' || c == ':' || c == ';' || c == ',';
        }

        /// <summary>Shape + reorder logical Arabic text for legacy Unity Text.</summary>
        public static string Fix(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            bool anyArabic = false;
            foreach (char c in input)
                if (IsArabicLetter(c)) { anyArabic = true; break; }
            if (!anyArabic) return input;

            // 1) Shape: walk the logical string, emit presentation forms.
            var shaped = new List<char>();
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                // Lam + alef ligature: لا لأ لإ لآ.
                if (c == '\u0644' && i + 1 < input.Length)
                {
                    char next = input[i + 1];
                    int iso = 0, fin = 0;
                    if (next == '\u0627') { iso = 0xFEFB; fin = 0xFEFC; }
                    else if (next == '\u0623') { iso = 0xFEF7; fin = 0xFEF8; }
                    else if (next == '\u0625') { iso = 0xFEF9; fin = 0xFEFA; }
                    else if (next == '\u0622') { iso = 0xFEF5; fin = 0xFEF6; }
                    if (iso != 0)
                    {
                        bool prevJoins = i > 0 && JoinsForward(input[i - 1]) &&
                                         IsArabicLetter(input[i - 1]);
                        shaped.Add((char)(prevJoins ? fin : iso));
                        i++; // consume the alef
                        continue;
                    }
                }

                if (IsArabicLetter(c) && c != '\u0640')
                {
                    Forms f = _forms[c];
                    bool prevJoins = i > 0 && IsArabicLetter(input[i - 1]) &&
                                     JoinsForward(input[i - 1]);
                    bool nextJoins = i + 1 < input.Length &&
                                     IsArabicLetter(input[i + 1]) &&
                                     JoinsBackward(input[i + 1]) &&
                                     JoinsForward(c);
                    if (prevJoins && nextJoins) shaped.Add(f.Medial);
                    else if (prevJoins) shaped.Add(f.Final);
                    else if (nextJoins) shaped.Add(f.Initial);
                    else shaped.Add(f.Isolated);
                }
                else
                {
                    shaped.Add(c); // digits, Latin, spaces, punctuation, tatweel
                }
            }

            // 2) Reorder: reverse word order; inside each word, reverse the
            //    order of sub-runs and reverse the characters of Arabic runs.
            //    Latin/digit runs keep their internal order ("+100" stays "+100").
            var words = new List<string>();
            var word = new StringBuilder();
            foreach (char c in shaped)
            {
                if (c == ' ' || c == '\n' || c == '\t')
                {
                    if (word.Length > 0) { words.Add(word.ToString()); word.Length = 0; }
                    words.Add(c.ToString()); // keep separators as their own tokens
                }
                else word.Append(c);
            }
            if (word.Length > 0) words.Add(word.ToString());

            var outSb = new StringBuilder(input.Length + 8);
            for (int w = words.Count - 1; w >= 0; w--)
            {
                string token = words[w];
                if (token.Length == 1 && (token[0] == ' ' || token[0] == '\n' || token[0] == '\t'))
                {
                    outSb.Append(token);
                    continue;
                }
                outSb.Append(ReverseWord(token));
            }
            return outSb.ToString();
        }

        private static string ReverseWord(string word)
        {
            // Split into runs: Arabic-side runs vs everything else.
            var runs = new List<string>();
            var run = new StringBuilder();
            bool? runIsArabic = null;
            foreach (char c in word)
            {
                bool arabicSide = IsArabicChar(c) || IsRtlPunctuation(c);
                if (runIsArabic == null || runIsArabic.Value != arabicSide)
                {
                    if (run.Length > 0) runs.Add(run.ToString());
                    run.Length = 0;
                    runIsArabic = arabicSide;
                }
                run.Append(c);
            }
            if (run.Length > 0) runs.Add(run.ToString());

            var sb = new StringBuilder(word.Length);
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                string r = runs[i];
                bool arabicSide = r.Length > 0 &&
                    (IsArabicChar(r[0]) || IsRtlPunctuation(r[0]));
                if (arabicSide)
                {
                    for (int j = r.Length - 1; j >= 0; j--) sb.Append(r[j]);
                }
                else sb.Append(r); // digits / Latin keep their order
            }
            return sb.ToString();
        }
    }
}
