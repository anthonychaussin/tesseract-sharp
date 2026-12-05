using System.Runtime.InteropServices;

namespace tesseract_sharp.Interop
{
    /// <summary>
    /// P/Invoke bindings for Tesseract and Leptonica.
    /// </summary>
    public static partial class NativeMethods
    {
        /// <summary>
        /// Returns the native Tesseract version string pointer.
        /// </summary>
        /// <returns>A pointer to a UTF-8 string.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessVersion")]
        public static partial IntPtr TessVersion();

        /// <summary>
        /// Creates a new native TessBaseAPI instance.
        /// </summary>
        /// <returns>A handle to the native API instance.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPICreate")]
        public static partial IntPtr TessBaseApiCreate();

        /// <summary>
        /// Destroys a native TessBaseAPI instance.
        /// </summary>
        /// <param name="handle">API handle.</param>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIDelete")]
        public static partial void TessBaseApiDelete(IntPtr handle);

        /// <summary>
        /// Initializes a native TessBaseAPI instance.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <param name="dataPath">Path to tessdata.</param>
        /// <param name="language">Language code.</param>
        /// <returns>Zero on success; non-zero on failure.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIInit3", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int TessBaseApiInit3(IntPtr handle, string dataPath, string language);

        /// <summary>
        /// Initializes a native TessBaseAPI instance with an explicit engine mode.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <param name="dataPath">Path to tessdata.</param>
        /// <param name="language">Language code.</param>
        /// <param name="engineMode">Engine mode selection.</param>
        /// <returns>Zero on success; non-zero on failure.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIInit2", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int TessBaseApiInit2(IntPtr handle, string dataPath, string language, int engineMode);

        /// <summary>
        /// Sets the page segmentation mode.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <param name="mode">Page segmentation mode.</param>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPISetPageSegMode")]
        public static partial void TessBaseApiSetPageSegMode(IntPtr handle, int mode);

        /// <summary>
        /// Sets a Tesseract configuration variable.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <param name="name">Variable name.</param>
        /// <param name="value">Variable value.</param>
        /// <returns><see langword="true"/> when the variable was accepted.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPISetVariable", StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessBaseApiSetVariable(IntPtr handle, string name, string value);

        /// <summary>
        /// Sets the image for recognition.
        /// </summary>
        /// <param name="apiHandle">API handle.</param>
        /// <param name="pixHandle">Leptonica PIX handle.</param>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPISetImage2")]
        public static partial void TessBaseApiSetImage2(IntPtr apiHandle, IntPtr pixHandle);

        /// <summary>
        /// Restricts recognition to a sub-rectangle of the current image.
        /// Call after <see cref="TessBaseApiSetImage2"/>.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPISetRectangle")]
        public static partial void TessBaseApiSetRectangle(IntPtr handle, int left, int top, int width, int height);

        /// <summary>
        /// Runs recognition on the current image.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <param name="monitor">Optional progress monitor; pass <see cref="IntPtr.Zero"/> when unused.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIRecognize")]
        public static partial int TessBaseApiRecognize(IntPtr handle, IntPtr monitor);

        /// <summary>
        /// Clears recognition results and the adaptive classifier for the current page.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIClear")]
        public static partial void TessBaseApiClear(IntPtr handle);

        /// <summary>
        /// Clears the adaptive classifier only.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIClearAdaptiveClassifier")]
        public static partial void TessBaseApiClearAdaptiveClassifier(IntPtr handle);

        /// <summary>
        /// Returns the tessdata path used by the initialized API (do not free).
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetDatapath")]
        public static partial IntPtr TessBaseApiGetDatapath(IntPtr handle);

        /// <summary>
        /// Retrieves recognized UTF-8 text.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <returns>A pointer to a UTF-8 string.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetUTF8Text")]
        public static partial IntPtr TessBaseApiGetUtf8Text(IntPtr handle);

        /// <summary>
        /// Retrieves recognized text as hOCR markup.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <param name="pageNumber">Zero-based page number written into the hOCR.</param>
        /// <returns>A pointer to a UTF-8 string.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetHOCRText")]
        public static partial IntPtr TessBaseApiGetHocrText(IntPtr handle, int pageNumber);

