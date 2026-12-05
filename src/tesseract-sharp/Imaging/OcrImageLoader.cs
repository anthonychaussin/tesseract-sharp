using System.Buffers;
using SkiaSharp;
using tesseract_sharp.Interop;

namespace tesseract_sharp
{
    /// <summary>
    /// Loads images into Leptonica <c>PIX</c> pointers for Tesseract.
    /// </summary>
    /// <remarks>
    /// Decode order: Leptonica native readers first, then SkiaSharp codecs as fallback.
    /// ImageSharp is intentionally unsupported. Stream paths prefer <see cref="ArrayPool{T}"/> and avoid extra copies when possible.
    /// </remarks>
    public static class OcrImageLoader
    {
        /// <summary>
        /// Loads an image file into a Leptonica PIX handle.
        /// </summary>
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

        /// <summary>
        /// Loads image bytes from a stream into a Leptonica PIX handle.
        /// </summary>
        public static IntPtr LoadPixFromStream(Stream imageStream, OcrInputPolicy? policy = null)
        {
            ArgumentNullException.ThrowIfNull(imageStream);
            OcrInputPolicy resolved = policy ?? OcrInputPolicy.Default;

            if (imageStream is MemoryStream ms && ms.TryGetBuffer(out ArraySegment<byte> segment) && segment.Array is not null)
            {
                resolved.ValidateBytes(segment.Count);
                if (segment.Count == 0)
                    throw new OcrException("Image stream is empty.");

                return LoadPixFromBytes(segment.AsSpan(), resolved);
            }

            byte[] rented = ArrayPool<byte>.Shared.Rent(GetStreamReadHint(imageStream));
            try
            {
                int length = ReadStreamInto(imageStream, ref rented);
                resolved.ValidateBytes(length);
                if (length == 0)
                    throw new OcrException("Image stream is empty.");

                return LoadPixFromBytes(rented.AsSpan(0, length), resolved);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }

        private static IntPtr LoadPixFromBytes(ReadOnlySpan<byte> data, OcrInputPolicy policy)
        {
            IntPtr pix;
            unsafe
            {
                fixed (byte* p = data)
                {
                    pix = NativeMethods.PixReadMemPtr((IntPtr)p, (nuint)data.Length);
                }
            }

            if (pix != IntPtr.Zero)
            {
                ValidatePix(pix, policy);
                return pix;
            }

            using SKBitmap? bitmap = SKBitmap.Decode(data);
            if (bitmap is null)
                throw new OcrException("Failed to load the image via Leptonica/SkiaSharp.");

            policy.ValidatePixels(bitmap.Width, bitmap.Height);
            return EncodeBitmapToPix(bitmap);
        }

        private static IntPtr EncodeBitmapToPix(SKBitmap bitmap)
        {
            using SKImage image = SKImage.FromBitmap(bitmap);
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
            ReadOnlySpan<byte> span = data.AsSpan();
            IntPtr pix;
            unsafe
            {
                fixed (byte* p = span)
                {
                    pix = NativeMethods.PixReadMemPtr((IntPtr)p, (nuint)span.Length);
                }
            }

            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to convert SkiaSharp bitmap to Leptonica PIX.");
            return pix;
        }

        private static int GetStreamReadHint(Stream stream)
        {
            if (stream.CanSeek)
            {
                long remaining = stream.Length - stream.Position;
                if (remaining > 0 && remaining <= int.MaxValue)
                    return (int)remaining;
            }

            return 64 * 1024;
        }

        private static int ReadStreamInto(Stream input, ref byte[] buffer)
        {
            int offset = 0;
            while (true)
            {
                if (offset == buffer.Length)
                {
                    byte[] bigger = ArrayPool<byte>.Shared.Rent(buffer.Length * 2);
                    Buffer.BlockCopy(buffer, 0, bigger, 0, offset);
                    ArrayPool<byte>.Shared.Return(buffer);
                    buffer = bigger;
                }

                int read = input.Read(buffer, offset, buffer.Length - offset);
                if (read == 0)
                    return offset;
                offset += read;
            }
        }

        private static void ValidatePix(IntPtr pix, OcrInputPolicy policy)
        {
            _ = policy;
            _ = pix;
        }
    }
}
