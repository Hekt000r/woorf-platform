using System.Runtime.InteropServices.JavaScript;
using Woorf.Engine.DataModel;

public static partial class BrowserApp
{
    /// <summary>Routes absolute pointer input through the menu, inventory and GUI before applying camera zoom.</summary>
    /// <param name="x">Horizontal canvas coordinate in pixels.</param>
    /// <param name="y">Vertical canvas coordinate in pixels.</param>
    /// <param name="isDown">True on press and false on release.</param>
    /// <param name="wheel">Scroll delta since the previous sample.</param>
    [JSExport]
    public static void Pointer(float x, float y, bool isDown, float wheel)
    {
        host!.Player.GetMouse().SetPointer(x, y);
        var isBlocked = host.Game.CoreOverlay.Pointer(x, y, isDown);
        var isOverHotbar = hotbar?.Hit(x, y) == true;
        if (!isBlocked && !isOverHotbar) isBlocked = gui.Pointer(x, y, isDown, wheel);
        hotbar?.Pointer(x, y, isDown, isBlocked || IsGameplayBlocked);
        if (!isBlocked && !isOverHotbar && !IsGameplayBlocked && wheel != 0)
            viewer!.ApplyPointer(0, 0, wheel, false);
    }

    /// <summary>Tracks a virtual cursor and suppresses GUI targeting during first-person play.</summary>
    /// <param name="x">Horizontal canvas coordinate in pixels.</param>
    /// <param name="y">Vertical canvas coordinate in pixels.</param>
    /// <param name="deltaX">Horizontal motion in pixels.</param>
    /// <param name="deltaY">Vertical motion in pixels.</param>
    /// <param name="isDown">True on press and false on release.</param>
    /// <param name="wheel">Scroll delta since the previous sample.</param>
    /// <param name="isOrbiting">Whether orbit capture owns the pointer.</param>
    [JSExport]
    public static void GamePointer(float x, float y, float deltaX, float deltaY, bool isDown, float wheel, bool isOrbiting)
    {
        var isFirstPerson = !IsGameplayBlocked && viewer!.IsFirstPerson;
        if (!isCursorActive) cursor.Place(x, y);
        else cursor.Move(deltaX, deltaY, isFirstPerson || (isOrbiting && !IsGameplayBlocked));
        isCursorActive = true;
        Pointer(isFirstPerson ? -1 : cursor.Position.X, isFirstPerson ? -1 : cursor.Position.Y, isDown, wheel);
    }

    /// <summary>Applies pointer movement when gameplay has focus.</summary>
    /// <param name="deltaX">Horizontal motion in pixels.</param>
    /// <param name="deltaY">Vertical motion in pixels.</param>
    /// <param name="isRightDown">Right mouse button state.</param>
    /// <returns>True if the active camera requests first-person capture.</returns>
    [JSExport]
    public static bool CameraMotion(float deltaX, float deltaY, bool isRightDown)
    {
        if (IsGameplayBlocked) return false;
        viewer!.ApplyPointer(deltaX, deltaY, 0, isRightDown);
        return viewer.IsFirstPerson;
    }

    /// <summary>Forwards inserted text to the GUI editor when the session menu is closed.</summary>
    /// <param name="text">Text entered through the host.</param>
    [JSExport]
    public static void TextInput(string text)
    {
        if (!host!.Game.CoreOverlay.MenuIsOpen) gui.TextInput(text);
    }

    /// <summary>Offers a shortcut to the menu and hotbar before gameplay.</summary>
    /// <param name="key">Logical control name.</param>
    /// <param name="shift">Whether Shift is pressed.</param>
    /// <returns>True when the shortcut was handled.</returns>
    [JSExport]
    public static bool CoreKey(string key, bool shift)
    {
        var core = host!.Game.CoreOverlay;
        if (!core.KeyDown(key, shift))
            return !IsGameplayBlocked && core.IsBackpackEnabled && hotbar?.KeyDown(key) == true;
        if (key == "Escape" && core.MenuIsOpen)
        {
            gui.Pointer(-1, -1, false);
            gui.ReleaseFocus(false);
        }
        return true;
    }

    /// <summary>Routes editing keys to the focused text box while the menu is closed.</summary>
    /// <param name="key">Logical control name.</param>
    /// <param name="isShiftDown">Whether Shift extends the selection.</param>
    [JSExport]
    public static void KeyInput(string key, bool isShiftDown)
    {
        if (!host!.Game.CoreOverlay.MenuIsOpen) gui.KeyInput(key, isShiftDown);
    }

    /// <summary>Updates the keyboard state even when gameplay input is blocked.</summary>
    /// <param name="key">Logical control name.</param>
    /// <param name="isDown">True on press and false on release.</param>
    /// <returns>Whether the key was consumed.</returns>
    [JSExport]
    public static bool InputKey(string key, bool isDown) =>
        ((UserInputService)host!.Game.GetService("UserInputService")).SetKey(key, isDown, IsGameplayBlocked);

    /// <summary>Reports a primary gamepad transition and its current GUI consumption state.</summary>
    /// <param name="key">Logical control name.</param>
    /// <param name="isDown">True on press and false on release.</param>
    [JSExport]
    public static void GamepadButton(string key, bool isDown) =>
        ((UserInputService)host!.Game.GetService("UserInputService")).SetInput("Gamepad1", key, isDown, IsGameplayBlocked);

    /// <summary>Drops the cursor origin, releases text focus and synthesizes releases for held keys.</summary>
    [JSExport]
    public static void Blur()
    {
        isCursorActive = false;
        gui.ReleaseFocus(false);
        ((UserInputService)host!.Game.GetService("UserInputService")).ReleaseKeys();
    }
}