        /// <summary>
        /// Retrieves ALTO XML for the recognized page.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetAltoText")]
        public static partial IntPtr TessBaseApiGetAltoText(IntPtr handle, int pageNumber);

        /// <summary>
        /// Retrieves PAGE XML for the recognized page.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetPAGEText")]
        public static partial IntPtr TessBaseApiGetPageText(IntPtr handle, int pageNumber);

        /// <summary>
        /// Retrieves TSV text for the recognized page.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetTSVText")]
        public static partial IntPtr TessBaseApiGetTsvText(IntPtr handle, int pageNumber);

        /// <summary>
        /// Retrieves BOX text for the recognized page.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetBoxText")]
        public static partial IntPtr TessBaseApiGetBoxText(IntPtr handle, int pageNumber);

        /// <summary>
        /// Retrieves LSTM BOX text for the recognized page.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetLSTMBoxText")]
        public static partial IntPtr TessBaseApiGetLstmBoxText(IntPtr handle, int pageNumber);

        /// <summary>
        /// Detects orientation and script for the current image.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIDetectOrientationScript")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessBaseApiDetectOrientationScript(
            IntPtr handle,
            out int orientDeg,
            out float orientConf,
            out IntPtr scriptName,
            out float scriptConf);

        /// <summary>
        /// Creates a recognition progress / cancel monitor.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessMonitorCreate")]
        public static partial IntPtr TessMonitorCreate();

        /// <summary>
        /// Deletes a recognition monitor.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessMonitorDelete")]
        public static partial void TessMonitorDelete(IntPtr monitor);

        /// <summary>
        /// Sets the cancel callback on a monitor.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessMonitorSetCancelFunc")]
        public static partial void TessMonitorSetCancelFunc(IntPtr monitor, TessCancelFunc cancelFunc);

        /// <summary>
        /// Sets the user pointer passed to the cancel callback.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessMonitorSetCancelThis")]
        public static partial void TessMonitorSetCancelThis(IntPtr monitor, IntPtr cancelThis);

        /// <summary>
        /// Sets the progress callback on a monitor.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessMonitorSetProgressFunc")]
        public static partial void TessMonitorSetProgressFunc(IntPtr monitor, TessProgressFunc progressFunc);

        /// <summary>
        /// Returns the current progress percentage from a monitor.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessMonitorGetProgress")]
        public static partial int TessMonitorGetProgress(IntPtr monitor);

        /// <summary>
        /// Cancel callback signature used by <see cref="TessMonitorSetCancelFunc"/>.
        /// Return <see langword="true"/> to abort recognition.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public delegate bool TessCancelFunc(IntPtr cancelThis, int words);

        /// <summary>
        /// Progress callback signature used by <see cref="TessMonitorSetProgressFunc"/>.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public delegate bool TessProgressFunc(IntPtr monitor, int left, int right, int top, int bottom);

        /// <summary>
        /// Frees a UTF-8 text buffer returned by Tesseract.
        /// </summary>
        /// <param name="textPtr">Pointer to the text buffer.</param>
        [LibraryImport("tesseract55", EntryPoint = "TessDeleteText")]
        public static partial void TessDeleteText(IntPtr textPtr);

