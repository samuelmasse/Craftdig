namespace Craftdig;

[App]
public class AppTextbox(
    RootText text,
    AppStyle s,
    AppTextboxLayout layout,
    AppTextboxEditor editor)
{
    public void Apply(EntMut ent) => ent.Mutate()
        .Mutate(target => s.InputItem(target, () => s.TextBoxBorderColor(target)))
        .Mutate(s.Text)
        .Tag(nameof(AppTextbox))
        .ColorV((0, 0, 0, 1))
        .CursorV(CursorShape.Text)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextPaddingV((s.ItemSpacingXS, s.ItemSpacingXS, s.ItemSpacingXS, s.ItemSpacingXS))
        .TextF(() => ResolveDisplayText(ent))
        .Mutate(BuildSelectionHighlight)
        .Mutate(BuildCaretBar)
        .OnUpdateF(() => editor.Update(ent));

    private ReadOnlySpan<char> ResolveDisplayText(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();

        if (sb == null)
            return default;

        if (ShowEndCaret(ent, sb))
            return text.Format("{0}_", sb);

        return text.Format("{0}", sb);
    }

    private void BuildSelectionHighlight(EntMut ent) => Node(ent)
        .SizeRelativeV((0, 1))
        .ColorV((0.3f, 0.5f, 1, 0.5f))
        .IsDisabledF(() => IsSelectionHighlightHidden(ent))
        .OffsetF(() => SelectionOffset(ent))
        .SizeF(() => SelectionSize(ent));

    private void BuildCaretBar(EntMut ent) => Node(ent)
        .SizeRelativeV((0, 1))
        .SizeV((s.ItemSpacingXS, -layout.ContentVerticalInset * 2))
        .ColorV((1, 1, 1, 1))
        .IsDisabledF(() => IsCaretBarHidden(ent))
        .OffsetF(() => CaretBarOffset(ent));

    private bool IsSelectionHighlightHidden(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();
        return sb == null || !ent.IsFocusedR || layout.SelectionStart(ent, sb) == layout.SelectionEnd(ent, sb);
    }

    private Vec2 SelectionOffset(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();

        if (sb == null)
            return default;

        return (layout.CaretX(ent, sb, layout.SelectionStart(ent, sb)), layout.ContentVerticalInset);
    }

    private Vec2 SelectionSize(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();

        if (sb == null)
            return (0, -layout.ContentVerticalInset * 2);

        float startX = layout.CaretX(ent, sb, layout.SelectionStart(ent, sb));
        float endX = layout.CaretX(ent, sb, layout.SelectionEnd(ent, sb));
        return (endX - startX, -layout.ContentVerticalInset * 2);
    }

    private bool IsCaretBarHidden(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();

        if (sb == null || !ent.IsFocusedR || layout.HasSelection(ent) || !editor.IsBlinkOn(ent))
            return true;

        return ent.TextboxCaretIndexR >= sb.Length;
    }

    private Vec2 CaretBarOffset(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();

        if (sb == null)
            return default;

        float x = layout.CaretX(ent, sb, Math.Clamp(ent.TextboxCaretIndexR, 0, sb.Length));
        return (x - layout.CaretHorizontalShift, layout.ContentVerticalInset);
    }

    private bool ShowEndCaret(EntMut ent, StringBuilder sb) =>
        ent.IsFocusedR &&
        !layout.HasSelection(ent) &&
        editor.IsBlinkOn(ent) &&
        ent.TextboxCaretIndexR >= sb.Length;
}
