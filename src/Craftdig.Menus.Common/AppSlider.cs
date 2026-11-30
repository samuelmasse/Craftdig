namespace Craftdig;

[App]
public class AppSlider(RootUi ui, RootKeyboard keyboard, AppStyle s)
{
    public void Create(EntMut parent, int min, int max, Func<int> get, Action<int> set)
    {
        Node(parent, out var bar)
            .SizeV((0, s.ItemHeight))
            .SizeRelativeV((1, 0))
            .IsSelectableV(true)
            .ColorV((0, 0, 0, 0.3f));
        {
            float puckSize = s.ItemSpacingXS * 8;
            float pressMouseX = 0;
            int pressValue = 0;

            Node(bar, out var puck)
                .Mutate(s.Button)
                .SizeV((puckSize, 0))
                .SizeRelativeV((0, 1))
                .AlignmentV(Alignment.Left | Alignment.Vertical)
                .OffsetF(() => PuckOffset(bar, puckSize, min, max, get()))
                .CursorF(() => puck.IsPressedR ? CursorShape.ResizeHorizontal : CursorShape.Hand)
                .OnPressF(() =>
                {
                    pressMouseX = ui.Mouse.Position.X;
                    pressValue = get();
                })
                .OnUpdateF(() => UpdatePuck(bar, puck, puckSize, pressMouseX, pressValue, min, max, get, set));
        }
    }

    private static Vec2 PuckOffset(EntMut bar, float puckSize, int min, int max, int value)
    {
        float travel = bar.SizeR.X - puckSize;

        if (travel <= 0)
            return default;

        float t = Math.Clamp((value - min) / (float)(max - min), 0, 1);
        return (t * travel, 0);
    }

    private void UpdatePuck(
        EntMut bar,
        EntMut puck,
        float puckSize,
        float pressMouseX,
        int pressValue,
        int min,
        int max,
        Func<int> get,
        Action<int> set)
    {
        if (puck.IsPressedR)
        {
            float travel = bar.SizeR.X - puckSize;

            if (travel <= 0)
                return;

            float dt = (ui.Mouse.Position.X - pressMouseX) / travel;
            int newVal = Math.Clamp(pressValue + (int)Math.Round(dt * (max - min)), min, max);

            if (newVal != get())
                set(newVal);

            return;
        }

        if (!puck.IsFocusedR)
            return;

        if (keyboard.IsKeyPressedRepeated(Keys.Left) && get() > min)
            set(get() - 1);

        if (keyboard.IsKeyPressedRepeated(Keys.Right) && get() < max)
            set(get() + 1);
    }
}
