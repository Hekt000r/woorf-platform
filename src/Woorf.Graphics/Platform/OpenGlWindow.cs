using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Woorf.Graphics.Platform;

/// <summary>Thread-affine Windows window and OpenGL context with buffered device input.</summary>
public sealed class OpenGlWindow : IDisposable
{
    private readonly string className = "Woorf-" + Guid.NewGuid().ToString("N");
    private readonly Win32.WindowProcedure procedure;
    private readonly int threadId = Environment.CurrentManagedThreadId;
    private nint window, dc, context;
    private bool isRegistered, isDisposed, shouldClose;
    private float pointerX = -1, pointerY = -1, wheel;
    private bool isPointerDown;
    private bool pointerPressed;
    private readonly System.Text.StringBuilder textInput = new();
    private readonly List<WindowKeyInput> keyInput = [];
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint CreateContext(nint dc, nint shared, int[] attributes);

    /// <summary>Creates a window and graphics context on the calling thread.</summary>
    /// <param name="title">Window caption.</param>
    /// <param name="width">Client width in pixels.</param>
    /// <param name="height">Client height in pixels.</param>
    /// <param name="isVisible">Whether to show the window.</param>
    public OpenGlWindow(string title, int width = 960, int height = 640, bool isVisible = true)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The initial OpenGL window backend requires Windows.");
        if (width < 1 || height < 1 || width > 8192 || height > 8192) throw new ArgumentOutOfRangeException(nameof(width));
        procedure = ProcessMessage;
        try { CreateWindow(title, width, height); CreateOpenGlContext(); if (isVisible) Win32.ShowWindow(window, 5); }
        catch { Dispose(); throw; }
    }

    private void CreateWindow(string title, int width, int height)
    {
        var instance = Win32.GetModuleHandleW(null);
        var definition = new Win32.WindowClass { Style = 0x20, Procedure = Marshal.GetFunctionPointerForDelegate(procedure),
            Instance = instance, ClassName = className };
        if (Win32.RegisterClassW(ref definition) == 0) throw new Win32Exception();
        isRegistered = true;
        const uint style = 0x00CF0000 | 0x02000000 | 0x04000000;
        var bounds = new Win32.Rectangle { Right = width, Bottom = height };
        if (!Win32.AdjustWindowRect(ref bounds, style, false)) throw new Win32Exception();
        window = Win32.CreateWindowExW(0, className, title, style, 100, 100,
            bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, 0, 0, instance, 0);
        if (window == 0) throw new Win32Exception();
        dc = Win32.GetDC(window);
        if (dc == 0) throw new Win32Exception();
    }

    private void CreateOpenGlContext()
    {
        var format = new Win32.PixelFormat { Size = (ushort)Marshal.SizeOf<Win32.PixelFormat>(), Version = 1,
            Flags = 0x4 | 0x20 | 0x1, ColorBits = 32, DepthBits = 24, StencilBits = 8 };
        var index = Win32.ChoosePixelFormat(dc, ref format);
        if (index == 0 || !Win32.SetPixelFormat(dc, index, ref format)) throw new Win32Exception();
        context = Win32.wglCreateContext(dc);
        if (context == 0 || !Win32.wglMakeCurrent(dc, context)) throw new InvalidOperationException("Could not create the bootstrap OpenGL context.");
        var create = Marshal.GetDelegateForFunctionPointer<CreateContext>(GetProcedureAddress("wglCreateContextAttribsARB"));
        var modern = create(dc, 0, [0x2091, 3, 0x2092, 3, 0x9126, 1, 0]);
        if (modern == 0) throw new NotSupportedException("An OpenGL 3.3 core driver is required.");
        Win32.wglMakeCurrent(0, 0);
        Win32.wglDeleteContext(context);
        context = modern;
        MakeCurrent();
    }

    /// <summary>Resolves an OpenGL function address in the active context.</summary>
    /// <param name="name">OpenGL procedure name.</param>
    /// <returns>Native function address.</returns>
    public nint GetProcedureAddress(string name)
    {
        AssertThread();
        var address = Win32.wglGetProcAddress(name);
        if (address is 0 or 1 or 2 or 3 or -1) throw new NotSupportedException("OpenGL entry point unavailable: " + name);
        return address;
    }
    /// <summary>Reads the client area dimensions in pixels.</summary>
    /// <returns>Client width and height.</returns>
    public (int Width, int Height) GetSize()
    {
        AssertThread();
        if (!Win32.GetClientRect(window, out var rectangle)) throw new Win32Exception();
        return (rectangle.Right, rectangle.Bottom);
    }
    /// <summary>Pumps pending window messages and reports whether the window remains open.</summary>
    /// <param name="escapeClosesWindow">Whether Escape requests shutdown.</param>
    /// <returns>False when closing.</returns>
    public bool PollEvents(bool escapeClosesWindow = true)
    {
        AssertThread();
        while (Win32.PeekMessageW(out var message, window, 0, 0, 1))
        {
            Win32.TranslateMessage(ref message); Win32.DispatchMessageW(ref message);
        }
        if (escapeClosesWindow && IsKeyDown(0x1B)) shouldClose = true;
        return !shouldClose;
    }
    /// <summary>Tests a Windows virtual key against current input state.</summary>
    /// <param name="key">Virtual key code.</param>
    /// <returns>Whether the key is held.</returns>
    public bool IsKeyDown(int key) => Win32.GetForegroundWindow() == window && (Win32.GetAsyncKeyState(key) & 0x8000) != 0;
    /// <summary>Reads the pointer and consumes accumulated wheel and text input.</summary>
    /// <returns>Pointer state since the previous read.</returns>
    public WindowPointerInput ReadPointerInput()
    {
        AssertThread();
        var isFocused = Win32.GetForegroundWindow() == window;
        var isDown = isFocused && (isPointerDown || pointerPressed);
        pointerPressed = false;
        var result = new WindowPointerInput(isFocused ? pointerX : -1, isFocused ? pointerY : -1,
            isDown, isFocused ? wheel : 0, isFocused ? textInput.ToString() : "", isFocused);
        wheel = 0; textInput.Clear(); return result;
    }
    private Win32.Point? cameraAnchor;
    private Win32.Point cameraLockPoint;
    private bool wasCentered;

    /// <summary>Samples camera motion while managing pointer capture and centering.</summary>
    /// <param name="shouldCapture">Whether to capture mouse motion.</param>
    /// <param name="shouldCenter">Whether to center the cursor.</param>
    /// <returns>Relative movement in pixels.</returns>
    public (int X, int Y) ReadCameraMotion(bool shouldCapture, bool shouldCenter)
    {
        if (!shouldCapture || Win32.GetForegroundWindow() != window)
        {
            if (cameraAnchor is { } anchor && Win32.GetForegroundWindow() == window)
                Win32.SetCursorPos(anchor.X, anchor.Y);
            cameraAnchor = null;
            return default;
        }
        if (!Win32.GetCursorPos(out var cursor)) return default;
        var motion = cameraAnchor.HasValue ? (cursor.X - cameraLockPoint.X, cursor.Y - cameraLockPoint.Y) : default;
        if (!cameraAnchor.HasValue || shouldCenter != wasCentered)
        {
            cameraAnchor ??= cursor;
            cameraLockPoint = cameraAnchor.Value;
            if (shouldCenter)
            {
                var (width, height) = GetSize();
                var center = new Win32.Point(width / 2, height / 2);
                if (Win32.ClientToScreen(window, ref center)) cameraLockPoint = center;
            }
            wasCentered = shouldCenter;
        }
        Win32.SetCursorPos(cameraLockPoint.X, cameraLockPoint.Y);
        return motion;
    }

    /// <summary>Samples gamepad button bits and analog trigger levels.</summary>
    /// <returns>Button mask and left and right trigger samples.</returns>
    public (ushort Buttons, byte LeftTrigger, byte RightTrigger) ReadGamepad()
    {
        if (Win32.GetForegroundWindow() != window || Win32.XInputGetState(0, out var state) != 0) return default;
        return (state.Buttons, state.LeftTrigger, state.RightTrigger);
    }

    /// <summary>Drains queued key presses with their modifier state.</summary>
    /// <returns>Buffered key events in arrival order.</returns>
    public WindowKeyInput[] ReadKeyInput()
    {
        AssertThread(); var result = keyInput.ToArray(); keyInput.Clear(); return result;
    }
    /// <summary>Moves the desktop window to the supplied screen coordinates.</summary>
    /// <param name="x">Screen X in pixels.</param>
    /// <param name="y">Screen Y in pixels.</param>
    public void SetPosition(int x, int y)
    {
        AssertThread();
        if (!Win32.SetWindowPos(window, 0, x, y, 0, 0, 0x1 | 0x4)) throw new Win32Exception();
    }
    /// <summary>Binds this window's rendering context to its owning thread.</summary>
    public void MakeCurrent()
    {
        AssertThread();
        if (!Win32.wglMakeCurrent(dc, context)) throw new InvalidOperationException("Could not activate OpenGL context.");
    }
    /// <summary>Swaps the front and back buffers.</summary>
    public void Present() { AssertThread(); if (!Win32.SwapBuffers(dc)) throw new Win32Exception(); }
    /// <summary>Switches between the host cursor and the game-drawn pointer.</summary>
    public bool UseGameCursor { get; set; }

    private nint ProcessMessage(nint handle, uint message, nuint wparam, nint lparam)
    {
        if (message == 0x20 && UseGameCursor && (lparam & 0xFFFF) == 1)
        {
            Win32.SetCursor(0);
            return 1;
        }
        if (message == 0x10) { shouldClose = true; return 0; }
        if (message is 0x200 or 0x201 or 0x202 or 0x203)
        {
            pointerX = (short)((long)lparam & 0xFFFF); pointerY = (short)(((long)lparam >> 16) & 0xFFFF);
            if (message is 0x201 or 0x203) { isPointerDown = true; pointerPressed = true; }
            if (message == 0x202) isPointerDown = false;
        }
        if (message == 0x20A) wheel += (short)((wparam >> 16) & 0xFFFF) / 120f;
        if (message == 0x102) textInput.Append((char)wparam);
        if (message == 0x100)
        {
            var key = (int)wparam switch { 0x25 => "Left", 0x27 => "Right", 0x24 => "Home", 0x23 => "End", 0x2E => "Delete", 0x1B => "Escape", 0x09 => "Tab", 0x72 => "F3", 0x73 => "F4", 0x78 => "F9", >= 0x30 and <= 0x39 => ((char)wparam).ToString(), _ => "" };
            if (wparam == 'A' && (Win32.GetAsyncKeyState(0x11) & 0x8000) != 0) key = "SelectAll";
            if (((long)lparam & (1L << 30)) != 0 && (key.Length == 1 || key is "Escape" or "Tab" or "F3" or "F4" or "F9")) return 0;
            if (key.Length > 0) keyInput.Add(new(key, (Win32.GetAsyncKeyState(0x10) & 0x8000) != 0));
        }
        if (message == 0x8) { isPointerDown = false; textInput.Clear(); }
        return Win32.DefWindowProcW(handle, message, wparam, lparam);
    }
    private void AssertThread()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        if (Environment.CurrentManagedThreadId != threadId) throw new InvalidOperationException("OpenGL window access requires its creating thread.");
    }
    /// <summary>Destroys the rendering context and native window.</summary>
    public void Dispose()
    {
        if (isDisposed) return;
        AssertThread();
        if (context != 0) { Win32.wglMakeCurrent(0, 0); Win32.wglDeleteContext(context); }
        if (dc != 0) Win32.ReleaseDC(window, dc);
        if (window != 0) Win32.DestroyWindow(window);
        if (isRegistered) Win32.UnregisterClassW(className, Win32.GetModuleHandleW(null));
        isDisposed = true;
        GC.KeepAlive(procedure);
    }
}

/// <summary>Pointer sample including accumulated text input and focus state.</summary>
/// <param name="X">Horizontal component.</param>
/// <param name="Y">Vertical component.</param>
/// <param name="IsDown">Primary button state.</param>
/// <param name="Wheel">Accumulated wheel movement.</param>
/// <param name="Text">Text accumulated since the previous read.</param>
/// <param name="IsFocused">Whether the window has input focus.</param>
public readonly record struct WindowPointerInput(float X, float Y, bool IsDown, float Wheel, string Text, bool IsFocused);
/// <summary>Window key event preserving Shift state at input time.</summary>
/// <param name="Key">Logical key name.</param>
/// <param name="IsShiftDown">Shift state when the key was pressed.</param>
public readonly record struct WindowKeyInput(string Key, bool IsShiftDown);
