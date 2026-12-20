using System.Drawing.Drawing2D;
using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class SalesChart : Card
{
    private IReadOnlyList<DailySales> days = [];
    private int cursor = -1;
    private int pointerDay = -1;
    private const int AxisLeft = 76;
    private const int AxisRight = 26;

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
        var x = (point.X - this.Px(AxisLeft)) / (double)Math.Max(1, Width - this.Px(AxisLeft + AxisRight));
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
        var ceiling = AxisCeiling(peak);
        float step = (w - AxisLeft - AxisRight) / Math.Max(1, days.Count - 1);
        float baseline = h - 34;
        var info = cursor >= 0 ? DayLabel(days[cursor]) : "Günlük ciro (TL)";
        bool needsRow = g.MeasureString(info, Small).Width > w - 230;
        float plot = baseline - (needsRow ? 69 : 52);
        using var grid = new Pen(Border) { DashPattern = [4, 4] };
        using var line = new Pen(Accent, 2.5f) { LineJoin = LineJoin.Round };
        using var red = new SolidBrush(Accent);
        int ticks = peak == 0 ? 0 : 3;
        for (int i = 0; i <= ticks; i++)
        {
            var y = baseline - (ticks == 0 ? 0 : plot * i / ticks);
            var amount = ticks == 0 ? 0 : ceiling / ticks * i;
            g.DrawLine(grid, AxisLeft, y, w - AxisRight, y);
            g.Write(AxisLabel(amount), Small, Muted, 6, y - 10, AxisLeft - 16, 20, StringAlignment.Far);
        }
        var points = days.Select((d, i) => new PointF(AxisLeft + i * step,
            baseline - (ceiling > 0 ? (float)(d.Revenue / ceiling) * plot : 0))).ToArray();
        if (peak > 0 && points.Length > 1)
        {
            using var tint = new SolidBrush(Color.FromArgb(14, Accent));
            g.FillPolygon(tint, [..points, new PointF(points[^1].X, baseline), new PointF(AxisLeft, baseline)]);
        }
        if (points.Length > 1) g.DrawLines(line, points);
        for (int i = 0; i < points.Length; i++)
        {
            var x = points[i].X;
            var y = points[i].Y;
            var active = i == cursor;
            if (active) g.DrawLine(grid, x, y, x, baseline);
            g.FillEllipse(active ? red : Brushes.White, x - 4, y - 4, 8, 8);
            g.DrawEllipse(line, x - 4, y - 4, 8, 8);
            var date = days[i].Day.ToString(step >= 48 ? "dd MMM" : "dd.MM", Turkish);
            var labelWidth = Math.Min(54, step);
            g.Write(date, i == points.Length - 1 || active ? Caption : Small,
                i == points.Length - 1 || active ? Accent : Muted, x - labelWidth / 2, h - 31,
                labelWidth, 23, StringAlignment.Center);
        }
        if (peak == 0)
            g.Write("Son 7 günde ödeme alınmadı.", Body, Muted, 12, baseline - plot / 2 - 15, w - 24, 30, StringAlignment.Center);
        g.Write(info, Small, cursor >= 0 ? Accent : Muted, needsRow ? 20 : 211, needsRow ? 37 : 12,
            w - (needsRow ? 40 : 231), 25, StringAlignment.Far);
        if (Focused)
            g.Box(new RectangleF(4, 4, w - 8, h - 8), Color.Transparent, 10, Accent, 2);
    }

    private static decimal AxisCeiling(decimal peak)
    {
        if (peak <= 0) return 0;
        decimal step = peak / 3m;
        decimal unit = 0.01m;
        while (step / unit >= 10m) unit *= 10m;
        foreach (decimal factor in new[] { 1m, 1.5m, 2m, 2.5m, 4m, 5m, 7.5m, 10m })
        {
            var spacing = unit * factor;
            if (spacing < step) continue;
            return spacing <= decimal.MaxValue / 3m ? spacing * 3m : peak;
        }
        return peak;
    }

    private static string AxisLabel(decimal amount)
    {
        if (amount >= 1_000_000_000_000m) return (amount / 1_000_000_000_000m).ToString("0.##", Turkish) + " tr";
        if (amount >= 1_000_000_000m) return (amount / 1_000_000_000m).ToString("0.##", Turkish) + " mlr";
        if (amount >= 1_000_000m) return (amount / 1_000_000m).ToString("0.##", Turkish) + " mn";
        if (amount >= 1_000m) return (amount / 1_000m).ToString("0.##", Turkish) + " bin";
        return amount.ToString("0.##", Turkish);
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
