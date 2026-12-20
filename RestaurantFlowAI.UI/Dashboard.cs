using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class Dashboard : Panel
{
    private readonly Metric[] metrics =
    [
        new("Günlük Ciro", true), new("Ödenen Sipariş"), new("Aktif Sipariş"), new("Ortalama Tutar")
    ];
    private readonly SalesChart chart = new();
    private readonly TableSummary tables = new();
    private readonly ListSection orders = new("Son Siparişler", Symbol.Receipt, "Henüz sipariş yok",
        "Oluşturulan siparişler burada görünecek.", ("Sipariş", 15), ("Masa", 15),
        ("Açılış", 19), ("Durum", 22), ("Tutar", 29));
    private readonly ListSection sellers = new("Çok Satan Ürünler", Symbol.Coffee, "Bugün henüz satış yok",
        "Ödemesi alınan ürünler burada görünecek.", ("Ürün", 71), ("Adet", 29));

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
        metrics[3].Display(Money(data.AverageBill));
        chart.Display(data.LastSevenDays);
        tables.Display(data.AvailableTables, data.OccupiedTables);
        orders.Display(data.RecentOrders.Select(o => new object[]
        {
            $"#{o.Id}", $"Masa {o.TableNumber}", o.CreatedAtLocal.ToString("dd MMM HH:mm", Turkish), o.StatusLabel, Money(o.Total)
        }));
        orders.MarkStatuses(data.RecentOrders);
        sellers.DisplaySales(data.BestSellers);
        Loaded = true;
        PerformLayout();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (metrics == null || Width < 1 || Height < 1) return;
        int gap = this.Px(Width < this.Px(900) ? 12 : Gap);
        int card = Math.Clamp(Height * 18 / 100, this.Px(80), this.Px(128));
        int top = card + gap;
        int minimum = Math.Max(orders.MinimumContentHeight, sellers.MinimumContentHeight);
        int middle = Math.Max(this.Px(160), Math.Min(Height * 41 / 100, Height - top - gap - minimum));
        int bottom = top + middle + gap;
        int height = Math.Max(Height, bottom + minimum);
        int width = Width - (height > Height ? SystemInformation.VerticalScrollBarWidth + gap / 2 : 0);
        int left = (width - gap) * 65 / 100;
        int right = width - gap - left;
        var offset = AutoScrollPosition;
        for (int i = 0; i < metrics.Length; i++)
        {
            int x = i * (width + gap) / 4;
            int end = (i + 1) * (width + gap) / 4 - gap;
            metrics[i].SetBounds(offset.X + x, offset.Y, end - x, card);
        }
        chart.SetBounds(offset.X, offset.Y + top, left, middle);
        tables.SetBounds(offset.X + left + gap, offset.Y + top, right, middle);
        orders.SetBounds(offset.X, offset.Y + bottom, left, height - bottom);
        sellers.SetBounds(offset.X + left + gap, offset.Y + bottom, right, height - bottom);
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
        g.Write(Text, Section, Ink, 20, 8, w - 32, 28);

    protected static void Empty(Graphics g, Symbol symbol, string heading, string detail, float width, float center)
    {
        g.Box(new RectangleF(width / 2 - 24, center - 54, 48, 48), Quiet, 24);
        g.IconAt(symbol, SoftInk, width / 2 - 12, center - 42, 24);
        g.Write(heading, Strong, Ink, 6, center, width - 12, 24, StringAlignment.Center);
        g.Write(detail, Small, Muted, 6, center + 23, width - 12, 22, StringAlignment.Center);
    }
}

internal sealed class Metric : Card
{
    private readonly bool highlighted;
    private string value = "";

    public Metric(string title, bool highlighted = false) : base(title)
    {
        this.highlighted = highlighted;
        AccessibleRole = AccessibleRole.StaticText;
    }

    public void Display(string text)
    {
        value = text;
        AccessibleName = $"{Text}, {value}";
        Invalidate();
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        float pad = w < 200 ? 12 : 18;
        float width = w - 2 * pad;
        g.Box(new RectangleF(4, 2, w - 8, 5), highlighted ? Accent : Border, 4);
        g.Write(Text, w < 180 ? Small : Body, Muted, pad, h * .27f - 12, width, 24);
        float measured = g.MeasureString(value, Large).Width;
        using var fitted = measured > width
            ? new Font(Large.FontFamily, Large.Size * width / measured, Large.Style, GraphicsUnit.Pixel) : null;
        g.Write(value, fitted ?? Large, highlighted ? Accent : Ink, pad, h * .64f - 23, width, 46);
    }
}