        /// <summary>
        /// Creates a searchable-PDF result renderer.
        /// </summary>
        /// <param name="outputBase">Output path without the <c>.pdf</c> extension.</param>
        /// <param name="dataDir">Tessdata directory (fonts / PDF resources).</param>
        /// <param name="textOnly"><see langword="true"/> for text-only PDF.</param>
        [LibraryImport("tesseract55", EntryPoint = "TessPDFRendererCreate", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr TessPdfRendererCreate(string outputBase, string dataDir, [MarshalAs(UnmanagedType.Bool)] bool textOnly);

        /// <summary>
        /// Creates an ALTO XML result renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessAltoRendererCreate", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr TessAltoRendererCreate(string outputBase);

        /// <summary>
        /// Creates a PAGE XML result renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessPAGERendererCreate", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr TessPageRendererCreate(string outputBase);

        /// <summary>
        /// Destroys a result renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessDeleteResultRenderer")]
        public static partial void TessDeleteResultRenderer(IntPtr renderer);

        /// <summary>
        /// Begins a multi-page document on the renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultRendererBeginDocument", StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessResultRendererBeginDocument(IntPtr renderer, string title);

        /// <summary>
        /// Adds the current API recognition result to the renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultRendererAddImage")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessResultRendererAddImage(IntPtr renderer, IntPtr apiHandle);

        /// <summary>
        /// Ends the renderer document.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultRendererEndDocument")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessResultRendererEndDocument(IntPtr renderer);

        /// <summary>
        /// Processes one or more image files through a result renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIProcessPages", StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessBaseApiProcessPages(
            IntPtr handle,
            string fileName,
            string? retryConfig,
            int timeoutMillisec,
            IntPtr renderer);

        /// <summary>
        /// Processes a single PIX through a result renderer.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIProcessPage", StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessBaseApiProcessPage(
            IntPtr handle,
            IntPtr pix,
            int pageIndex,
            string? fileName,
            string? retryConfig,
            int timeoutMillisec,
            IntPtr renderer);

        /// <summary>
        /// Returns the mean confidence for the last recognition.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <returns>Mean confidence (0-100).</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIMeanTextConf")]
        public static partial int TessBaseApiMeanTextConf(IntPtr handle);

        /// <summary>
        /// Returns an iterator over the last recognition result.
        /// </summary>
        /// <param name="handle">API handle.</param>
        /// <returns>Result iterator handle, or zero when unavailable.</returns>
        [LibraryImport("tesseract55", EntryPoint = "TessBaseAPIGetIterator")]
        public static partial IntPtr TessBaseApiGetIterator(IntPtr handle);

        /// <summary>
        /// Deletes a result iterator.
        /// </summary>
        /// <param name="handle">Result iterator handle.</param>
        [LibraryImport("tesseract55", EntryPoint = "TessResultIteratorDelete")]
        public static partial void TessResultIteratorDelete(IntPtr handle);

        /// <summary>
        /// Advances a result iterator to the next element at the given level.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultIteratorNext")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessResultIteratorNext(IntPtr handle, int level);

        /// <summary>
        /// Returns UTF-8 text for the current iterator element.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultIteratorGetUTF8Text")]
        public static partial IntPtr TessResultIteratorGetUtf8Text(IntPtr handle, int level);

        /// <summary>
        /// Returns confidence for the current iterator element.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultIteratorConfidence")]
        public static partial float TessResultIteratorConfidence(IntPtr handle, int level);

        /// <summary>
        /// Returns the page iterator view of a result iterator.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultIteratorGetPageIterator")]
        public static partial IntPtr TessResultIteratorGetPageIterator(IntPtr handle);

