using System.Runtime.InteropServices;
using tesseract_sharp.Interop;

namespace tesseract_sharp
{
    /// <summary>
    /// Bridges CancellationToken / IProgress to a native TessMonitor.
    /// </summary>
    internal sealed class RecognitionMonitor : IDisposable
    {
        private readonly CancellationToken _cancellationToken;
        private readonly IProgress<OcrProgress>? _progress;
        private readonly int _page;
        private readonly GCHandle _selfHandle;
        private readonly NativeMethods.TessCancelFunc _cancelFunc;
        private readonly NativeMethods.TessProgressFunc _progressFunc;
        private IntPtr _monitor;
        private bool _disposed;

        public RecognitionMonitor(
            CancellationToken cancellationToken,
            IProgress<OcrProgress>? progress,
            int page = 0)
        {
            _cancellationToken = cancellationToken;
            _progress = progress;
            _page = page;
            _selfHandle = GCHandle.Alloc(this);
            _cancelFunc = CancelCallback;
            _progressFunc = ProgressCallback;

            _monitor = NativeMethods.TessMonitorCreate();
            if (_monitor == IntPtr.Zero)
                throw new OcrException("Failed to create TessMonitor.");

            NativeMethods.TessMonitorSetCancelThis(_monitor, GCHandle.ToIntPtr(_selfHandle));
            NativeMethods.TessMonitorSetCancelFunc(_monitor, _cancelFunc);
            NativeMethods.TessMonitorSetProgressFunc(_monitor, _progressFunc);
        }

        public IntPtr Handle => _monitor;

        private static bool CancelCallback(IntPtr cancelThis, int words)
        {
            if (cancelThis == IntPtr.Zero)
                return false;

            var handle = GCHandle.FromIntPtr(cancelThis);
            if (handle.Target is not RecognitionMonitor monitor)
                return false;

            return monitor._cancellationToken.IsCancellationRequested;
        }

        private static bool ProgressCallback(IntPtr monitorPtr, int left, int right, int top, int bottom)
        {
            if (monitorPtr == IntPtr.Zero)
                return false;

            // Progress percent is stored on the monitor itself.
            int percent = NativeMethods.TessMonitorGetProgress(monitorPtr);

            // Recover managed instance via cancel-this pointer is awkward here; report via static-less path:
            // TessMonitor does not expose progress-this getter as easily across bindings, so we keep a weak map.
            if (Active.TryGetValue(monitorPtr, out RecognitionMonitor? monitor) && monitor._progress is not null)
            {
                monitor._progress.Report(new OcrProgress
                {
                    Percent = percent,
                    Page = monitor._page,
                    Message = $"ocr:{left},{top},{right},{bottom}"
                });
            }

            return false;
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<IntPtr, RecognitionMonitor> Active = new();

        public void Activate()
        {
            Active[_monitor] = this;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            if (_monitor != IntPtr.Zero)
            {
                Active.TryRemove(_monitor, out _);
                NativeMethods.TessMonitorDelete(_monitor);
                _monitor = IntPtr.Zero;
            }

            if (_selfHandle.IsAllocated)
                _selfHandle.Free();

            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
