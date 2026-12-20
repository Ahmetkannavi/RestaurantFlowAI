using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class Dashboard : Panel
{
    private readonly Metric[] metrics =
    [
        new("Günlük Ciro", Symbol.Wallet), new("Günlük Tamamlanan\nSiparişler", Symbol.Complete),
        new("Aktif Siparişler", Symbol.Active), new("Boş Masalar", Symbol.Empty),
        new("Dolu Masalar", Symbol.Occupied), new("Ortalama Sipariş\nTutarı", Symbol.Average)
    ];
    private readonly SalesChart chart = new();
    private readonly TableSummary tables = new();
    private readonly ListSection orders = new("Son Siparişler", Symbol.Receipt, "Henüz sipariş yok",
        "Oluşturulan siparişler burada görünecek.", ("Sipariş", 16), ("Masa", 14),
        ("Açılış", 24), ("Durum", 23), ("Tutar", 23));
    private readonly ListSection sellers = new("En Çok Satan Ürünler", Symbol.Coffee, "Bugün henüz satış yok",
        "Ödemesi alınan ürünler burada görünecek.", ("Ürün", 70), ("Adet", 30));

    public bool Loaded { get; private set; }

    public Dashboard()
    {
        Name = "Dashboard";
        AccessibleName = "Günlük işletme özeti";
        DoubleBuffered = true;
        AutoScroll = true;
        Controls.AddRange(metrics);
        Controls.AddRange([chart, tables, orders, sellers]);
        for (int i = 0; i < Controls.Count; i++) Controls[i].TabIndex = i;
    }

    public void Bind(DashboardDto data)
    {
        metrics[0].Display(Money(data.Revenue));
        metrics[1].Display(Count(data.PaidCount));
        metrics[2].Display(Count(data.ActiveCount));
        metrics[3].Display(Count(data.AvailableTables));
        metrics[4].Display(Count(data.OccupiedTables));
        metrics[5].Display(Money(data.AverageBill));
        chart.Display(data.LastSevenDays);
        tables.Display(data.AvailableTables, data.OccupiedTables);
        orders.Display(data.RecentOrders.Select(o => new object[]
        {
            $"#{o.Id}", o.TableNumber, o.CreatedAtLocal.ToString("dd MMM HH:mm", Turkish), o.StatusLabel, Money(o.Total)
        }));
        sellers.Display(data.BestSellers.Select(s => new object[] { s.Name, Count(s.Quantity) }));
        Loaded = true;
        PerformLayout();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (metrics == null || Width < 1 || Height < 1) return;
        bool narrow = Width < this.Px(960);
        int gap = this.Px(narrow ? 12 : Gap);
        int columns = narrow ? 3 : 6;
        int card = this.Px(narrow ? 84 : 100);
        int top = (card + gap) * (6 / columns);
        int orderHeight = this.Px(orders.MinimumContentHeight);
        int sellerHeight = this.Px(sellers.MinimumContentHeight);
        int minHeight = top + (narrow
            ? this.Px(172) + orderHeight + sellerHeight + 2 * gap
            : this.Px(164) + Math.Max(orderHeight, sellerHeight) + gap);
        int height = Math.Max(Height, minHeight);
        int width = Width - (height > Height ? SystemInformation.VerticalScrollBarWidth + gap / 2 : 0);
        int left = (width - gap) * 61 / 100;
        int middle = narrow ? height - top - 2 * gap - orderHeight - sellerHeight
            : Math.Min((height - top - gap) * 46 / 100, height - top - gap - Math.Max(orderHeight, sellerHeight));
        var offset = AutoScrollPosition;
        for (int i = 0; i < metrics.Length; i++)
        {
            int column = i % columns;
            int x = column * (width + gap) / columns;
            int end = (column + 1) * (width + gap) / columns - gap;
            metrics[i].SetBounds(offset.X + x, offset.Y + i / columns * (card + gap), end - x, card);
        }
        int right = width - left - gap;
        chart.SetBounds(offset.X, offset.Y + top, left, middle);
        tables.SetBounds(offset.X + left + gap, offset.Y + top, right, middle);
        int bottom = top + middle + gap;
        if (narrow)
        {
            orders.SetBounds(offset.X, offset.Y + bottom, width, orderHeight);
            bottom += orderHeight + gap;
            sellers.SetBounds(offset.X, offset.Y + bottom, width, height - bottom);
        }
        else
        {
            orders.SetBounds(offset.X, offset.Y + bottom, left, height - bottom);
            sellers.SetBounds(offset.X + left + gap, offset.Y + bottom, right, height - bottom);
        }
        base.OnLayout(e);
    }
}

