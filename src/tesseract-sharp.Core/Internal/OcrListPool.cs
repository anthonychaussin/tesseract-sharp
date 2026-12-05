using System.Collections.Concurrent;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Thread-safe pool of layout lists to cut Gen0 churn on hot OCR paths.
    /// </summary>
    /// <remarks>
    /// Only return lists that are no longer referenced by an <see cref="OcrResult"/>.
    /// Oversized lists (&gt; 4096 capacity) are discarded to avoid retaining large heaps.
    /// </remarks>
    internal static class OcrListPool
    {
        private const int MaxRetainedCapacity = 4096;
        private const int MaxPooledPerType = 64;

        private static readonly ConcurrentBag<List<OcrWord>> Words = new();
        private static readonly ConcurrentBag<List<OcrLine>> Lines = new();
        private static readonly ConcurrentBag<List<OcrParagraph>> Paragraphs = new();
        private static readonly ConcurrentBag<List<OcrBlock>> Blocks = new();
        private static int _wordsCount;
        private static int _linesCount;
        private static int _paragraphsCount;
        private static int _blocksCount;

        public static List<OcrWord> RentWords(int capacityHint = 128)
            => Rent(Words, ref _wordsCount, capacityHint);

        public static List<OcrLine> RentLines(int capacityHint = 32)
            => Rent(Lines, ref _linesCount, capacityHint);

        public static List<OcrParagraph> RentParagraphs(int capacityHint = 16)
            => Rent(Paragraphs, ref _paragraphsCount, capacityHint);

        public static List<OcrBlock> RentBlocks(int capacityHint = 8)
            => Rent(Blocks, ref _blocksCount, capacityHint);

        public static void ReturnWords(List<OcrWord>? list)
            => Return(Words, ref _wordsCount, list);

        public static void ReturnLines(List<OcrLine>? list)
            => Return(Lines, ref _linesCount, list);

        public static void ReturnParagraphs(List<OcrParagraph>? list)
            => Return(Paragraphs, ref _paragraphsCount, list);

        public static void ReturnBlocks(List<OcrBlock>? list)
            => Return(Blocks, ref _blocksCount, list);

        private static List<T> Rent<T>(ConcurrentBag<List<T>> bag, ref int count, int capacityHint)
        {
            if (bag.TryTake(out List<T>? list))
            {
                Interlocked.Decrement(ref count);
                list.Clear();
                if (list.Capacity < capacityHint)
                    list.Capacity = capacityHint;
                return list;
            }

            return new List<T>(capacityHint);
        }

        private static void Return<T>(ConcurrentBag<List<T>> bag, ref int count, List<T>? list)
        {
            if (list is null)
                return;

            if (list.Capacity > MaxRetainedCapacity)
                return;

            if (Volatile.Read(ref count) >= MaxPooledPerType)
                return;

            list.Clear();
            bag.Add(list);
            Interlocked.Increment(ref count);
        }
    }
}
