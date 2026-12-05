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
            if (options is null || pix == IntPtr.Zero)
                return pix;

            IntPtr current = pix;
            bool ownsCurrent = false;

            try
            {
                try
                {
                    if (options.Scale > 0f && Math.Abs(options.Scale - 1f) > 0.001f)
                    {
                        IntPtr scaled = NativeMethods.PixScale(current, options.Scale, options.Scale);
                        if (scaled == IntPtr.Zero)
                            throw new OcrException("Leptonica pixScale failed.");
                        Replace(ref current, ref ownsCurrent, scaled);
                    }

                    if (options.Deskew)
                    {
                        if (NativeMethods.PixFindSkew(current, out float angleDegrees, out float confidence) == 0
                            && confidence > 0.5f
                            && Math.Abs(angleDegrees) > 0.05f)
                        {
                            float radians = angleDegrees * (MathF.PI / 180f);
                            // L_ROTATE_AREA_MAP = 1, L_BRING_IN_WHITE = 1
                            IntPtr rotated = NativeMethods.PixRotate(current, -radians, type: 1, incolor: 1, width: 0, height: 0);
                            if (rotated != IntPtr.Zero)
                                Replace(ref current, ref ownsCurrent, rotated);
                        }
                    }

                    if (options.Binarize)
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
                            throw new OcrException("Leptonica pixOtsuAdaptiveThreshold failed.");

                        Replace(ref current, ref ownsCurrent, binary);
                    }
                }
                catch (EntryPointNotFoundException)
                {
                    // Preprocess symbols missing from the packaged Leptonica — return best-effort PIX.
                }

                if (!ownsCurrent)
                    return NativeMethods.PixClone(current);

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
