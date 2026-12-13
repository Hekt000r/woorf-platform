using Woorf.Engine.DataModel;
using Woorf.Engine.Datatypes;

namespace Woorf.Engine.Gui;

public sealed partial class GuiScene
{
    private GuiInstance? hovered, pressed, focused, inputPressed;
    private bool wasPointerDown;
    private float previousPointerX, previousPointerY;
    private GuiInstance? dragged;
    private Vector2 dragOrigin;
    private UDim2 dragPosition;

    /// <summary>Routes a pointer sample against the most recently captured hit targets.</summary>
    /// <param name="x">Horizontal pixel coordinate.</param>
    /// <param name="y">Vertical pixel coordinate.</param>
    /// <param name="isDown">Primary button state.</param>
    /// <param name="wheel">Wheel movement since the previous sample.</param>
    /// <returns>Whether the GUI consumed the pointer.</returns>
    public bool Pointer(float x, float y, bool isDown, float wheel = 0)
    {
        var (hoverTarget, current) = HitPointer(x, y);
        if (hovered != hoverTarget)
        {
            hovered?.FireGuiSignal("MouseLeave", (double)x, (double)y);
            hovered = hoverTarget;
            hovered?.FireGuiSignal("MouseEnter", (double)x, (double)y);
        }
        hovered?.FireGuiSignal("MouseMoved", (double)x, (double)y);
        if (x != previousPointerX || y != previousPointerY)
            FireInput(hoverTarget, "InputChanged", new(new(x, y, 0), new(x - previousPointerX, y - previousPointerY, 0)));
        previousPointerX = x; previousPointerY = y;
        if (isDown && !wasPointerDown)
        {
            pressed = current;
            inputPressed = hoverTarget;
            if (current is not null && Value(current, "Draggable", false))
            {
                dragged = current;
                dragOrigin = new(x, y);
                dragPosition = current.Get<UDim2>("Position");
                current.FireGuiSignal("DragBegin", dragPosition);
            }
            FireInput(inputPressed, "InputBegan", new(new(x, y, 0), default, "MouseButton1", "Begin"));
            if (focused != current) ReleaseFocus(false);
            if (current?.ClassName == "TextBox" && Value(current, "TextEditable", true)) Focus(current);
            if (current?.IsA("GuiButton") == true && Value(current, "Active", true)) current.FireGuiSignal("MouseButton1Down", (double)x, (double)y);
        }
        if (isDown && dragged is { IsDestroyed: false } drag && Value(drag, "Draggable", false))
            drag.SetGuiProperty("Position", new UDim2(dragPosition.X.Scale, dragPosition.X.Offset + (int)(x - dragOrigin.X),
                dragPosition.Y.Scale, dragPosition.Y.Offset + (int)(y - dragOrigin.Y)));
        if (!isDown && wasPointerDown)
        {
            var previousDrag = dragged;
            dragged = null;
            previousDrag?.FireGuiSignal("DragStopped", (double)x, (double)y);
            ReleasePointer(current, x, y);
        }
        wasPointerDown = isDown;
        if (wheel != 0) Scroll(current, wheel);
        return current is not null && Value(current, "Active", false);
    }

    private (GuiInstance? Hit, GuiInstance? Active) HitPointer(float x, float y)
    {
        GuiInstance? front = null;
        for (var index = targets.Count - 1; index >= 0; index--)
        {
            var target = targets[index];
            var item = target.Instance;
            if (!target.Bounds.Contains(x, y) || !target.Clip.Contains(x, y)
                || item.IsDestroyed || !Value(item, "Interactable", true)) continue;

            front ??= item;
            for (var ancestor = item; ancestor is not null && ancestor.IsA("GuiObject"); ancestor = ancestor.Parent as GuiInstance)
                if (Value(ancestor, "Active", false)) return (item, ancestor);
        }
        return (front, null);
    }

    private static void FireInput(GuiInstance? item, string signal, GuiInputObject input)
    {
        while (item is not null && item.IsA("GuiObject"))
        {
            item.FireGuiSignal(signal, input); item = item.Parent as GuiInstance;
        }
    }

