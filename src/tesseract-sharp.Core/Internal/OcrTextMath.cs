using System.Runtime.CompilerServices;
using System.Text;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Allocation-conscious helpers for OCR hot paths (avoid LINQ on layout lists).
    /// </summary>
    internal static class OcrTextMath
    {
        [ThreadStatic]
        private static StringBuilder? t_joinBuilder;

        /// <summary>
        /// Joins word texts with a single space using a thread-static <see cref="StringBuilder"/>.
        /// </summary>
        public static string JoinWords(IReadOnlyList<OcrWord> words)
        {
            int count = words.Count;
            if (count == 0)
                return string.Empty;
            if (count == 1)
                return words[0].Text;

            int capacity = 0;
            for (int i = 0; i < count; i++)
                capacity += words[i].Text.Length + 1;

            StringBuilder sb = RentBuilder(capacity);
            sb.Append(words[0].Text);
            for (int i = 1; i < count; i++)
            {
                sb.Append(' ');
                sb.Append(words[i].Text);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Joins word texts from a span without copying to a list.
        /// </summary>
        public static string JoinWords(ReadOnlySpan<OcrWord> words)
        {
            if (words.Length == 0)
                return string.Empty;
            if (words.Length == 1)
                return words[0].Text;

            int capacity = 0;
            for (int i = 0; i < words.Length; i++)
                capacity += words[i].Text.Length + 1;

            StringBuilder sb = RentBuilder(capacity);
            sb.Append(words[0].Text);
            for (int i = 1; i < words.Length; i++)
            {
                sb.Append(' ');
                sb.Append(words[i].Text);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Mean word confidence without LINQ.
        /// </summary>
        public static float MeanConfidence(IReadOnlyList<OcrWord> words)
        {
            int count = words.Count;
            if (count == 0)
                return 0f;

            double sum = 0;
            for (int i = 0; i < count; i++)
                sum += words[i].Confidence;
            return (float)(sum / count);
        }

        /// <summary>
        /// Trims ASCII whitespace without allocating when already trimmed.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string TrimAscii(string value)
        {
            if (value.Length == 0)
                return value;

            int start = 0;
            int end = value.Length - 1;
            while (start <= end && char.IsWhiteSpace(value[start]))
                start++;
            while (end >= start && char.IsWhiteSpace(value[end]))
                end--;

            if (start == 0 && end == value.Length - 1)
                return value;
            if (start > end)
                return string.Empty;
            return value[start..(end + 1)];
        }

        private static StringBuilder RentBuilder(int capacity)
        {
            StringBuilder sb = t_joinBuilder ??= new StringBuilder(256);
            if (sb.Capacity < capacity)
                sb.Capacity = capacity;
            sb.Clear();
            return sb;
        }
    }
}
