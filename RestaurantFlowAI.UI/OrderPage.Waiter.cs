using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed partial class OrderPage
{
    private static readonly Font WaiterHeading = new("Segoe UI Semibold", 11.5f);
    private static readonly Font WaiterTotal = new("Segoe UI", 15f, FontStyle.Bold);
    private readonly Panel waiterContent = new();
    private readonly Panel tableSection = new() { BackColor = Paper };
    private readonly Panel productSection = new() { BackColor = Paper };
    private readonly Panel orderSection = new() { BackColor = Paper };
    private readonly FlowLayoutPanel tableCards = Strip("Masa kartları", FlowDirection.LeftToRight);
    private readonly FlowLayoutPanel productCards = Strip("Ürün kartları", FlowDirection.LeftToRight, true);
    private readonly FlowLayoutPanel itemCards = Strip("Sipariş kalemleri", FlowDirection.TopDown);
    private readonly Label tableHeading = Heading("Masa Seçimi"), productHeading = Heading("Ürünler"),
        orderHeading = Heading("Geçerli Sipariş");
    private readonly Label tableSummary = Note(), orderContext = Note(), orderHint = Note(), productHint = Note();
    private readonly Label totalCaption = Heading("Toplam"), totalAmount = Heading(""), noProducts = Note();
    private IReadOnlyList<ProductDto>? shownProducts;
    private IReadOnlyList<OrderLineDto>? shownLines;
    private int selectedLineIndex = -1;
    private bool confirmOpen;

    private void BuildWaiterLayout()
    {
        waiterContent.Controls.AddRange([tableSection, productSection, orderSection]);
        tableSection.Controls.AddRange([tableHeading, tableSummary, tableCards]);
        productSection.Controls.AddRange([productHeading, search, categories, productHint, productCards, noProducts]);
        orderSection.Controls.AddRange([orderHeading, orderContext, itemCards, orderHint, totalCaption, totalAmount, send, pay, cancel]);
        tableSummary.TextAlign = totalAmount.TextAlign = ContentAlignment.MiddleRight;
        totalAmount.ForeColor = Accent;
        totalAmount.Font = WaiterTotal;
        noProducts.Text = "Bu filtreye uygun ürün yok.";
        search.PlaceholderText = "Ürün adı ara";
        waiterContent.Layout += (_, _) => LayoutWaiter();
        tableCards.SizeChanged += (_, _) => SizeTableCards();
        productCards.SizeChanged += (_, _) => SizeProductCards();
        itemCards.SizeChanged += (_, _) => SizeItemCards();
        SetContent(waiterContent);
        DisplayWaiter();
    }

    private static Label Heading(string text) => new()
    {
        Text = text, Font = WaiterHeading, ForeColor = Ink,
        TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true
    };

    private static Label Note() => new() { ForeColor = Muted, TextAlign = ContentAlignment.MiddleLeft };

    private static FlowLayoutPanel Strip(string label, FlowDirection flow, bool wrap = false) => new()
    {
        AccessibleName = label, AutoScroll = true, FlowDirection = flow, WrapContents = wrap,
        BackColor = Paper
    };

    private void LayoutWaiter()
    {
        int width = waiterContent.ClientSize.Width, height = waiterContent.ClientSize.Height;
        int gap = this.Px(12), inset = this.Px(14), stripHeight = this.Px(126);
        int bodyTop = stripHeight + gap, bodyHeight = Math.Max(0, height - bodyTop);
        int productWidth = Math.Max(0, (width - gap) * 54 / 100);
        int orderWidth = Math.Max(0, width - productWidth - gap);
        tableSection.SetBounds(0, 0, width, stripHeight);
        productSection.SetBounds(0, bodyTop, productWidth, bodyHeight);
        orderSection.SetBounds(productWidth + gap, bodyTop, orderWidth, bodyHeight);

        void At(Control control, int x, int y, int w, int h) =>
            control.SetBounds(x, y, Math.Max(0, w), Math.Max(0, h));

        int tableInner = width - 2 * inset, left = productWidth - 2 * inset, right = orderWidth - 2 * inset;
        At(tableHeading, inset, this.Px(9), tableInner / 2, this.Px(25));
        At(tableSummary, inset + tableInner / 2, this.Px(9), tableInner / 2, this.Px(25));
        At(tableCards, inset, this.Px(38), tableInner, this.Px(83));

        int filterWidth = left * 44 / 100;
        At(productHeading, inset, this.Px(8), left, this.Px(25));
        At(search, inset, this.Px(39), left - filterWidth - gap, this.Px(26));
        At(categories, inset + left - filterWidth, this.Px(39), filterWidth, this.Px(26));
        At(productHint, inset, this.Px(72), left, this.Px(22));
        At(productCards, inset, this.Px(97), left, bodyHeight - this.Px(105));
        At(noProducts, inset, this.Px(97), left, this.Px(40));

        At(orderHeading, inset, this.Px(8), right, this.Px(25));
        At(orderContext, inset, this.Px(36), right, this.Px(25));
        int footer = Math.Max(this.Px(128), bodyHeight - this.Px(116));
        At(itemCards, inset, this.Px(66), right, footer - this.Px(66));
        At(orderHint, inset, this.Px(67), right - this.Px(2), this.Px(54));
        At(totalCaption, inset, footer, right / 3, this.Px(25));
        At(totalAmount, inset + right / 3, footer, right - right / 3, this.Px(25));

        int actionsTop = footer + this.Px(29), buttonHeight = this.Px(40);
        At(send, inset, actionsTop, right, buttonHeight);
        At(pay, inset, actionsTop, right, buttonHeight);
        At(cancel, inset, footer + this.Px(74), right, this.Px(33));
    }

    private void RenderWaiterTables()
    {
        Refill(tableCards, () =>
        {
            foreach (var table in tableRows)
            {
                var tile = new TableTile(table, compact: true, availableLabel: availableTableLabel);
                tile.Click += async (_, _) => await SelectAsync(table.Id);
                tableCards.Controls.Add(tile);
            }
            SizeTableCards();
        });
        tableSummary.Text = $"{tableRows.Count(t => t.IsAvailable)} boş  ·  {tableRows.Count(t => t.IsOccupied)} dolu";
    }

    private void SizeTableCards()
    {
        foreach (Control tile in tableCards.Controls)
        {
            tile.Size = new Size(this.Px(143), this.Px(62));
            tile.Margin = new Padding(0, 0, this.Px(8), 0);
        }
    }

    private void RenderWaiterProducts(IReadOnlyList<ProductDto> filtered)
    {
        if (shownProducts?.SequenceEqual(filtered) != true)
        {
            shownProducts = filtered;
            Refill(productCards, () =>
            {
                foreach (var product in filtered)
                {
                    var tile = new ProductTile(product);
                    tile.Click += async (_, _) =>
                    {
                        if (CanEdit) await ChangeAsync(() => Add(product));
                    };
                    productCards.Controls.Add(tile);
                }
                SizeProductCards();
            });
        }
        productCards.Visible = filtered.Count > 0;
        noProducts.Visible = filtered.Count == 0;
        UpdateWaiterActions(CanEdit);
    }

    private void SizeProductCards()
    {
        int gap = this.Px(8);
        int available = Math.Max(1, productCards.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        int perRow = Math.Clamp((available + gap) / (this.Px(168) + gap), 1, 4);
        int width = Math.Max(1, (available - perRow * gap) / perRow);
        foreach (Control tile in productCards.Controls)
        {
            tile.Size = new Size(width, this.Px(66));
            tile.Margin = new Padding(0, 0, gap, gap);
        }
    }

    private void DisplayWaiter()
    {
        foreach (TableTile tile in tableCards.Controls) tile.Mark(tile.Item.Id == tableId);
        var table = tableRows.FirstOrDefault(t => t.Id == tableId);
        orderContext.Text = table is null ? "Masa seçilmedi" : order is null
            ? $"Masa {table.TableNumber}  ·  {(table.IsActive ? "Taslak" : "Pasif")}"
            : $"Masa {order.TableNumber}  ·  #{order.Id}  ·  {order.StatusLabel}";
        var displayed = order?.Items ?? draft.ToArray();
        bool sameRows = shownLines != null && shownLines.Count == displayed.Count &&
            shownLines.Zip(displayed).All(pair => pair.First.Id == pair.Second.Id &&
                pair.First.ProductId == pair.Second.ProductId && pair.First.ProductName == pair.Second.ProductName);
        if (!sameRows)
        {
            Refill(itemCards, () =>
            {
                for (int i = 0; i < displayed.Count; i++)
                {
                    int index = i;
                    var name = displayed[index].ProductName;
                    var row = new WaiterLine(displayed[index],
                        LineAction("−", $"{name}, adedi azalt", async () => await EditWaiterLineAsync(index, -1)),
                        LineAction("+", $"{name}, adedi artır", async () => await EditWaiterLineAsync(index, 1)),
                        LineAction("×", $"{name}, kalemi çıkar", async () => await EditWaiterLineAsync(index, 0)));
                    row.Click += (_, _) => MarkWaiterLine(index);
                    itemCards.Controls.Add(row);
                }
                SizeItemCards();
            });
        }
        else
        {
            for (int i = 0; i < displayed.Count; i++) ((WaiterLine)itemCards.Controls[i]).Update(displayed[i]);
        }
        shownLines = displayed.ToArray();
        MarkWaiterLine(selectedLineIndex < displayed.Count ? selectedLineIndex : displayed.Count - 1);
        var total = order ?? new OrderDto(0, 0, 0, default, null, OrderStatus.Pending, null, draft);
        totalAmount.Text = Money(total.Total);
        orderHint.Text = table is null ? "Sipariş oluşturmak için bir masa seçin." :
            !table.IsActive ? "Bu masa pasif. Sipariş için etkin bir masa seçin." : "Siparişe ürün ekleyin.";
        orderHint.Visible = displayed.Count == 0;
        itemCards.Visible = displayed.Count > 0;
    }

    private void SizeItemCards()
    {
        int width = Math.Max(1, itemCards.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        foreach (Control row in itemCards.Controls)
        {
            row.Size = new Size(width, this.Px(67));
            row.Margin = new Padding(0, 0, 0, this.Px(5));
        }
    }

    private async Task EditWaiterLineAsync(int index, int delta)
    {
        if (Busy || confirmOpen || !CanEdit) return;
        var items = order?.Items ?? draft;
        if (index < 0 || index >= items.Count) return;
        var item = items[index];
        MarkWaiterLine(index);
        if (delta == 0 || delta < 0 && item.Quantity == 1)
        {
            confirmOpen = true;
            try
            {
                if (!Feedback.Confirm(FindForm()!, $"{item.ProductName} siparişten çıkarılsın mı?", "Kalemi Çıkar")) return;
            }
            finally { confirmOpen = false; }
        }
        await EditLineAsync(item, delta);
    }

    private void MarkWaiterLine(int index)
    {
        selectedLineIndex = index;
        for (int i = 0; i < itemCards.Controls.Count; i++) ((WaiterLine)itemCards.Controls[i]).Mark(i == index);
    }

    private void UpdateWaiterActions(bool editable)
    {
        foreach (Control tile in productCards.Controls) tile.Enabled = editable;
        foreach (WaiterLine row in itemCards.Controls) row.SetEditable(editable);
        productHint.Text = editable ? "Eklemek için ürün kartına tıklayın." :
            tableId is null ? "Ürün eklemek için önce masa seçin." :
            order?.Status == OrderStatus.Ready ? "Sipariş hazır. Hesabı açabilirsiniz." :
            order?.Status == OrderStatus.Preparing ? "Hazırlanan siparişin kalemleri değiştirilemez." :
            "Bu masaya ürün eklenemiyor.";
        send.Visible = order == null;
        pay.Visible = order?.Status == OrderStatus.Ready;
        cancel.Visible = order?.Status is OrderStatus.Pending or OrderStatus.Preparing;
    }

    private static void Refill(FlowLayoutPanel panel, Action fill)
    {
        var scroll = panel.AutoScrollPosition;
        panel.SuspendLayout();
        try
        {
            while (panel.Controls.Count > 0) panel.Controls[0].Dispose();
            fill();
        }
        finally { panel.ResumeLayout(); }
        panel.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
    }

    private static Button LineAction(string glyph, string label, Func<Task> click)
    {
        var button = new QuantityButton(glyph)
        {
            Text = glyph, AccessibleName = label, FlatStyle = FlatStyle.Flat, BackColor = Paper,
            ForeColor = Ink, Cursor = Cursors.Hand, UseMnemonic = false
        };
        button.Click += async (_, _) => await click();
        return button;
    }

    private sealed class QuantityButton(string glyph) : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var (w, h) = g.Prepare(this);
            g.Clear(Parent?.BackColor ?? Paper);
            bool hover = ClientRectangle.Contains(PointToClient(Cursor.Position));
            g.Box(new RectangleF(1, 1, w - 2, h - 2), hover ? Quiet : Paper, 5, Focused ? Ink : Border);
            if (glyph == "×")
                g.IconAt(Symbol.Delete, Accent, (w - 13) / 2, (h - 13) / 2, 13);
            else
            {
                using var stroke = new Pen(Ink, 1.5f);
                g.DrawLine(stroke, w / 2 - 4, h / 2, w / 2 + 4, h / 2);
                if (glyph == "+") g.DrawLine(stroke, w / 2, h / 2 - 4, w / 2, h / 2 + 4);
            }
        }
    }

    private sealed class ProductTile : Button
    {
        private readonly ProductDto item;
        private bool hover;

        public ProductTile(ProductDto item)
        {
            this.item = item;
            Text = item.Name;
            AccessibleName = $"{item.Name}, {Money(item.Price)}, siparişe ekle";
            BackColor = Paper;
            FlatStyle = FlatStyle.Flat;
            Cursor = Cursors.Hand;
            DoubleBuffered = ResizeRedraw = true;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var (w, h) = g.Prepare(this);
            g.Clear(Paper);
            Color face = Enabled && hover ? Color.MistyRose : Canvas;
            g.Box(new RectangleF(1, 1, w - 2, h - 2), face, 9, Enabled && hover ? Accent : Border);
            using var ink = new SolidBrush(Ink);
            using var title = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord };
            g.DrawString(item.Name, Strong, ink, new RectangleF(10, 3, Math.Max(1, w - 49), 38), title);
            g.Write(Money(item.Price), Body, SoftInk, 10, 42, w - 48, 20);
            g.Box(new RectangleF(w - 37, (h - 28) / 2, 27, 28), Enabled ? Accent : Border, 6);
            g.IconAt(Symbol.Add, Enabled ? Paper : Muted, w - 31, (h - 15) / 2, 15);
            if (Focused && ShowFocusCues)
                g.Box(new RectangleF(4, 4, w - 8, h - 8), Color.Transparent, 6, Ink);
        }
    }

    private sealed class WaiterLine : Panel
    {
        private OrderLineDto item;
        private readonly Button minus, plus, remove;
        private bool marked;

        public WaiterLine(OrderLineDto item, Button minus, Button plus, Button remove)
        {
            this.item = item;
            this.minus = minus;
            this.plus = plus;
            this.remove = remove;
            Update(item);
            BackColor = Paper;
            DoubleBuffered = ResizeRedraw = true;
            Controls.AddRange([minus, plus, remove]);
            foreach (Control button in Controls) button.GotFocus += (_, _) => OnClick(EventArgs.Empty);
        }

        public void SetEditable(bool editable) => minus.Visible = plus.Visible = remove.Visible = editable;

        public void Update(OrderLineDto value)
        {
            if (item == value && AccessibleName != null) return;
            item = value;
            AccessibleName = $"{item.ProductName}, {item.Quantity} adet, {Money(item.Subtotal)}";
            Invalidate();
        }

        public void Mark(bool value)
        {
            if (marked == value) return;
            marked = value;
            AccessibleDescription = value ? "Seçili kalem" : null;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (minus is null) return;
            int side = this.Px(27), y = this.Px(33);
            remove.SetBounds(Width - this.Px(38), y, side, side);
            plus.SetBounds(remove.Left - this.Px(35), y, side, side);
            minus.SetBounds(plus.Left - this.Px(53), y, side, side);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var (w, h) = g.Prepare(this);
            g.Clear(Paper);
            g.Box(new RectangleF(1, 1, w - 2, h - 2), marked ? Color.MistyRose : Canvas, 8, marked ? Accent : Border);
            g.Write(item.ProductName, Strong, Ink, 10, 4, w - 103, 26);
            g.Write(Money(item.Subtotal), Strong, Ink, w - 100, 4, 90, 26, StringAlignment.Far);
            var unit = minus.Visible ? $"{Money(item.UnitPrice)} / adet" : $"{item.Quantity} adet  ·  {Money(item.UnitPrice)} / adet";
            g.Write(unit, Small, SoftInk, 10, 34, w - (minus.Visible ? 132 : 20), 23);
            if (minus.Visible)
                g.Write(item.Quantity.ToString(Turkish), Strong, Ink, w - 99, 33, 23, 27, StringAlignment.Center);
        }
    }
}
