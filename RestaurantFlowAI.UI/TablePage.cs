using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class TablePage : ManagementPage
{
    private const string OccupiedInfo = "Masa numarası ve kapasite değiştirilebilir. Açık sipariş açılıştaki masa numarasıyla saklanır.";
    private readonly ActionButton release = new("Masayı Boşalt", Symbol.Receipt, ActionStyle.Secondary)
        { Name = "ReleaseTable", Visible = false, TabIndex = 10 };
    private readonly ITableService tables;
    private readonly IOrderService orders;
    private readonly Func<Task> refreshDashboard;
    private readonly Action<int> openPayment;
    private readonly ComboBox filter = Choice("TableFilter", "Masa durumu",
        "Tüm masalar", "Aktif masalar", "Boş masalar", "Dolu masalar", "Pasif masalar");
    private readonly FlowLayoutPanel cards = new() { Name = "Cards", AutoScroll = true, BackColor = Canvas };
    private readonly Label empty = new() { Text = "Bu durumda masa yok.", Font = FieldFont, TextAlign = ContentAlignment.MiddleCenter };
    private IReadOnlyList<TableDto> rows = [];
    private TableTile? selected;
    private int? preferredId;
    private bool rendering;

    public TablePage(ITableService tables, IOrderService orders, Func<Task> refreshDashboard, Action<int> openPayment) : base("TablePage", "Masa Yönetimi")
    {
        this.tables = tables;
        this.orders = orders;
        this.refreshDashboard = refreshDashboard;
        this.openPayment = openPayment;
        AddButton.Text = "Yeni Masa";
        filter.TabIndex = 0;
        cards.TabIndex = 5;
        Summary.Name = "TableSummary";
        Controls.AddRange([filter, cards, release]);
        release.Click += async (_, _) => await ReleaseAsync();
        filter.SelectedIndexChanged += (_, _) => Display(resetScroll: true);
        AddButton.Click += async (_, _) => await EditAsync(null);
        EditButton.Click += async (_, _) => await EditAsync(selected?.Item);
        DeleteButton.Click += async (_, _) =>
        {
            if (selected?.Item is { } t)
                await ChangeAsync($"Masa {t.TableNumber} silinsin mi?", true, () => tables.Delete(t.Id));
        };
        Toggle.Click += async (_, _) =>
        {
            if (selected?.Item is { } t)
                await ChangeAsync($"Masa {t.TableNumber} pasife alınsın mı?", t.IsActive,
                    () => tables.SetActive(t.Id, !t.IsActive));
        };
    }

    protected override Task AfterChangeAsync() => refreshDashboard();

    private async Task ReleaseAsync()
    {
        if (selected?.Item is not { ActiveOrderId: int orderId } table) return;
        release.Enabled = false;
        try
        {
            var order = await Task.Run(() => orders.ActiveForTable(table.Id));
            if (IsDisposed || !Visible || selected?.Item.Id != table.Id) return;
            if (order?.Id != orderId)
            {
                await ReloadAsync(result: order == null ? "Masa zaten boş." : "Açık sipariş değişti. Bilgiler güncellendi.");
                return;
            }

            string details = $"Sipariş #{order.Id} • {order.StatusLabel}\nÖdenmemiş tutar {Money(order.Total)}.";
            if (order.Status == OrderStatus.Ready)
            {
                openPayment(order.Id);
                return;
            }

            if (Feedback.Confirm(FindForm()!, details + "\n\nİptal onaylanırsa masa boşalır. Sipariş ve kalemleri geçmişte saklanır, ödeme kaydedilmez.",
                "Siparişi İptal Et"))
                await ReloadAsync(() => orders.CancelConfirmed(order), "Sipariş iptal edildi. Masa boşaldı.");
        }
        catch (Exception ex)
        {
            if (!IsDisposed) ShowReleaseNotice(Feedback.Error(ex), TaskDialogIcon.Warning);
        }
        finally
        {
            if (!IsDisposed) release.Enabled = true;
        }
    }

    private void ShowReleaseNotice(string text, TaskDialogIcon icon) =>
        TaskDialog.ShowDialog(FindForm()!, new TaskDialogPage
        {
            Caption = "RestaurantFlow AI",
            Heading = "Masayı Boşalt",
            Text = text,
            Icon = icon,
            AllowCancel = true,
            Buttons = { new TaskDialogButton("Tamam") }
        });

    protected override async Task ReadAsync()
    {
        rows = await Task.Run(tables.List);
        if (!IsDisposed) Display();
    }

    private void Display(bool resetScroll = false)
    {
        Point position = resetScroll ? Point.Empty : cards.AutoScrollPosition;
        int? previousSelection = preferredId;
        rendering = true;
        cards.SuspendLayout();
        try
        {
            cards.Controls.Remove(empty);
            while (cards.Controls.Count > 0) cards.Controls[0].Dispose();
            selected = null;
            Summary.Text = $"Toplam {rows.Count}     Boş {rows.Count(t => t.IsAvailable)}     Dolu {rows.Count(t => t.IsOccupied)}     Pasif {rows.Count(t => !t.IsActive)}";
            foreach (var t in rows)
            {
                if (!(filter.SelectedIndex switch
                {
                    1 => t.IsActive, 2 => t.IsAvailable, 3 => t.IsOccupied, 4 => !t.IsActive, _ => true
                })) continue;
                var tile = new TableTile(t) { TabIndex = cards.Controls.Count };
                tile.Click += (_, _) => SelectTile(tile);
                tile.Enter += (_, _) => { if (!rendering) SelectTile(tile); };
                cards.Controls.Add(tile);
                if (t.Id == previousSelection) selected = tile;
            }
            SelectTile(selected ?? cards.Controls.OfType<TableTile>().FirstOrDefault());
            if (selected == null) cards.Controls.Add(empty);
            SizeCards();
        }
        finally
        {
            cards.ResumeLayout(true);
            cards.AutoScrollPosition = new Point(-position.X, -position.Y);
            rendering = false;
        }
    }

    private void SelectTile(TableTile? tile)
    {
        selected?.Mark(false);
        selected = tile;
        tile?.Mark(true);
        var t = tile?.Item;
        preferredId = t?.Id;
        bool occupied = t?.IsOccupied == true;
        DescribeSelection(t == null || occupied ? "" : $"Masa {t.TableNumber} seçildi");
        SetActions(t != null, t?.IsActive == true);
        if (occupied) Toggle.Enabled = DeleteButton.Enabled = false;
        release.Visible = occupied;
        PerformLayout();
    }

    private async Task EditAsync(TableDto? table)
    {
        bool occupied = table?.IsOccupied == true;
        using var dialog = new EditDialog(table == null ? "Yeni Masa" : "Masa Düzenle", occupied ? OccupiedInfo : null);
        var number = dialog.Input("Number", "Masa numarası", table?.TableNumber.ToString() ?? "");
        var seats = dialog.Input("Seats", "Kapasite (kişi)", table?.Capacity.ToString() ?? "");
        int? target = table?.Id;
        if (!dialog.Submit(this, () =>
        {
            int n = Parse(number);
            int capacity = Parse(seats);
            return table == null ? () => target = tables.Create(n, capacity)
                : () => tables.Update(table.Id, n, capacity);
        })) return;
        preferredId = target;
        await ReloadAsync(result: "Masa kaydedildi.");
        if (!IsDisposed && selected is { } saved && saved.Item.Id == target)
            cards.ScrollControlIntoView(saved);

        static int Parse(TextBox field)
        {
            if (int.TryParse(field.Text, out int value)) return value;
            field.Focus();
            throw new BusinessException($"{field.AccessibleName} için bir tam sayı girin.");
        }
    }

    protected override int MessageInset => selected?.Item.IsOccupied == true ? 222 : base.MessageInset;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (cards == null) return;
        filter.SetBounds(this.Px(16), this.Px(21), this.Px(156), this.Px(32));
        Summary.SetBounds(this.Px(190), this.Px(12), Width - this.Px(374), this.Px(44));
        release.SetBounds(this.Px(16), Height - this.Px(56), this.Px(194), this.Px(44));
        cards.SetBounds(0, this.Px(68), Width, Height - this.Px(136));
        SizeCards();
    }

    private void SizeCards()
    {
        int gap = this.Px(10);
        int width = cards.Width - SystemInformation.VerticalScrollBarWidth;
        int columns = Math.Max(1, width / this.Px(202));
        cards.Padding = new Padding(0, gap, 0, 0);
        empty.Size = new Size(Math.Max(1, width - gap), this.Px(100));
        foreach (var tile in cards.Controls.OfType<TableTile>())
        {
            tile.Margin = new Padding(0, 0, gap, gap);
            tile.Size = new Size(Math.Max(1, width / columns - gap), this.Px(104));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) empty.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class TableTile : Button
{
    private bool marked, hover;
    private readonly bool compact;
    private readonly string availableLabel;
    public TableDto Item { get; }
    private string Status => Item.IsAvailable ? availableLabel : Item.StatusLabel;

    public TableTile(TableDto item, bool compact = false, string availableLabel = "Boş")
    {
        Item = item;
        this.compact = compact;
        this.availableLabel = availableLabel;
        Name = $"Table{item.Id}";
        Text = $"Masa {item.TableNumber}";
        AccessibleName = $"{Text}, {Status}, {item.Capacity} kişi" +
            (item.ActiveOrderId is int order ? $", Sipariş #{order}" : "");
        FlatStyle = FlatStyle.Flat;
        Cursor = Cursors.Hand;
        ResizeRedraw = DoubleBuffered = true;
    }

    public void Mark(bool value)
    {
        marked = value;
        AccessibleDescription = value ? "Seçili masa" : null;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (w, h) = g.Prepare(this);
        g.Clear(Canvas);
        g.Box(new RectangleF(1, 1, w - 2, h - 2), Paper, Radius, marked ? Accent : hover ? SoftInk : Border, marked ? 2 : 1);
        Color color = Item.IsOccupied ? Accent : Item.IsActive ? Color.FromArgb(19, 105, 74) : SoftInk;
        if (compact)
        {
            g.IconAt(Item.IsOccupied ? Symbol.Occupied : Symbol.Empty, color, 11, 10, 19);
            g.Write(Text, Strong, Ink, 38, 6, w - 49, 26);
            g.Write(Status, Caption, color, 12, 32, 44, 23);
            if (Item.ActiveOrderId is int id)
                g.Write($"Sipariş #{id}", Caption, SoftInk, 52, 32, w - 62, 23, StringAlignment.Far);
        }
        else
        {
            g.IconAt(Item.IsOccupied ? Symbol.Occupied : Symbol.Empty, color, 14, 14, 24);
            g.Write(Text, Section, Ink, 46, 10, w - 54, 32);
            g.Write($"{Item.Capacity} kişilik", Body, SoftInk, 16, 43, w - 30, 24);
            g.Write(Status, Strong, color, 16, 70, 54, 26);
            if (Item.ActiveOrderId is int order)
                g.Write($"Sipariş #{order}", Small, Ink, 68, 70, w - 84, 26, StringAlignment.Far);
        }
        if (Focused && ShowFocusCues)
            g.Box(new RectangleF(5, 5, w - 10, h - 10), Color.Transparent, 10, Ink);
    }
}