internal sealed class ListSection : Card
{
    private const int GridTop = 40, GridHeader = 28, GridBottom = 5;
    private readonly RecordGrid grid;
    private readonly Symbol symbol;
    private readonly string emptyTitle, description;
    private IReadOnlyList<BestSeller> sales = [];
    private bool Products => symbol == Symbol.Coffee;
    public int MinimumContentHeight => this.Px(Math.Max(176, GridTop + GridBottom + 3 +
        (Products ? 32 * grid.RowCount : GridHeader + grid.RowCount * RecordGrid.RowSize)));

    public ListSection(string title, Symbol icon, string empty, string detail,
        params (string Title, int Weight)[] columns) : base(title)
    {
        symbol = icon;
        emptyTitle = empty;
        description = detail;
        grid = new RecordGrid(title, columns);
        grid.Columns[^1].DefaultCellStyle.Font = GridHeading;
        if (Products)
        {
            grid.ColumnHeadersVisible = false;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
            grid.RowPostPaint += DrawSalesBar;
        }
        Controls.Add(grid);
    }

    public void DisplaySales(IReadOnlyList<BestSeller> items)
    {
        sales = items;
        Display(items.Select(s => new object[] { s.Name, Count(s.Quantity) }));
    }

    private void DrawSalesBar(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        if (e.RowIndex >= sales.Count || sales[0].Quantity <= 0) return;
        var row = e.RowBounds;
        int inset = this.Px(6);
        int width = row.Width - 2 * inset;
        if (width <= 0) return;
        var bar = new Rectangle(row.Left + inset, row.Bottom - this.Px(7), width, this.Px(5));
        using var track = new SolidBrush(Quiet);
        using var fill = new SolidBrush(Color.FromArgb(Math.Max(128, 255 - e.RowIndex * 40), Accent));
        e.Graphics.FillRectangle(track, bar);
        // Servis ürünleri satış adedine göre azalan sırada verir.
        bar.Width = (int)Math.Round(width * (double)sales[e.RowIndex].Quantity / sales[0].Quantity);
        e.Graphics.FillRectangle(fill, bar);
    }

    public void MarkStatuses(IReadOnlyList<OrderDto> recent)
    {
        for (int i = 0; i < recent.Count; i++)
        {
            var style = grid[3, i].Style;
            style.Font = GridHeading;
            style.ForeColor = recent[i].Status switch
            {
                OrderStatus.Ready => Color.FromArgb(19, 105, 74),
                OrderStatus.Preparing => Color.FromArgb(135, 78, 6),
                OrderStatus.Cancelled => Accent,
                OrderStatus.Paid => Muted,
                _ => Ink
            };
        }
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
        int gap = this.Px(Width < this.Px(500) ? 10 : 16);
        int height = Height - top - this.Px(GridBottom);
        grid.ColumnHeadersHeight = this.Px(GridHeader);
        if (!Products) grid.Columns[2].Visible = Width >= this.Px(620);
        grid.Visible = !Products || grid.RowCount > 0;
        grid.SetBounds(gap, top, Width - gap * 2, grid.RowCount == 0 ? grid.ColumnHeadersHeight : height);
        if (grid.RowCount == 0) return;
        int row = (height - (Products ? 0 : grid.ColumnHeadersHeight)) / grid.RowCount;
        if (Products) grid.DefaultCellStyle.Padding = new Padding(this.Px(6), 0, this.Px(6), this.Px(11));
        foreach (DataGridViewRow item in grid.Rows)
            item.Height = Math.Clamp(row, this.Px(Products ? 32 : RecordGrid.RowSize), this.Px(Products ? 50 : 40));
    }

    protected override void DrawContent(Graphics g, float w, float h)
    {
        base.DrawContent(g, w, h);
        if (grid.RowCount == 0)
            Empty(g, symbol, emptyTitle, w < 275 || h < 190 ? "" : description, w, (h + (Products ? 44 : 76)) / 2);
    }
}
