namespace Craftdig;

[App]
public class AppTextboxLayout(RootUi ui, AppStyle s)
{
    public float ContentVerticalInset => s.ItemSpacingXS * 4;
    public float CaretHorizontalShift => s.ItemSpacingXS;
    private float TextLeftInset => s.ItemSpacingXS * 2;

    public bool HasSelection(EntMut ent) => ent.TextboxCaretIndexR != ent.TextboxSelectionAnchorR;

    public int SelectionStart(EntMut ent, StringBuilder sb) =>
        Math.Clamp(Math.Min(ent.TextboxCaretIndexR, ent.TextboxSelectionAnchorR), 0, sb.Length);

    public int SelectionEnd(EntMut ent, StringBuilder sb) =>
        Math.Clamp(Math.Max(ent.TextboxCaretIndexR, ent.TextboxSelectionAnchorR), 0, sb.Length);

    public float CaretX(EntMut ent, StringBuilder sb, int index) =>
        TextLeftInset + AdvanceUntilIndex(ent, sb, index);

    public int MouseToCaretIndex(EntMut ent, StringBuilder sb, float mouseX)
    {
        float localX = mouseX - ent.PositionR.X - TextLeftInset;

        if (localX <= 0)
            return 0;

        var font = ent.FontFV.Resolve();
        int fontSizePx = (int)(ent.FontSizeFV.Resolve() * ui.Scale.Scale);

        if (font == null || fontSizePx <= 0)
            return 0;

        var fontSize = font.Size(fontSizePx);
        float glyphSnap = ent.TextGlyphAlignmentSnapFV.Resolve() * ui.Scale.Scale;
        float pen = 0;
        int caret = 0;
        int bestCaret = 0;
        float bestDistance = Math.Abs(localX);

        foreach (var chunk in sb.GetChunks())
        {
            foreach (var rune in chunk.Span.EnumerateRunes())
            {
                pen += fontSize.GlyphSlot(rune).Glyph.Advance;
                caret += rune.Utf16SequenceLength;

                float caretX = Snap.Round(pen, glyphSnap) / ui.Scale.Scale;
                float distance = Math.Abs(localX - caretX);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestCaret = caret;
                }
            }
        }

        return bestCaret;
    }

    public int PrevWord(StringBuilder sb, int from)
    {
        int i = from;

        while (i > 0 && char.IsWhiteSpace(sb[i - 1]))
            i--;

        while (i > 0 && !char.IsWhiteSpace(sb[i - 1]))
            i--;

        return i;
    }

    public int NextWord(StringBuilder sb, int from)
    {
        int i = from;

        while (i < sb.Length && !char.IsWhiteSpace(sb[i]))
            i++;

        while (i < sb.Length && char.IsWhiteSpace(sb[i]))
            i++;

        return i;
    }

    public int WordStart(StringBuilder sb, int from)
    {
        int i = Math.Clamp(from, 0, sb.Length);

        while (i > 0 && !char.IsWhiteSpace(sb[i - 1]))
            i--;

        return i;
    }

    public int WordEnd(StringBuilder sb, int from)
    {
        int i = Math.Clamp(from, 0, sb.Length);

        while (i < sb.Length && !char.IsWhiteSpace(sb[i]))
            i++;

        return i;
    }

    private float AdvanceUntilIndex(EntMut ent, StringBuilder sb, int index)
    {
        var font = ent.FontFV.Resolve();
        int fontSizePx = (int)(ent.FontSizeFV.Resolve() * ui.Scale.Scale);

        if (font == null || fontSizePx <= 0)
            return 0;

        var fontSize = font.Size(fontSizePx);
        float pen = 0;
        int pos = 0;

        foreach (var chunk in sb.GetChunks())
        {
            if (pos >= index)
                break;

            foreach (var rune in chunk.Span.EnumerateRunes())
            {
                if (pos >= index)
                    break;

                pen += fontSize.GlyphSlot(rune).Glyph.Advance;
                pos += rune.Utf16SequenceLength;
            }
        }

        float glyphSnap = ent.TextGlyphAlignmentSnapFV.Resolve() * ui.Scale.Scale;
        return Snap.Round(pen, glyphSnap) / ui.Scale.Scale;
    }
}
