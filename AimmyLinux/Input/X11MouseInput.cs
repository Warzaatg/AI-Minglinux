using System;
using System.Runtime.InteropServices;
using AimmyLinux.Core;

namespace AimmyLinux.Input;

/// <summary>
/// X11-based mouse input for Linux
/// Provides multiple movement methods: XTest and XWarpPointer
/// </summary>
public class X11MouseInput : IDisposable
{
    private IntPtr _display = IntPtr.Zero;
    private bool _initialized = false;

    // X11 native methods
    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XDefaultRootWindow(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XWarpPointer(IntPtr display, IntPtr src_w, IntPtr dest_w,
        int src_x, int src_y, uint src_width, uint src_height, int dest_x, int dest_y);

    [DllImport("libX11.so.6")]
    private static extern int XFlush(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XQueryPointer(IntPtr display, IntPtr window,
        out IntPtr root_return, out IntPtr child_return,
        out int root_x_return, out int root_y_return,
        out int win_x_return, out int win_y_return,
        out uint mask_return);

    // XTest extension for realistic mouse movement
    [DllImport("libXtst.so.6")]
    private static extern int XTestFakeMotionEvent(IntPtr display, int screen, int x, int y, ulong delay);

    [DllImport("libXtst.so.6")]
    private static extern int XTestFakeRelativeMotionEvent(IntPtr display, int x, int y, ulong delay);

    [DllImport("libXtst.so.6")]
    private static extern int XTestFakeButtonEvent(IntPtr display, uint button, bool is_press, ulong delay);

    public X11MouseInput()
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
                throw new Exception("Failed to open X11 display. Make sure X11 is running.");
            }
            _initialized = true;
            Console.WriteLine("✓ X11 mouse input initialized");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ X11 initialization failed: {ex.Message}");
            Console.WriteLine("  Falling back to alternative input methods");
        }
    }

    public void MoveRelative(int deltaX, int deltaY)
    {
        if (!_initialized) return;

        try
        {
            var method = ConfigManager.Current.MouseMethod;
            
            switch (method)
            {
                case MouseMovementMethod.X11_XTest:
                    XTestFakeRelativeMotionEvent(_display, deltaX, deltaY, 0);
                    XFlush(_display);
                    break;

                case MouseMovementMethod.X11_XWarpPointer:
                    var pos = GetCursorPosition();
                    XWarpPointer(_display, IntPtr.Zero, IntPtr.Zero, 0, 0, 0, 0, 
                        pos.X + deltaX, pos.Y + deltaY);
                    XFlush(_display);
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Mouse move error: {ex.Message}");
        }
    }

    public void MoveAbsolute(int x, int y)
    {
        if (!_initialized) return;

        try
        {
            XTestFakeMotionEvent(_display, -1, x, y, 0);
            XFlush(_display);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Mouse move absolute error: {ex.Message}");
        }
    }

    public (int X, int Y) GetCursorPosition()
    {
        if (!_initialized) return (0, 0);

        try
        {
            var root = XDefaultRootWindow(_display);
            XQueryPointer(_display, root, out _, out _, 
                out int rootX, out int rootY, out _, out _, out _);
            return (rootX, rootY);
        }
        catch
        {
            return (0, 0);
        }
    }

    public void ClickButton(int button, bool press)
    {
        if (!_initialized) return;

        try
        {
            // X11 button numbers: 1=Left, 2=Middle, 3=Right
            XTestFakeButtonEvent(_display, (uint)button, press, 0);
            XFlush(_display);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Button click error: {ex.Message}");
        }
    }

    public void LeftClick()
    {
        ClickButton(1, true);   // Press
        ClickButton(1, false);  // Release
    }

    public void RightClick()
    {
        ClickButton(3, true);
        ClickButton(3, false);
    }

    public void Dispose()
    {
        if (_initialized && _display != IntPtr.Zero)
        {
            XCloseDisplay(_display);
            _display = IntPtr.Zero;
            _initialized = false;
        }
    }
}
