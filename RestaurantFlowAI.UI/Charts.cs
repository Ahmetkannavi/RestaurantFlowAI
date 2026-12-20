using System.Drawing.Drawing2D;
using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class SalesChart : Card
{
    private IReadOnlyList<DailySales> days = [];
    private int cursor = -1;
    private int pointerDay = -1;
    private const int MarginX = 48;

    public SalesChart() : base("Son 7 Günün Satışları")
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleRole = AccessibleRole.Chart;
    }

    public void Display(IReadOnlyList<DailySales> sales)
    {
        days = sales;
        AccessibleDescription = string.Join(", ", days.Select(DayLabel));
        Invalidate();
    }

    private static string DayLabel(DailySales day) =>
        day.Day.ToString("dd MMM", Turkish) + "   " + Money(day.Revenue);

    protected override bool IsInputKey(Keys key) => key is Keys.Left or Keys.Right || base.IsInputKey(key);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (days.Count == 0 || e.KeyCode is not (Keys.Left or Keys.Right)) return;
        cursor = Math.Clamp(cursor + (e.KeyCode == Keys.Left ? -1 : 1), 0, days.Count - 1);
        e.Handled = true;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus();
        pointerDay = -1;
        SelectDay(e.Location);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SelectDay(e.Location);
    }

    private void SelectDay(Point point)
    {
        if (days.Count == 0 || point.Y < this.Px(48)) return;
        var x = (point.X - this.Px(MarginX)) / (double)Math.Max(1, Width - 2 * this.Px(MarginX));
        int day = Math.Clamp((int)Math.Round(x * (days.Count - 1)), 0, days.Count - 1);
        // Sabit imleçten gelen yinelenen iletiler klavyeyle seçilen günü değiştirmesin.
        if (pointerDay == day) return;
        pointerDay = day;
        cursor = day;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        pointerDay = -1;
        if (!Focused) cursor = -1;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (cursor < 0) cursor = days.Count - 1;
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        cursor = -1;
        Invalidate();
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        base.DrawContent(g, w, h);
        if (days.Count == 0) return;
        var peak = days.Max(d => d.Revenue);
        float step = (w - MarginX * 2) / (days.Count - 1);
        bool showAmounts = peak > 0 && g.MeasureString(Money(peak), Small).Width <= step - 3;
        float baseline = h - (showAmounts ? 66 : 46);
        float plot = baseline - 74;
        using var grid = new Pen(Border) { DashPattern = [4, 4] };
        using var line = new Pen(Accent, 2.5f) { LineJoin = LineJoin.Round };
        using var red = new SolidBrush(Accent);
        for (int i = 0; i < 4; i++)
        {
            var y = baseline - plot * i / 3;
            g.DrawLine(grid, 24, y, w - 24, y);
        }
        var points = days.Select((d, i) => new PointF(MarginX + i * step,
            baseline - (peak > 0 ? (float)(d.Revenue / peak) * plot : 0))).ToArray();
        if (peak > 0)
        {
            using var tint = new SolidBrush(Color.FromArgb(14, Accent));
            g.FillPolygon(tint, [..points, new PointF(points[^1].X, baseline), new PointF(MarginX, baseline)]);
        }
        g.DrawLines(line, points);
        for (int i = 0; i < points.Length; i++)
        {
            var x = points[i].X;
            var y = points[i].Y;
            var active = i == cursor;
            if (active) g.DrawLine(grid, x, y, x, baseline);
            g.FillEllipse(active ? red : Brushes.White, x - 4, y - 4, 8, 8);
            g.DrawEllipse(line, x - 4, y - 4, 8, 8);
            g.Write(days[i].Day.ToString("dd MMM", Turkish), i == points.Length - 1 || active ? Caption : Small,
                i == points.Length - 1 || active ? Accent : Muted, x - 30, h - 36, 60, 24, StringAlignment.Center);
            if (showAmounts)
                g.Write(Money(days[i].Revenue), Small, Ink, x - step / 2, h - 55, step, 20, StringAlignment.Center);
        }
        if (peak == 0)
            g.Write("Son 7 günde ödeme alınmadı.", Body, Muted, 12, baseline - plot / 2 - 15, w - 24, 30, StringAlignment.Center);
        var info = cursor >= 0 ? DayLabel(days[cursor]) : peak > 0 && !showAmounts ? $"En yüksek   {Money(peak)}" : "Günlük ciro";
        bool needsRow = g.MeasureString(info, Small).Width > w - 231;
        g.Write(info, Small, cursor >= 0 ? Accent : Muted, needsRow ? 20 : 211, needsRow ? 38 : 12,
            w - (needsRow ? 40 : 231), 28, StringAlignment.Far);
        if (Focused)
            g.Box(new RectangleF(4, 4, w - 8, h - 8), Color.Transparent, 10, Accent, 2);
    }
}

internal sealed class TableSummary : Card
{
    private int free, occupied;
    public TableSummary() : base("Masa Durumu") { AccessibleRole = AccessibleRole.Chart; }

    public void Display(int available, int busy)
    {
        free = available;
        occupied = busy;
        AccessibleDescription = $"{free} boş masa, {occupied} dolu masa.";
        Invalidate();
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        base.DrawContent(g, w, h);
        var total = free + occupied;
        if (total == 0)
        {
            Empty(g, Symbol.Table, "Etkin masa yok", "Etkin masalar burada görünecek.", w, (h + 42) / 2);
            return;
        }

        float center = (h + 36) / 2;
        float diameter = Math.Min(Math.Min(h - 92, w * .39f), 196);
        float left = w * .27f;
        var bounds = new RectangleF(left - diameter / 2, center - diameter / 2, diameter, diameter);
        using var track = new Pen(Ink, diameter * .11f);
        using var busy = new Pen(Accent, track.Width);
        g.DrawEllipse(track, bounds);
        if (occupied > 0) g.DrawArc(busy, bounds, -90, 360f * occupied / total);
        g.Write(Count(total), diameter > 132 ? Large : Number, Ink, 0, center - 30, 2 * left, 42, StringAlignment.Center);
        g.Write("Masa", Small, Muted, 0, center + 9, 2 * left, 20, StringAlignment.Center);

        float x = .56f * w;
        using var rule = new Pen(Border);
        g.DrawLine(rule, x, center, w - 20, center);
        Legend(center - 26, Ink, "Boş", free);
        Legend(center + 26, Accent, "Dolu", occupied);

        void Legend(float y, Color color, string label, int count)
        {
            g.Box(new RectangleF(x, y - 5, 10, 10), color, 3);
            g.Write(label, Body, Ink, x + 18, y - 14, 46, 28);
            g.Write(Count(count), Brand, Ink, x + 62, y - 14, w - x - 82, 28, StringAlignment.Far);
        }
    }
}
