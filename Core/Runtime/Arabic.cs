using System.Collections.Generic;
using System.Text;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Arapça için harf birleştirme (Sunum Biçimleri-B) ve sağdan sola görsel sıra. uGUI OpenType şekillendirme
    /// yapmadığından metin burada biçimlenir; font (MF-Arabic) bu kod noktalarını taşır (Tools/fonts/make_arabic.py).
    /// </summary>
    public static class Arabic
    {
        // temel harf → (yalın, son, baş, orta); 0 = o biçim yok (sola bağlanmaz)
        private static readonly Dictionary<int, (int iso, int fin, int ini, int med)> Forms = new Dictionary<int, (int, int, int, int)>
        {
            [0x0621] = (0xFE80, 0, 0, 0),
            [0x0622] = (0xFE81, 0xFE82, 0, 0),
            [0x0623] = (0xFE83, 0xFE84, 0, 0),
            [0x0624] = (0xFE85, 0xFE86, 0, 0),
            [0x0625] = (0xFE87, 0xFE88, 0, 0),
            [0x0626] = (0xFE89, 0xFE8A, 0xFE8B, 0xFE8C),
            [0x0627] = (0xFE8D, 0xFE8E, 0, 0),
            [0x0628] = (0xFE8F, 0xFE90, 0xFE91, 0xFE92),
            [0x0629] = (0xFE93, 0xFE94, 0, 0),
            [0x062A] = (0xFE95, 0xFE96, 0xFE97, 0xFE98),
            [0x062B] = (0xFE99, 0xFE9A, 0xFE9B, 0xFE9C),
            [0x062C] = (0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0),
            [0x062D] = (0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4),
            [0x062E] = (0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8),
            [0x062F] = (0xFEA9, 0xFEAA, 0, 0),
            [0x0630] = (0xFEAB, 0xFEAC, 0, 0),
            [0x0631] = (0xFEAD, 0xFEAE, 0, 0),
            [0x0632] = (0xFEAF, 0xFEB0, 0, 0),
            [0x0633] = (0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4),
            [0x0634] = (0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8),
            [0x0635] = (0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC),
            [0x0636] = (0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0),
            [0x0637] = (0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4),
            [0x0638] = (0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8),
            [0x0639] = (0xFEC9, 0xFECA, 0xFECB, 0xFECC),
            [0x063A] = (0xFECD, 0xFECE, 0xFECF, 0xFED0),
            [0x0641] = (0xFED1, 0xFED2, 0xFED3, 0xFED4),
            [0x0642] = (0xFED5, 0xFED6, 0xFED7, 0xFED8),
            [0x0643] = (0xFED9, 0xFEDA, 0xFEDB, 0xFEDC),
            [0x0644] = (0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0),
            [0x0645] = (0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4),
            [0x0646] = (0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8),
            [0x0647] = (0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC),
            [0x0648] = (0xFEED, 0xFEEE, 0, 0),
            [0x0649] = (0xFEEF, 0xFEF0, 0, 0),
            [0x064A] = (0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4),
        };
        private static readonly Dictionary<int, (int iso, int fin)> LamAlef = new Dictionary<int, (int, int)>
        {
            [0x0622] = (0xFEF5, 0xFEF6),
            [0x0623] = (0xFEF7, 0xFEF8),
            [0x0625] = (0xFEF9, 0xFEFA),
            [0x0627] = (0xFEFB, 0xFEFC),
        };

        public static bool IsArabic(char c) => c >= 0x0600 && c <= 0x06FF || c >= 0xFB50 && c <= 0xFDFF || c >= 0xFE70 && c <= 0xFEFF;
        private static bool IsMark(char c) => c >= 0x064B && c <= 0x065F || c == 0x0670;
        private static bool JoinsNext(int c) => Forms.TryGetValue(c, out var f) && f.ini != 0;

        /// <summary>Komşu (işaretleri atlayarak) harf; yoksa -1.</summary>
        private static int Neighbor(string s, int i, int step)
        {
            for (int j = i + step; j >= 0 && j < s.Length; j += step) if (!IsMark(s[j])) return s[j];
            return -1;
        }

        /// <summary>Mantıksal sıradaki metni sunum biçimlerine çevirir (sıra değişmez).</summary>
        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (!Forms.TryGetValue(ch, out var f)) { sb.Append(ch); continue; }
                int prev = Neighbor(s, i, -1), next = Neighbor(s, i, +1);
                bool jp = prev >= 0 && JoinsNext(prev);
                if (ch == 0x0644 && next >= 0 && LamAlef.TryGetValue(next, out var la))
                {
                    sb.Append((char)(jp ? la.fin : la.iso));
                    int j = i + 1; while (j < s.Length && IsMark(s[j])) sb.Append(s[j++]);
                    i = j;   // elif atlandı
                    continue;
                }
                bool jn = next >= 0 && Forms.ContainsKey(next) && f.ini != 0;
                int o = jp && jn && f.med != 0 ? f.med : jp && f.fin != 0 ? f.fin : jn ? f.ini : f.iso;
                sb.Append((char)o);
            }
            return sb.ToString();
        }

        private static bool IsLtr(char c) => c < 0x0590 && char.IsLetterOrDigit(c) || c == '×';
        private static bool Joiner(char c) => c == '.' || c == ',' || c == ':' || c == '/' || c == '%' || c == '+' || c == '-' || c == '–' || c == ' ';

        /// <summary>Tek satırı görsel sıraya çevirir: tümü ters, ama Latin/rakam koşuları ("3 / 6", "×2") kendi yönünde kalır.</summary>
        public static string Visual(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            var runs = new List<string>();
            int i = 0;
            while (i < line.Length)
            {
                if (IsLtr(line[i]))
                {
                    int j = i + 1;
                    while (j < line.Length)
                    {
                        if (IsLtr(line[j])) { j++; continue; }
                        int k = j; while (k < line.Length && Joiner(line[k])) k++;
                        if (k > j && k < line.Length && IsLtr(line[k])) { j = k; continue; }
                        break;
                    }
                    runs.Add(line.Substring(i, j - i)); i = j;
                }
                else { runs.Add(Mirror(line[i]).ToString()); i++; }
            }
            runs.Reverse();
            return string.Concat(runs);
        }

        private static char Mirror(char c) => c == '(' ? ')' : c == ')' ? '(' : c == '[' ? ']' : c == ']' ? '[' : c == '«' ? '»' : c == '»' ? '«' : c;
    }
}