    private void ReleasePointer(GuiInstance? current, float x, float y)
    {
        var input = new GuiInputObject(new(x, y, 0), default, "MouseButton1", "End");
        FireInput(inputPressed, "InputEnded", input); inputPressed = null;
        var released = pressed; pressed = null;
        if (released is not { IsDestroyed: false } || !released.IsA("GuiButton") || !Value(released, "Active", true)) return;
        released.FireGuiSignal("MouseButton1Up", (double)x, (double)y);
        if (released != current) return;
        released.FireGuiSignal("MouseButton1Click");
        if (!released.IsDestroyed) released.FireGuiSignal("Activated", input, 1d);
    }

    private void Focus(GuiInstance item)
    {
        if (focused == item) return;
        ReleaseFocus(false); focused = item; item.SetFocused(true);
        item.SetGuiProperty("CursorPosition", (double)item.Get<string>("Text").Length + 1);
    }

    /// <summary>Ends text editing and tells the control whether the edit was submitted.</summary>
    /// <param name="submitted">Whether the user committed the edit.</param>
    public void ReleaseFocus(bool submitted)
    {
        var previous = focused; focused = null;
        if (previous is null || previous.IsDestroyed) return;
        previous.SetGuiProperty("CursorPosition", -1d); previous.SetGuiProperty("SelectionStart", -1d);
        previous.SetFocused(false, submitted);
    }

    /// <summary>Inserts host text into the active editor.</summary>
    /// <param name="text">Text delivered by the host input system.</param>
    public void TextInput(string text)
    {
        if (focused is null || focused.IsDestroyed || !Value(focused, "TextEditable", true)) return;
        var item = focused;
        foreach (var character in text)
        {
            var value = item.Get<string>("Text");
            var cursor = Math.Clamp((int)Number(item, "CursorPosition", value.Length + 1) - 1, 0, value.Length);
            if (character == '\r' || character == '\n')
            {
                if (!Value(item, "MultiLine", false)) { ReleaseFocus(true); return; }
            }
            var selection = (int)Number(item, "SelectionStart", -1) - 1;
            var hasSelection = selection >= 0 && selection != cursor;
            if (hasSelection && (character == '\b' || character >= ' ' || character == '\n' || character == '\r'))
            {
                selection = Math.Clamp(selection, 0, value.Length);
                var start = Math.Min(cursor, selection); var length = Math.Abs(cursor - selection);
                value = value.Remove(start, length); cursor = start; item.SetGuiProperty("SelectionStart", -1d);
            }
            if (character == '\b')
            {
                if (!hasSelection && cursor > 0)
                {
                    var start = System.Globalization.StringInfo.ParseCombiningCharacters(value)
                        .Last(index => index < cursor);
                    value = value.Remove(start, cursor - start); cursor = start;
                }
            }
            else if (character >= ' ' || character == '\n' || character == '\r')
            {
                value = value.Insert(cursor, character == '\r' ? "\n" : character.ToString()); cursor++;
            }
            item.SetGuiProperty("Text", value); item.SetGuiProperty("CursorPosition", (double)cursor + 1);
        }
    }

    private static void Scroll(GuiInstance? item, float wheel)
    {
        while (item is not null && item.ClassName != "ScrollingFrame") item = item.Parent as GuiInstance;
        if (item is null || !Value(item, "ScrollingEnabled", true)) return;
        var canvas = Value(item, "AbsoluteCanvasSize", new Vector2()); var viewport = Value(item, "AbsoluteWindowSize", new Vector2());
        var offset = Value(item, "CanvasPosition", new Vector2());
        var horizontal = EnumName(item, "ScrollingDirection", "XY") == "X";
        item.SetGuiProperty("CanvasPosition", horizontal
            ? new Vector2(Math.Clamp(offset.X - wheel * 40, 0, Math.Max(0, canvas.X - viewport.X)), offset.Y)
            : new Vector2(offset.X, Math.Clamp(offset.Y - wheel * 40, 0, Math.Max(0, canvas.Y - viewport.Y))));
    }
}
