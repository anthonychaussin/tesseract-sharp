using System.Runtime.InteropServices;
using System.Text;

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
        /// Destroys a Leptonica PIX handle.
        /// </summary>
        /// <param name="pix">PIX handle.</param>
        [LibraryImport("leptonica-1.87.0", EntryPoint = "pixDestroy")]
        public static partial void PixDestroy(ref IntPtr pix);

        /// <summary>
        /// Converts a UTF-8 null-terminated string pointer to a managed string.
        /// </summary>
        /// <param name="ptr">Pointer to UTF-8 string.</param>
        /// <returns>The managed string.</returns>
        public static string PtrToUtf8String(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
                return string.Empty;

            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0)
                len++;

            byte[] buffer = new byte[len];
            Marshal.Copy(ptr, buffer, 0, len);
            return Encoding.UTF8.GetString(buffer);
        }
    }
}
