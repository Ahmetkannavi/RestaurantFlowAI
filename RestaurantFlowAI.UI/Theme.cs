using System.Drawing.Drawing2D;
using System.Globalization;

namespace RestaurantFlowAI.UI;

internal static class Theme
{
    public static readonly Color Canvas = Color.FromArgb(0xFA, 0xFA, 0xFA);
    public static readonly Color Paper = Color.White;
    public static readonly Color Ink = Color.FromArgb(32, 32, 32);
    public static readonly Color Accent = Color.FromArgb(185, 28, 28);
    public static readonly Color Quiet = Color.WhiteSmoke;
    public static readonly Color Border = Color.FromArgb(229, 229, 229);
    public static readonly Color Muted = Color.FromArgb(115, 115, 115);
    public static readonly Color OnDark = Color.FromArgb(190, 190, 190);
    public static readonly Color DarkHover = Color.FromArgb(55, 55, 55);
    public static readonly Color DarkRule = Color.FromArgb(65, 65, 65);
    public const int Gap = 16, Inset = 24, Radius = 12, ButtonHeight = 44;
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Money(decimal amount) => amount.ToString("C2", Turkish);
    public static string Count(long count) => count.ToString("N0", Turkish);

    // Çizim yazı tipleri tek UI iş parçacığında uygulama boyunca paylaşılır.
    private static Font Face(float px, bool bold = false) =>
        new("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

    public static readonly Font Small = Face(13), Body = Face(15), Strong = Face(15, true),
        Caption = Face(12, true), Section = Face(17, true), Brand = Face(19, true),
        Title = Face(28, true), Number = Face(30, true), Large = Face(38, true);
    public static readonly Font FieldFont = new("Segoe UI", 10.5f);
    public static readonly Font GridHeading = new("Segoe UI", 10, FontStyle.Bold);

    public static float ScaleFactor(this Control view) => view.DeviceDpi / 96f;
    public static int Px(this Control view, int logical) => view.LogicalToDeviceUnits(logical);

    public static (float Width, float Height) Prepare(this Graphics g, Control view)
    {
        var scale = view.ScaleFactor();
        g.PageUnit = GraphicsUnit.Pixel;
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        return (view.ClientSize.Width / scale, view.ClientSize.Height / scale);
    }

    public static void Box(this Graphics g, RectangleF area, Color fill, float radius, Color? edge = null, float stroke = 1)
    {
        if (area.Width <= 0 || area.Height <= 0) return;
        using var path = new GraphicsPath();
        path.AddRoundedRectangle(area, new SizeF(radius, radius));
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (edge is not Color color) return;
        using var pen = new Pen(color, stroke);
        g.DrawPath(pen, path);
    }

    public static void Write(this Graphics g, string text, Font font, Color color,
        float x, float y, float width, float height, StringAlignment align = StringAlignment.Near)
    {
        if (width <= 0 || height <= 0) return;
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = align, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(text, font, brush, new RectangleF(x, y, width, height), format);
    }
}