        /// <summary>
        /// Returns the bounding box for the current page iterator element.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessPageIteratorBoundingBox")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessPageIteratorBoundingBox(
            IntPtr handle,
            int level,
            out int left,
            out int top,
            out int right,
            out int bottom);

        /// <summary>
        /// Returns font attribute estimates for the current word.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessResultIteratorWordFontAttributes")]
        public static partial IntPtr TessResultIteratorWordFontAttributes(
            IntPtr handle,
            out int isBold,
            out int isItalic,
            out int isUnderlined,
            out int isMonospace,
            out int isSerif,
            out int isSmallCaps,
            out int pointSize,
            out int fontId);

        /// <summary>
        /// Loads an image file via Leptonica.
        /// </summary>
        /// <param name="fileName">Path to the image file.</param>
        /// <returns>A PIX handle.</returns>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixRead", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr PixRead(string fileName);

        /// <summary>
        /// Loads an image from memory via Leptonica.
        /// </summary>
        /// <param name="data">Image bytes.</param>
        /// <param name="size">Number of bytes in the image.</param>
        /// <returns>A PIX handle.</returns>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixReadMem")]
        public static partial IntPtr PixReadMem(byte[] data, nuint size);

        /// <summary>
        /// Loads page <paramref name="pageIndex"/> of a multipage TIFF.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixReadTiff", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr PixReadTiff(string fileName, int pageIndex);

        /// <summary>
        /// Loads all pages of a multipage TIFF into a PIXA.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixReadMultipageTiff", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr PixReadMultipageTiff(string fileName);

        /// <summary>
        /// Returns the number of PIX in a PIXA.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixaGetCount")]
        public static partial int PixaGetCount(IntPtr pixa);

        /// <summary>
        /// Returns a PIX from a PIXA (owned by the PIXA unless copied).
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixaGetPix")]
        public static partial IntPtr PixaGetPix(IntPtr pixa, int index, int accessFlag);

        /// <summary>
        /// Destroys a PIXA handle.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixaDestroy")]
        public static partial void PixaDestroy(ref IntPtr pixa);

        /// <summary>
        /// Estimates page skew angle.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixFindSkew")]
        public static partial int PixFindSkew(IntPtr pix, out float angle, out float confidence);

        /// <summary>
        /// Rotates a PIX by <paramref name="angle"/> radians.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixRotate")]
        public static partial IntPtr PixRotate(IntPtr pix, float angle, int type, int incolor, int width, int height);

        /// <summary>
        /// Adaptive Otsu thresholding. Returns 0 on success.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixOtsuAdaptiveThreshold")]
        public static partial int PixOtsuAdaptiveThreshold(
            IntPtr pixs,
            int sx,
            int sy,
            int smoothx,
            int smoothy,
            float scorefract,
            out IntPtr pixth,
            out IntPtr pixd);

        /// <summary>
        /// Scales a PIX uniformly or anisotropically.
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixScale")]
        public static partial IntPtr PixScale(IntPtr pix, float scalex, float scaley);

        /// <summary>
        /// Clones a PIX (increments refcount).
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixClone")]
        public static partial IntPtr PixClone(IntPtr pix);

        /// <summary>
        /// Returns the bit depth of a PIX (1, 2, 4, 8, 16, 32).
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixGetDepth")]
        public static partial int PixGetDepth(IntPtr pix);

        /// <summary>
        /// Converts a PIX to 8 bpp grayscale (cmapflag: 0 = no colormap).
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixConvertTo8")]
        public static partial IntPtr PixConvertTo8(IntPtr pixs, int cmapflag);

        /// <summary>
        /// Converts a PIX to 1 bpp using a fixed threshold (0-255).
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixConvertTo1")]
        public static partial IntPtr PixConvertTo1(IntPtr pixs, int threshold);

        /// <summary>
        /// Destroys a Leptonica PIX handle.
        /// </summary>
        /// <param name="pix">PIX handle.</param>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixDestroy")]
        public static partial void PixDestroy(ref IntPtr pix);

        /// <summary>
        /// PIXA access flag: return a clone.
        /// </summary>
        public const int L_CLONE = 2;

        /// <summary>
        /// Returns whether the page iterator is at the beginning of the given layout level.
        /// </summary>
        [LibraryImport("tesseract55", EntryPoint = "TessPageIteratorIsAtBeginningOf")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool TessPageIteratorIsAtBeginningOf(IntPtr handle, int level);

        /// <summary>
        /// Reads an image from a pinned UTF-8 memory buffer (Leptonica <c>pixReadMem</c>).
        /// </summary>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixReadMem")]
        public static partial IntPtr PixReadMemPtr(IntPtr data, nuint size);

        /// <summary>
        /// Converts a UTF-8 null-terminated string pointer to a managed string without an intermediate byte[].
        /// </summary>
        /// <param name="ptr">Pointer to UTF-8 string.</param>
        /// <returns>The managed string.</returns>
        public static string PtrToUtf8String(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
                return string.Empty;

            // Runtime-optimized path (no manual length scan + byte[] alloc).
            return Marshal.PtrToStringUTF8(ptr) ?? string.Empty;
        }
    }
}
