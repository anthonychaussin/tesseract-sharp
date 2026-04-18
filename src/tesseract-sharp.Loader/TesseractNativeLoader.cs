using System.Reflection;
using System.Runtime.InteropServices;

namespace tesseract_sharp.Loader
{
    /// <summary>
    /// Registers a DllImport resolver to load bundled native Tesseract binaries.
    /// </summary>
    public static class TesseractNativeLoader
    {
        private static readonly object _sync = new();
        private static readonly HashSet<Assembly> _registeredAssemblies = new();

        /// <summary>
        /// Ensures the native library resolver is registered once per process.
        /// </summary>
        public static void EnsureLoaded()
        {
            EnsureLoaded(typeof(TesseractNativeLoader).Assembly);
        }

        /// <summary>
        /// Registers the native library resolver for the specified assembly.
        /// </summary>
        /// <param name="targetAssembly">Assembly that declares the DllImport calls.</param>
        public static void EnsureLoaded(Assembly targetAssembly)
        {
            ArgumentNullException.ThrowIfNull(targetAssembly);

            lock (_sync)
            {
                if (!_registeredAssemblies.Add(targetAssembly))
                    return;
            }

            NativeLibrary.SetDllImportResolver(targetAssembly, Resolve);
        }

        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (!string.Equals(libraryName, NativeLibraryNames.Tesseract, StringComparison.Ordinal)
                && !string.Equals(libraryName, NativeLibraryNames.Leptonica, StringComparison.Ordinal))
                return IntPtr.Zero;

            string baseDir = AppContext.BaseDirectory;
            string ridFolder = GetCurrentRidFolder();
            string nativeDir = Path.Combine(baseDir, "runtimes", ridFolder, "native");

            string fileName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? (libraryName == NativeLibraryNames.Leptonica ? "leptonica-1.87.0.dll" : "tesseract55.dll")
                : RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                    ? (libraryName == NativeLibraryNames.Leptonica ? "libleptonica.so" : "libtesseract.so")
                    : (libraryName == NativeLibraryNames.Leptonica ? "libleptonica.dylib" : "libtesseract.dylib");

            string candidate = Path.Combine(nativeDir, fileName);
            if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out IntPtr handle))
            {
                return handle;
            }

            if (NativeLibrary.TryLoad(fileName, out handle))
            {
                return handle;
            }

            throw new DllNotFoundException(
                $"Unable to load the native Tesseract library. Searched file: {candidate}");
        }

        private static string GetCurrentRidFolder()
        {
            Architecture architecture = RuntimeInformation.ProcessArchitecture;

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return architecture switch
                {
                    Architecture.X64 => "win-x64",
                    Architecture.Arm64 => "win-arm64",
                    _ => throw new PlatformNotSupportedException($"Unsupported Windows architecture: {architecture}.")
                };
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return architecture switch
                {
                    Architecture.X64 => "linux-x64",
                    Architecture.Arm64 => "linux-arm64",
                    _ => throw new PlatformNotSupportedException($"Unsupported Linux architecture: {architecture}.")
                };
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                return architecture switch
                {
                    Architecture.X64 => "osx-x64",
                    Architecture.Arm64 => "osx-arm64",
                    _ => throw new PlatformNotSupportedException($"Unsupported macOS architecture: {architecture}.")
                };
            }

            throw new PlatformNotSupportedException("Unsupported operating system.");
        }

        internal static string GetCurrentRidFolderForTesting()
        {
            return GetCurrentRidFolder();
        }
    }
}