internal class Card : Panel
{
    protected Card(string title)
    {
        Text = AccessibleName = title;
        DoubleBuffered = ResizeRedraw = true;
        BackColor = Paper;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var size = g.Prepare(this);
        g.Clear(Canvas);
        g.Box(new RectangleF(1, 1, size.Width - 2, size.Height - 2), Paper, Radius, Border);
        DrawContent(g, size.Width, size.Height);
    }

    protected virtual void DrawContent(Graphics g, float w, float h) =>
        g.Write(Text, Section, Ink, 20, 12, w - 32, 28);

    protected static void Empty(Graphics g, Symbol symbol, string heading, string detail, float width, float center)
    {
        g.Box(new RectangleF(width / 2 - 20, center - 46, 40, 40), Quiet, 14);
        g.IconAt(symbol, Muted, width / 2 - 12, center - 38, 24);
        g.Write(heading, Strong, Ink, 6, center, width - 12, 24, StringAlignment.Center);
        g.Write(detail, Small, Muted, 6, center + 23, width - 12, 22, StringAlignment.Center);
    }
}

internal sealed class Metric : Card
{
    private readonly Symbol icon;
    private readonly ToolTip hint = new();
    private readonly string[] lines;
    private string value = "";

    public Metric(string title, Symbol symbol) : base(title.Replace('\n', ' '))
    {
        icon = symbol;
        lines = title.Split('\n');
        AccessibleRole = AccessibleRole.StaticText;
    }

    public void Display(string text)
    {
        value = text;
        AccessibleName = $"{Text}, {value}";
        hint.SetToolTip(this, AccessibleName);
        Invalidate();
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        float inset = w < 170 ? 12 : 16;
        float y = (h - 74) / 2;
        float width = w - inset * 2;
        g.Box(new RectangleF(w - inset - 28, y + 4, 28, 28), Quiet, 8);
        g.IconAt(icon, Accent, w - inset - 24, y + 8, 20);
        using var font = FitValue(g, value, Math.Max(1, width - 32));
        g.Write(value, font, Ink, inset, y, width - 32, 36);
        var label = w < 178 ? Small : Body;
        for (int i = 0; i < lines.Length; i++)
        {
            float measured = g.MeasureString(lines[i], label).Width;
            using var fittedLabel = measured > width
                ? new Font(label.FontFamily, Math.Max(10, label.Size * width / measured),
                    label.Style, GraphicsUnit.Pixel) : null;
            g.Write(lines[i], fittedLabel ?? label, Ink, inset, y + 38 + 17 * i, width, 17);
        }
    }

    private static Font FitValue(Graphics g, string text, float width)
    {
        float measured = g.MeasureString(text, Number).Width;
        float size = measured > width ? Math.Max(8, Number.Size * width / measured) : Number.Size;
        return new Font(Number.FontFamily, size, Number.Style, GraphicsUnit.Pixel);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) hint.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class ListSection : Card
{
    private const int GridTop = 46, GridHeader = 30, GridBottom = 12;
    private readonly RecordGrid grid;
    private readonly Symbol symbol;
    private readonly string emptyTitle, description;
    public int MinimumContentHeight => Math.Max(174, GridTop + GridHeader + GridBottom + grid.RowCount * RecordGrid.RowSize + 4);

    public ListSection(string title, Symbol icon, string empty, string detail,
        params (string Title, int Weight)[] columns) : base(title)
    {
        symbol = icon;
        emptyTitle = empty;
        description = detail;
        grid = new RecordGrid(title, columns);
        Controls.Add(grid);
    }

    public void Display(IEnumerable<object[]> rows)
    {
        grid.ShowRows(rows);
        AccessibleDescription = grid.RowCount == 0 ? emptyTitle : null;
        PerformLayout();
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (grid == null) return;
        int top = this.Px(GridTop);
        int gap = this.Px(16);
        grid.ColumnHeadersHeight = this.Px(GridHeader);
        grid.SetBounds(gap, top, Width - gap * 2,
            grid.RowCount == 0 ? grid.ColumnHeadersHeight : Height - top - this.Px(GridBottom));
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        base.DrawContent(g, w, h);
        if (symbol == Symbol.Coffee && w > 300)
            g.Write("Bugün", Small, Muted, w - 78, 12, 56, 28, StringAlignment.Far);
        if (grid.RowCount == 0)
            Empty(g, symbol, emptyTitle, w < 275 ? "" : description, w, (h + 72) / 2);
    }
}
