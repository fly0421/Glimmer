using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Glimmer.Services;

/// <summary>Shared visual palette for the tray's native popup menus.</summary>
internal sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
{
    private readonly UiPalette _palette;
    private Color Surface => ColorTranslator.FromHtml(_palette.Card);
    private Color Border => ColorTranslator.FromHtml(_palette.ChipLine);
    private Color Accent => ColorTranslator.FromHtml(_palette.Accent);

    public TrayMenuRenderer(UiPalette palette) : base(new ProfessionalColorTable())
    {
        _palette = palette;
        RoundedEdges = false;
    }

    public static Bitmap Icon(string glyph, Color? color = null)
    {
        var bitmap = new Bitmap(20, 20);
        using var graphics = Graphics.FromImage(bitmap);
        using var font = new Font("Segoe MDL2 Assets", 11, FontStyle.Regular, GraphicsUnit.Point);
        using var brush = new SolidBrush(color ?? Color.FromArgb(169, 158, 255));
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString(glyph, font, brush, new RectangleF(0, 0, 20, 20), format);
        return bitmap;
    }

    private static GraphicsPath Round(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int size = radius * 2;
        path.AddArc(rect.Left, rect.Top, size, size, 180, 90);
        path.AddArc(rect.Right - size, rect.Top, size, size, 270, 90);
        path.AddArc(rect.Right - size, rect.Bottom - size, size, size, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - size, size, size, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.Clear(Surface);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        var rect = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using var path = Round(rect, 10);
        using var pen = new Pen(Border);
        var state = e.Graphics.Save();
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawPath(pen, path);
        e.Graphics.Restore(state);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected && !(e.Item is ToolStripMenuItem mi && mi.Pressed)) return;
        using var path = Round(new Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 2), 7);
        using var brush = new SolidBrush(ColorTranslator.FromHtml(_palette.ChipHover));
        var state = e.Graphics.Save();
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillPath(brush, path);
        e.Graphics.Restore(state);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = ColorTranslator.FromHtml(e.Item.Enabled ? _palette.Text : _palette.SubText);
        if (e.Item.Tag is string tag && tag == "exit") e.TextColor = ColorTranslator.FromHtml(_palette.IsDark ? "#F597A3" : "#B4233D");
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Accent;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle;
        using var pen = new Pen(Accent, 2);
        var state = e.Graphics.Save();
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawLines(pen, new[] { new Point(r.Left + 3, r.Top + 8), new Point(r.Left + 6, r.Top + 11), new Point(r.Left + 12, r.Top + 4) });
        e.Graphics.Restore(state);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(ColorTranslator.FromHtml(_palette.Line));
        e.Graphics.DrawLine(pen, 12, e.Item.Height / 2, e.Item.Width - 12, e.Item.Height / 2);
    }

    public static void ApplyPalette(ToolStripDropDown menu, UiPalette palette)
    {
        menu.Renderer = new TrayMenuRenderer(palette);
        menu.BackColor = ColorTranslator.FromHtml(palette.Card);
        menu.ForeColor = ColorTranslator.FromHtml(palette.Text);
        foreach (ToolStripItem item in menu.Items)
        {
            if (item is ToolStripMenuItem child && child.HasDropDownItems) ApplyPalette(child.DropDown, palette);
        }
        menu.Invalidate(true);
    }

    public static void Style(ToolStripDropDown menu)
    {
        menu.Renderer = new TrayMenuRenderer(UiPaletteCatalog.Get(Glimmer.Models.UiTheme.Dark));
        menu.BackColor = Color.FromArgb(23, 26, 33);
        menu.ForeColor = Color.FromArgb(231, 234, 244);
        menu.Font = new Font("Microsoft YaHei UI", 9.5f);
        menu.Padding = new Padding(7);
        menu.DropShadowEnabled = true;
        menu.SizeChanged += (_, _) =>
        {
            using var path = Round(new Rectangle(0, 0, menu.Width, menu.Height), 10);
            var previous = menu.Region;
            menu.Region = new Region(path);
            previous?.Dispose();
        };
        foreach (ToolStripItem item in menu.Items)
        {
            item.Padding = new Padding(5, 7, 8, 7);
            if (item is ToolStripMenuItem child && child.HasDropDownItems) Style(child.DropDown);
        }
    }
}
