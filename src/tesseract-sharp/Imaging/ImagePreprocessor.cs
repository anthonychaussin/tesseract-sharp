using tesseract_sharp.Interop;

namespace tesseract_sharp
{
    /// <summary>
    /// Applies optional Leptonica preprocessing to a PIX handle.
    /// </summary>
    internal static class ImagePreprocessor
    {
        public static IntPtr Apply(IntPtr pix, OcrPreprocessOptions? options)
        {
            if (options is null || pix == IntPtr.Zero || !options.HasWork)
                return pix;

            IntPtr current = pix;
            bool ownsCurrent = false;

            try
            {
                try
                {
                    // Scale once up-front so deskew/binarize operate on the final resolution.
                    if (options.Scale > 0f && Math.Abs(options.Scale - 1f) > 0.001f)
                    {
                        IntPtr scaled = NativeMethods.PixScale(current, options.Scale, options.Scale);
                        if (scaled == IntPtr.Zero)
                        {
                            if (!options.Adaptive)
                                throw new OcrException("Leptonica pixScale failed.");
                        }
                        else
                        {
                            Replace(ref current, ref ownsCurrent, scaled);
                        }
                    }

                    // Deskew/binarize need grayscale (and skew needs 1 bpp). Convert color/RGBA first.
                    if ((options.Deskew || options.Binarize) && !TryEnsureGray8(ref current, ref ownsCurrent))
                    {
                        if (!options.Adaptive)
                            throw new OcrException("Leptonica pixConvertTo8 failed.");
                    }

                    if (options.Deskew)
                        TryDeskew(ref current, ref ownsCurrent, options.Adaptive);

                    if (options.Binarize && ShouldBinarize(current, options.Adaptive))
                        TryBinarize(ref current, ref ownsCurrent, options.Adaptive);
                }
                catch (EntryPointNotFoundException)
                {
                    // Preprocess symbols missing from the packaged Leptonica — return best-effort PIX.
                }

                if (!ownsCurrent)
                    return pix;

                ownsCurrent = false;
                return current;
            }
            finally
            {
                if (ownsCurrent && current != IntPtr.Zero && current != pix)
                {
                    IntPtr tmp = current;
                    NativeMethods.PixDestroy(ref tmp);
                }
            }
        }

        private static bool TryEnsureGray8(ref IntPtr current, ref bool ownsCurrent)
        {
            int depth;
            try
            {
                depth = NativeMethods.PixGetDepth(current);
            }
            catch (EntryPointNotFoundException)
            {
                return true;
            }

            if (depth == 8)
                return true;

            IntPtr gray = NativeMethods.PixConvertTo8(current, cmapflag: 0);
            if (gray == IntPtr.Zero)
                return false;

            Replace(ref current, ref ownsCurrent, gray);
            return true;
        }

        private static void TryDeskew(ref IntPtr current, ref bool ownsCurrent, bool adaptive)
        {
            // pixFindSkew requires 1 bpp — estimate on a temporary binary, rotate the gray/color PIX.
            IntPtr binaryForSkew = NativeMethods.PixConvertTo1(current, threshold: 128);
            try
            {
                IntPtr skewSource = binaryForSkew != IntPtr.Zero ? binaryForSkew : current;
                if (NativeMethods.PixFindSkew(skewSource, out float angleDegrees, out float confidence) != 0
                    || confidence <= 0.5f
                    || Math.Abs(angleDegrees) <= 0.05f)
                {
                    return;
                }

                float radians = angleDegrees * (MathF.PI / 180f);
                // L_ROTATE_AREA_MAP = 1, L_BRING_IN_WHITE = 1
                IntPtr rotated = NativeMethods.PixRotate(current, -radians, type: 1, incolor: 1, width: 0, height: 0);
                if (rotated == IntPtr.Zero)
                {
                    if (!adaptive)
                        throw new OcrException("Leptonica pixRotate failed.");
                    return;
                }

                Replace(ref current, ref ownsCurrent, rotated);
            }
            finally
            {
                if (binaryForSkew != IntPtr.Zero)
                {
                    IntPtr tmp = binaryForSkew;
                    NativeMethods.PixDestroy(ref tmp);
                }
            }
        }

        private static void TryBinarize(ref IntPtr current, ref bool ownsCurrent, bool adaptive)
        {
            int status = NativeMethods.PixOtsuAdaptiveThreshold(
                current,
                sx: 200,
                sy: 200,
                smoothx: 0,
                smoothy: 0,
                scorefract: 0.1f,
                out IntPtr threshold,
                out IntPtr binary);

            if (threshold != IntPtr.Zero)
            {
                IntPtr th = threshold;
                NativeMethods.PixDestroy(ref th);
            }

            if (status != 0 || binary == IntPtr.Zero)
            {
                if (!adaptive)
                    throw new OcrException("Leptonica pixOtsuAdaptiveThreshold failed.");
                return;
            }

            Replace(ref current, ref ownsCurrent, binary);
        }

        private static bool ShouldBinarize(IntPtr pix, bool adaptive)
        {
            if (!adaptive)
                return true;

            try
            {
                // Already binary — Otsu would only destroy information.
                return NativeMethods.PixGetDepth(pix) > 1;
            }
            catch (EntryPointNotFoundException)
            {
                return true;
            }
        }

        private static void Replace(ref IntPtr current, ref bool ownsCurrent, IntPtr next)
        {
            if (ownsCurrent && current != IntPtr.Zero)
            {
                IntPtr old = current;
                NativeMethods.PixDestroy(ref old);
            }

            current = next;
            ownsCurrent = true;
        }
    }
}
