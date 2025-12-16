using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace AimmyLinux.AI;

/// <summary>
/// X11-based screen capture for Linux
/// </summary>
public class ScreenCapture : IDisposable
{
    private IntPtr _display = IntPtr.Zero;
    private IntPtr _rootWindow = IntPtr.Zero;
    private bool _initialized = false;
    private Bitmap? _cachedBitmap;

    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XDefaultRootWindow(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XGetImage(IntPtr display, IntPtr drawable,
        int x, int y, uint width, uint height, ulong plane_mask, int format);

    [DllImport("libX11.so.6")]
    private static extern int XDestroyImage(IntPtr ximage);

    [DllImport("libX11.so.6")]
    private static extern int XGetWindowAttributes(IntPtr display, IntPtr window, ref XWindowAttributes attributes);

    [StructLayout(LayoutKind.Sequential)]
    private struct XWindowAttributes
    {
        public int x, y;
        public int width, height;
        public int border_width;
        public int depth;
        // ... other fields omitted for brevity
    }

    public Rectangle CaptureArea { get; private set; }

    public ScreenCapture()
    {
        Initialize();
    }

    private void Initialize()
    {
        try
        {
            _display = XOpenDisplay(IntPtr.Zero);
            if (_display == IntPtr.Zero)
            {
                throw new Exception("Failed to open X11 display");
            }

            _rootWindow = XDefaultRootWindow(_display);
            
            var attrs = new XWindowAttributes();
            XGetWindowAttributes(_display, _rootWindow, ref attrs);
            CaptureArea = new Rectangle(0, 0, attrs.width, attrs.height);

            _initialized = true;
            Console.WriteLine($"✓ Screen capture initialized: {attrs.width}x{attrs.height}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Screen capture initialization failed: {ex.Message}");
            // Fallback: try to use System.Drawing screen capture
            try
            {
                CaptureArea = new Rectangle(0, 0, 1920, 1080); // Default fallback
            }
            catch { }
        }
    }

    public Bitmap? Capture(Rectangle region)
    {
        // Fallback to System.Drawing for now (more compatible)
        // X11 direct capture can be added later for better performance
        try
        {
            if (_cachedBitmap == null || 
                _cachedBitmap.Width != region.Width || 
                _cachedBitmap.Height != region.Height)
            {
                _cachedBitmap?.Dispose();
                _cachedBitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format24bppRgb);
            }

            using (var g = Graphics.FromImage(_cachedBitmap))
            {
                g.CopyFromScreen(region.X, region.Y, 0, 0, region.Size);
            }

            return _cachedBitmap;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Capture error: {ex.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        _cachedBitmap?.Dispose();
        
        if (_initialized && _display != IntPtr.Zero)
        {
            XCloseDisplay(_display);
            _display = IntPtr.Zero;
            _initialized = false;
        }
    }
}
