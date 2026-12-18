namespace Craftdig;

[App]
public class AppTextboxEditor(RootUi ui, RootKeyboard keyboard, RootInput input, AppTextboxLayout layout)
{
    private const int DoubleClickWindowMs = 500;
    private const int BlinkHalfPeriodMs = 500;

    public bool IsBlinkOn(EntMut ent)
    {
        int dt = (int)(DateTime.UtcNow - ent.TextboxFocusStartR).TotalMilliseconds;
        return (dt / BlinkHalfPeriodMs) % 2 == 0;
    }

    public void Update(EntMut ent)
    {
        var sb = ent.TextboxStringBuilderFV.Resolve();

        if (sb == null)
            return;

        ent.TextboxCaretIndexR = Math.Clamp(ent.TextboxCaretIndexR, 0, sb.Length);
        ent.TextboxSelectionAnchorR = Math.Clamp(ent.TextboxSelectionAnchorR, 0, sb.Length);
        EnforceMaxLength(ent, sb);

        int caretBefore = ent.TextboxCaretIndexR;
        HandleMouse(ent, sb);

        if (!ent.IsFocusedR)
        {
            if (ent.TextboxWasFocusedR)
                ui.Focus.SetTextEditing(ent, false);

            ent.TextboxWasFocusedR = false;
            return;
        }

        ui.Focus.SetTextEditing(ent, true);
        HandleFocusGained(ent, sb);

        if (keyboard.IsKeyPressed(Keys.Escape))
        {
            ui.Focus.Focus(default, false);
            return;
        }

        bool shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        bool ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        HandleCaretNavigation(ent, sb, shift, ctrl);

        bool modified = HandleDeletion(ent, sb, ctrl);
        modified |= HandlePaste(ent, sb, ctrl);
        modified |= HandleCharacterInput(ent, sb, ctrl);

        if (modified)
            FinalizeModification(ent, sb);

        if (ent.TextboxCaretIndexR != caretBefore)
            ent.TextboxFocusStartR = DateTime.UtcNow;
    }

    private void HandleMouse(EntMut ent, StringBuilder sb)
    {
        if (!ent.IsPressedR)
        {
            ent.TextboxWasPressedR = false;
            return;
        }

        int hit = layout.MouseToCaretIndex(ent, sb, ui.Mouse.Position.X);

        if (!ent.TextboxWasPressedR)
        {
            BeginMousePress(ent, sb, hit);
            ent.TextboxWasPressedR = true;
            return;
        }

        if (ent.TextboxClickCountR == 2)
        {
            ExtendWordDrag(ent, sb, hit);
            return;
        }

        if (ent.TextboxClickCountR >= 3)
            return;

        ent.TextboxCaretIndexR = hit;
    }

    private void BeginMousePress(EntMut ent, StringBuilder sb, int hit)
    {
        var now = DateTime.UtcNow;
        bool withinTimeWindow = (now - ent.TextboxLastClickAtR).TotalMilliseconds < DoubleClickWindowMs;
        bool samePosition = ui.Mouse.Position == ent.TextboxLastClickPositionR;

        ent.TextboxClickCountR = withinTimeWindow && samePosition ? ent.TextboxClickCountR + 1 : 1;
        ent.TextboxLastClickAtR = now;
        ent.TextboxLastClickPositionR = ui.Mouse.Position;
        ent.TextboxPressStartIndexR = hit;

        if (ent.TextboxClickCountR == 2)
        {
            ent.TextboxSelectionAnchorR = layout.WordStart(sb, hit);
            ent.TextboxCaretIndexR = layout.WordEnd(sb, hit);
            return;
        }

        if (ent.TextboxClickCountR >= 3)
        {
            ent.TextboxSelectionAnchorR = 0;
            ent.TextboxCaretIndexR = sb.Length;
            return;
        }

        ent.TextboxCaretIndexR = hit;
        ent.TextboxSelectionAnchorR = hit;
    }

    private void ExtendWordDrag(EntMut ent, StringBuilder sb, int hit)
    {
        int originalWordStart = layout.WordStart(sb, ent.TextboxPressStartIndexR);
        int originalWordEnd = layout.WordEnd(sb, ent.TextboxPressStartIndexR);

        if (hit < originalWordStart)
        {
            ent.TextboxSelectionAnchorR = originalWordEnd;
            ent.TextboxCaretIndexR = layout.WordStart(sb, hit);
            return;
        }

        if (hit > originalWordEnd)
        {
            ent.TextboxSelectionAnchorR = originalWordStart;
            ent.TextboxCaretIndexR = layout.WordEnd(sb, hit);
            return;
        }

        ent.TextboxSelectionAnchorR = originalWordStart;
        ent.TextboxCaretIndexR = originalWordEnd;
    }

    private static void HandleFocusGained(EntMut ent, StringBuilder sb)
    {
        if (ent.TextboxWasFocusedR)
            return;

        ent.TextboxFocusStartR = DateTime.UtcNow;
        ent.TextboxWasFocusedR = true;

        if (ent.IsPressedR)
            return;

        ent.TextboxCaretIndexR = sb.Length;
        ent.TextboxSelectionAnchorR = sb.Length;
    }

