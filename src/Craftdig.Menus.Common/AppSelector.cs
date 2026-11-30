namespace Craftdig;

[App]
public class AppSelector(RootUi ui, AppStyle s)
{
    public void Create(EntMut parent, out EntMut list)
    {
        var scroll = new ScrollState();

        Node(parent, out var select)
            .Mutate(s.VerticalList)
            .InnerScrollOffsetF(() => (0, -Snap.Round(scroll.Offset, s.ItemSpacingXS)))
            .SizeInnerMaxRelativeV((1, 0))
            .AlignmentV(Alignment.Horizontal);
        list = select;

        CreateScrollBar(parent, select, scroll);

        Node(parent)
            .SizeRelativeV((1, 1))
            .IsScrollableV(true)
            .OnScrollF(wheel => scroll.Offset += -wheel.Y * s.ScrollStep)
            .OnUpdateF(() =>
            {
                if (scroll.Offset < 0)
                    scroll.Offset = 0;

                var maxScroll = Math.Max(0, select.SizeInnerSumR.Y - parent.SizeR.Y);

                if (scroll.Offset > maxScroll)
                    scroll.Offset = maxScroll;
            });
    }

    private void CreateScrollBar(EntMut parent, EntMut select, ScrollState scroll)
    {
        Node(parent, out var scrollBar)
            .SizeV((20, 0))
            .SizeRelativeV((0, 1))
            .AlignmentV(Alignment.Horizontal)
            .OffsetF(() => (select.SizeR.X / 2 + s.ItemSpacing, 0))
            .ColorV((0, 0, 0, 0.5f))
            .RenderDelayV(1)
            .IsDisabledF(() => parent.SizeR.Y / select.SizeInnerSumR.Y >= 1);
        {
            Vec2 pressPoint = default;
            float pressScroll = default;

            Node(scrollBar, out var scrollPuck)
                .IsSelectableV(true)
                .IsSilentFocusableV(true)
                .DeferFocusV(select)
                .CursorF(() => scrollPuck.IsPressedR ? CursorShape.ResizeVertical : CursorShape.Hand)
                .ColorV((1, 1, 1, 0.5f))
                .OffsetF(() => (0, scroll.Offset / select.SizeInnerSumR.Y) * scrollBar.SizeR)
                .SizeRelativeF(() => (1, Math.Min(1, parent.SizeR.Y / select.SizeInnerSumR.Y)))
                .OnPressF(() =>
                {
                    pressScroll = scroll.Offset;
                    pressPoint = ui.Mouse.Position - scrollBar.PositionR;
                })
                .OnUpdateF(() =>
                {
                    if (!scrollPuck.IsPressedR)
                        return;

                    var delta = ui.Mouse.Position.Y - scrollBar.PositionR.Y - pressPoint.Y;
                    scroll.Offset = pressScroll + delta / scrollBar.SizeR.Y * select.SizeInnerSumR.Y;
                });
        }
    }

    private class ScrollState
    {
        public float Offset;
    }
}
