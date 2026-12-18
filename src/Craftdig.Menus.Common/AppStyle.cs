namespace Craftdig;

[App]
public class AppStyle(
    RootUi ui,
    AppMenuTextures menuTextures,
    AppMonocraft monocraft)
{
    private readonly Texture arrowTexture = menuTextures["MenuArrow"];
    private readonly Texture slotTexture = menuTextures["MenuSlot"];
    private readonly Texture buttonTexture = menuTextures["MenuButton"];
    private readonly Texture backgroundTexture = menuTextures["MenuBackground"];

    public Texture ArrowTexture => arrowTexture;
    public Texture SlotTexture => slotTexture;
    public Texture ButtonTexture => buttonTexture;
    public Texture BackgroundTexture => backgroundTexture;

    public int FontSize => 36;
    public int FontSizeTitle => 180;

    public float ItemSpacingXS => 4;
    public float ItemSpacingS => 8;
    public float ItemSpacing => 16;
    public float ItemSpacingL => 24;
    public float ItemSpacingXL => 32;
    public float ItemSpacingXXL => 48;
    public float ItemHeight => 80;
    public float ItemWidth => 320;
    public float ItemWidthL => 512;
    public float BarHeight => 192;
    public float SlotSize => 72;
    public float ScrollStep => 65;

    public Vec2 Horizontal => (1, 0);
    public Vec2 Vertical => (0, 1);

    public Vec4 BoardColor => (0.77f, 0.77f, 0.77f, 1);

    public Vec4 TextColor => (1, 1, 1, 1);
    public Vec4 TextColorDark => (0.25f, 0.25f, 0.25f, 1);
    public Vec4 TextShadowColor => (0, 0, 0, 0.5f);
    public Vec4 TextColorFaint => (0.5f, 0.5f, 0.5f, 1);
    public Vec4 SlotColor => (0.55f, 0.55f, 0.55f, 1);
    public Vec4 ButtonColor => (1, 1, 1, 1);
    public Vec4 ButtonColorDisabled => (0.4f, 0.4f, 0.4f, 1);
    public Vec4 ButtonColorHovered => (1, 0.7f, 1, 1);
    public Vec4 TooltipColor => (0.5f, 0.28f, 1, 1);

    public Vec2 TextureScale => (0.25f, 0.25f);
    public Font Font => monocraft.Font;

    public void Text(EntMut ent) => ent.Mutate()
        .Tag(nameof(Text))
        .FontV(Font)
        .FontSizeV(FontSize)
        .FontPaddingV((ItemSpacingXS, 0, ItemSpacingXS, 0))
        .TextColorV(TextColor)
        .TextShadowOffsetV((ItemSpacingXS, ItemSpacingXS))
        .TextShadowColorV(TextShadowColor)
        .TextAlignmentSnapV(ItemSpacingXS)
        .TextGlyphAlignmentSnapV(ItemSpacingXS);

    public void Label(EntMut ent) => ent.Mutate()
        .Mutate(Text)
        .Tag(nameof(Label))
        .SizeTextRelativeV((1, 1))
        .SizeRelativeV((0, 0))
        .SizeAlignmentSnapV(ItemSpacingS)
        .TextAlignmentV(Alignment.Left);

    public void LabelDark(EntMut ent) => ent.Mutate()
        .Mutate(Label)
        .TextShadowOffsetV(default)
        .TextColorV(TextColorDark);

    public void InputItem(EntMut ent, Func<Vec4> colorF) => ent.Mutate()
        .SizeV((0, ItemHeight))
        .SizeRelativeV((1, 0))
        .IsSelectableV(true)
        .IsFocusableV(true)
        .Mutate(target =>
        {
            Node(target)
                .AlignmentV(Alignment.Top | Alignment.Left)
                .ColorF(colorF)
                .SizeV((ItemSpacingXS, 0))
                .SizeRelativeV((0, 1));

            Node(target)
                .AlignmentV(Alignment.Top | Alignment.Right)
                .ColorF(colorF)
                .SizeV((ItemSpacingXS, 0))
                .SizeRelativeV((0, 1));

            Node(target)
                .AlignmentV(Alignment.Top | Alignment.Left)
                .ColorF(colorF)
                .SizeV((0, ItemSpacingXS))
                .SizeRelativeV((1, 0));

            Node(target)
                .AlignmentV(Alignment.Bottom | Alignment.Left)
                .ColorF(colorF)
                .SizeV((0, ItemSpacingXS))
                .SizeRelativeV((1, 0));
        });

    public Vec4 ButtonBorderColor(EntMut ent)
    {
        if (ent.IsInputDisabledFV.Resolve())
            return (0.2f, 0.2f, 0.2f, 1f);

        if (ent.IsFocusedR || ent.IsHoveredR)
            return (1, 1, 1, 1);

        return (0, 0, 0, 1);
    }

    public Vec4 TextBoxBorderColor(EntMut ent) =>
        ent.IsFocusedR || ent.IsHoveredR ? (1, 1, 1, 1) : ButtonColorDisabled;

    public void Button(EntMut ent) => ent.Mutate()
        .Mutate(target => InputItem(target, () => ButtonBorderColor(target)))
        .Mutate(Text)
        .Mutate(PointingCursor)
        .Tag(nameof(Button))
        .OnUpdateF(() =>
        {
            if (ent.IsFocusedR && !ui.Focus.IsKeyboardNavigation && !ui.Focus.IsEditingText && ui.Input.Confirm.WasPressed)
                ent.OnPressFV.Resolve()?.Invoke();
        })
        .TextureV(ButtonTexture)
        .TextureSubSizeRelativeV(TextureScale)
        .TextureMarginV((ItemSpacingXS, ItemSpacingXS, ItemSpacingXS, ItemSpacingXS))
        .TextureColorF(() => ent.IsInputDisabledFV.Resolve() ? ButtonColorDisabled : ButtonColor);

    public void SelectorItem(EntMut ent) => ent.Mutate()
        .SizeV((0, ItemHeight))
        .SizeRelativeV((1, 0))
        .ColorF(() => ent.IsSelectedR ? (0, 0, 0, 1) : (0, 0, 0, 0))
        .OnUpdateF(() =>
        {
            if (ent.IsFocusedR && !ui.Focus.IsEditingText && ui.Input.Confirm.WasPressed)
                ent.OnDoubleClickFV.Resolve()?.Invoke();
        })
        .IsSelectableV(true)
        .IsFocusableV(true)
        .Mutate(target =>
        {
            Node(target)
                .Mutate(Border)
                .AlignmentV(Alignment.Top | Alignment.Left)
                .SizeV((ItemSpacingXS, 0))
                .SizeRelativeV((0, 1));

            Node(target)
                .Mutate(Border)
                .AlignmentV(Alignment.Top | Alignment.Right)
                .SizeV((ItemSpacingXS, 0))
                .SizeRelativeV((0, 1));

            Node(target)
                .Mutate(Border)
                .AlignmentV(Alignment.Top | Alignment.Left)
                .SizeV((0, ItemSpacingXS))
                .SizeRelativeV((1, 0));

            Node(target)
                .Mutate(Border)
                .AlignmentV(Alignment.Bottom | Alignment.Left)
                .SizeV((0, ItemSpacingXS))
                .SizeRelativeV((1, 0));

            void Border(EntMut x) => x.Mutate()
                .ColorF(() => ent.IsFocusedR ? (1, 1, 1, 1) : (0.5f, 0.5f, 0.5f, 1f))
                .IsDisabledF(() => !ent.IsSelectedR);
        });

    public void Form(EntMut ent) => ent.Mutate()
        .Mutate(VerticalList)
        .SizeV((ItemWidth * 2, 0))
        .InnerSpacingV(ItemSpacing)
        .AlignmentV(Alignment.Horizontal);

    public void Dialog(EntMut ent) => ent.Mutate()
        .Mutate(VerticalList)
        .SizeRelativeV((0, 0))
        .SizeInnerMaxRelativeV((1, 0))
        .SizeInnerSumRelativeV((0, 1))
        .InnerSpacingV(ItemSpacing)
        .AlignmentV(Alignment.Center);

    public void DialogButtons(EntMut ent) => ent.Mutate()
        .SizeRelativeV((0, 0))
        .SizeInnerMaxRelativeV(Vertical)
        .SizeInnerSumRelativeV((1, 0))
        .AlignmentV(Alignment.Horizontal)
        .InnerSpacingV(ItemSpacing)
        .InnerLayoutV(InnerLayout.HorizontalList);

    public void TopBar(EntMut ent) => ent.Mutate()
        .TextureV(ButtonTexture)
        .TextureSubSizeRelativeV(TextureScale)
        .TextureOriginRelativeV((0.5f, 0))
        .TextureAlignmentSnapV(1)
        .TextureColorV((0.6f, 0.6f, 0.6f, 1))
        .SizeRelativeV(Horizontal)
        .SizeV((0, BarHeight))
        .ColorV(BoardColor);

    public void BottomBar(EntMut ent) => ent.Mutate()
        .TextureV(ButtonTexture)
        .TextureSubSizeRelativeV(TextureScale)
        .TextureOriginRelativeV((0.5f, 0f))
        .TextureAlignmentSnapV(1)
        .TextureColorV((0.6f, 0.6f, 0.6f, 1))
        .SizeRelativeV(Horizontal)
        .SizeV((0, BarHeight))
        .AlignmentV(Alignment.Bottom)
        .AlignmentSnapV(ItemSpacingXS)
        .ColorV(BoardColor);

    public void MiddleBar(EntMut ent) => ent.Mutate()
        .SizeRelativeV((1, 1))
        .SizeV((0, -BarHeight * 2))
        .OffsetV((0, BarHeight));

    public void Darken(EntMut ent) => Node(ent)
        .SizeRelativeV((1, 1))
        .ColorV((0, 0, 0, 0.2f));

    public void ButtonBar(EntMut ent) => ent.Mutate()
        .Mutate(HorizontalList)
        .AlignmentV(Alignment.Center)
        .SizeInnerMaxRelativeV(Vertical)
        .InnerSpacingV(ItemSpacingL);

    public void ButtonRow(EntMut ent) => ent.Mutate()
        .SizeRelativeV(Horizontal)
        .SizeInnerMaxRelativeV(Vertical)
        .InnerSpacingV(ItemSpacing)
        .InnerLayoutV(InnerLayout.HorizontalList)
        .InnerSizingV(InnerSizing.HorizontalWeight);

    public void PointingCursor(EntMut ent) => ent.Mutate()
        .CursorF(() => ent.IsInputDisabledFV.Resolve() ? CursorShape.Default : CursorShape.Hand);

    public void VerticalList(EntMut ent) => ent.Mutate()
        .Tag(nameof(VerticalList))
        .InnerLayoutV(InnerLayout.VerticalList)
        .SizeInnerSumRelativeV(Vertical)
        .SizeRelativeV((0, 0));

    public void HorizontalList(EntMut ent) => ent.Mutate()
        .Tag(nameof(HorizontalList))
        .InnerLayoutV(InnerLayout.HorizontalList)
        .SizeInnerSumRelativeV(Horizontal)
        .SizeRelativeV((0, 0));
}