    private void HandleCaretNavigation(EntMut ent, StringBuilder sb, bool shift, bool ctrl)
    {
        void MoveCaret(int newCaret)
        {
            ent.TextboxCaretIndexR = newCaret;

            if (!shift)
                ent.TextboxSelectionAnchorR = newCaret;
        }

        if (keyboard.IsKeyPressedRepeated(Keys.Left))
            MoveCaret(ctrl ? layout.PrevWord(sb, ent.TextboxCaretIndexR) : Math.Max(0, ent.TextboxCaretIndexR - 1));

        if (keyboard.IsKeyPressedRepeated(Keys.Right))
            MoveCaret(ctrl ? layout.NextWord(sb, ent.TextboxCaretIndexR) : Math.Min(sb.Length, ent.TextboxCaretIndexR + 1));

        if (keyboard.IsKeyPressed(Keys.Home))
            MoveCaret(0);

        if (keyboard.IsKeyPressed(Keys.End))
            MoveCaret(sb.Length);

        if (ctrl && keyboard.IsKeyPressed(Keys.A))
        {
            ent.TextboxSelectionAnchorR = 0;
            ent.TextboxCaretIndexR = sb.Length;
        }
    }

    private bool HandleDeletion(EntMut ent, StringBuilder sb, bool ctrl)
    {
        bool modified = false;

        if (keyboard.IsKeyPressedRepeated(Keys.Backspace))
            modified |= BackspaceStep(ent, sb, ctrl);

        if (keyboard.IsKeyPressedRepeated(Keys.Delete))
            modified |= DeleteStep(ent, sb, ctrl);

        return modified;
    }

    private bool BackspaceStep(EntMut ent, StringBuilder sb, bool ctrl)
    {
        if (layout.HasSelection(ent))
        {
            DeleteSelection(ent, sb);
            return true;
        }

        if (ent.TextboxCaretIndexR == 0)
            return false;

        int removeFrom = ctrl ? layout.PrevWord(sb, ent.TextboxCaretIndexR) : ent.TextboxCaretIndexR - 1;
        sb.Remove(removeFrom, ent.TextboxCaretIndexR - removeFrom);
        ent.TextboxCaretIndexR = removeFrom;
        ent.TextboxSelectionAnchorR = removeFrom;
        return true;
    }

    private bool DeleteStep(EntMut ent, StringBuilder sb, bool ctrl)
    {
        if (layout.HasSelection(ent))
        {
            DeleteSelection(ent, sb);
            return true;
        }

        if (ent.TextboxCaretIndexR >= sb.Length)
            return false;

        int removeTo = ctrl ? layout.NextWord(sb, ent.TextboxCaretIndexR) : ent.TextboxCaretIndexR + 1;
        sb.Remove(ent.TextboxCaretIndexR, removeTo - ent.TextboxCaretIndexR);
        return true;
    }

    private bool HandlePaste(EntMut ent, StringBuilder sb, bool ctrl)
    {
        if (!ctrl || !keyboard.IsKeyPressed(Keys.V))
            return false;

        string clipboard = input.Clipboard;

        if (layout.HasSelection(ent))
            DeleteSelection(ent, sb);

        sb.Insert(ent.TextboxCaretIndexR, clipboard);
        ent.TextboxCaretIndexR += clipboard.Length;
        ent.TextboxSelectionAnchorR = ent.TextboxCaretIndexR;
        return true;
    }

    private bool HandleCharacterInput(EntMut ent, StringBuilder sb, bool ctrl)
    {
        if (ctrl || keyboard.Text.Count == 0)
            return false;

        if (layout.HasSelection(ent))
            DeleteSelection(ent, sb);

        Span<char> buf = stackalloc char[2];

        foreach (var rune in keyboard.Text)
        {
            int length = rune.EncodeToUtf16(buf);
            sb.Insert(ent.TextboxCaretIndexR, buf[..length]);
            ent.TextboxCaretIndexR += length;
        }

        ent.TextboxSelectionAnchorR = ent.TextboxCaretIndexR;
        return true;
    }

    private void DeleteSelection(EntMut ent, StringBuilder sb)
    {
        int start = layout.SelectionStart(ent, sb);
        int end = layout.SelectionEnd(ent, sb);
        sb.Remove(start, end - start);
        ent.TextboxCaretIndexR = start;
        ent.TextboxSelectionAnchorR = start;
    }

    private static void FinalizeModification(EntMut ent, StringBuilder sb)
    {
        EnforceMaxLength(ent, sb);
        ent.TextboxCaretIndexR = Math.Clamp(ent.TextboxCaretIndexR, 0, sb.Length);
        ent.TextboxSelectionAnchorR = Math.Clamp(ent.TextboxSelectionAnchorR, 0, sb.Length);
        ent.TextboxOnTextUpdatedFV.Resolve()?.Invoke();
    }

    private static void EnforceMaxLength(EntMut ent, StringBuilder sb)
    {
        int max = ent.TextboxMaxLengthFV.Resolve();

        if (max > 0 && sb.Length > max)
            sb.Length = max;
    }
}
