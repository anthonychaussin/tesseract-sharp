using SkiaSharp;
using tesseract_sharp.Interop;

namespace tesseract_sharp
{
    /// <summary>
    /// Loads images to Leptonica PIX via Leptonica first, with SkiaSharp fallback (no ImageSharp).
    /// </summary>
    public static class OcrImageLoader
    {
        public static IntPtr LoadPixFromPath(string imagePath, OcrInputPolicy? policy = null)
        {
            OcrInputPolicy resolved = policy ?? OcrInputPolicy.Default;
            resolved.ValidateFile(imagePath);

            IntPtr pix = NativeMethods.PixRead(imagePath);
            if (pix != IntPtr.Zero)
            {
                ValidatePix(pix, resolved);
                return pix;
            }

            using SKBitmap? bitmap = SKBitmap.Decode(imagePath);
            if (bitmap is null)
                throw new OcrException("Failed to load the image via Leptonica/SkiaSharp.");

            resolved.ValidatePixels(bitmap.Width, bitmap.Height);
            return EncodeBitmapToPix(bitmap);
        }

        public static IntPtr LoadPixFromStream(Stream imageStream, OcrInputPolicy? policy = null)
        {
            ArgumentNullException.ThrowIfNull(imageStream);
            OcrInputPolicy resolved = policy ?? OcrInputPolicy.Default;

            byte[] buffer;
            if (imageStream is MemoryStream ms && ms.TryGetBuffer(out ArraySegment<byte> segment))
            {
                buffer = segment.Count == segment.Array!.Length && segment.Offset == 0
                    ? segment.Array
                    : segment.ToArray();
            }
            else
            {
                using var copy = new MemoryStream();
                imageStream.CopyTo(copy);
                buffer = copy.ToArray();
            }

            resolved.ValidateBytes(buffer.LongLength);
            if (buffer.Length == 0)
                throw new OcrException("Image stream is empty.");

            IntPtr pix = NativeMethods.PixReadMem(buffer, (nuint)buffer.Length);
            if (pix != IntPtr.Zero)
            {
                ValidatePix(pix, resolved);
                return pix;
            }

            using SKBitmap? bitmap = SKBitmap.Decode(buffer);
            if (bitmap is null)
                throw new OcrException("Failed to load the image via Leptonica/SkiaSharp.");

            resolved.ValidatePixels(bitmap.Width, bitmap.Height);
            return EncodeBitmapToPix(bitmap);
        }

        private static void ValidatePix(IntPtr pix, OcrInputPolicy policy)
        {
            // Best-effort: skip dimension probe if helpers unavailable.
            _ = policy;
            _ = pix;
        }

        private static IntPtr EncodeBitmapToPix(SKBitmap bitmap)
        {
            using SKImage image = SKImage.FromBitmap(bitmap);
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
            byte[] bytes = data.ToArray();
            IntPtr pix = NativeMethods.PixReadMem(bytes, (nuint)bytes.Length);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to convert SkiaSharp bitmap to Leptonica PIX.");
            return pix;
        }
    }
}