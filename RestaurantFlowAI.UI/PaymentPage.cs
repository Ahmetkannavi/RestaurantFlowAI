using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class PaymentPage : OperationsPage
{
    private static readonly Color ReadyInk = Color.FromArgb(19, 105, 74);
    private static readonly Font HeadingFont = new("Segoe UI Semibold", 11.5f);
    private static readonly Font AmountFont = new("Segoe UI", 20f, FontStyle.Bold);
    private readonly IOrderService orders;
    private readonly IPaymentService payments;
    private readonly Func<Task> refreshDashboard;
    private readonly Panel content = new();
    private readonly Panel queue = new() { BackColor = Paper };
    private readonly Panel bill = new() { BackColor = Paper };
    private readonly Panel summary = new() { BackColor = Canvas };
    private readonly Label queueTitle = Label("Ödemeye Hazır Siparişler", HeadingFont);
    private readonly Label count = Label("", GridHeading, SoftInk, ContentAlignment.MiddleRight);
    private readonly Label emptyQueue = Label("Ödemeye hazır sipariş bulunmuyor.", FieldFont, Muted);
    private readonly Label billTitle = Label("Hesap Detayı", HeadingFont);
    private readonly Label billContext = Label("", FieldFont, SoftInk);
    private readonly Label emptyBill = Label("Hesap detaylarını görmek için bir sipariş seçin.", FieldFont, Muted);
    private readonly Label totalLabel = Label("Ödenecek Toplam Tutar", GridHeading);
    private readonly Label total = Label("—", AmountFont, Accent, ContentAlignment.MiddleRight);
    private readonly Label methodLabel = Label("Ödeme Yöntemi", GridHeading, SoftInk);
    private readonly Label hint = Label("Ödeme tamamlandığında masa otomatik olarak boşaltılır.", FieldFont, Muted);
    private readonly FlowLayoutPanel cards = new()
    {
        AccessibleName = "Ödemeye hazır siparişler", AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown
    };
    private readonly RecordGrid lines = new("Hesap kalemleri", ("Ürün", 40), ("Adet", 12), ("Birim fiyat", 24), ("Tutar", 24));
    private readonly TenderButton cash = new("Nakit", Symbol.Wallet);
    private readonly TenderButton card = new("Kart", Symbol.Card);
    private readonly ActionButton pay;
    private OrderDto[] ready = [];
    private int? selected, preselect;
    private PaymentMethod? tender;
    private IReadOnlyList<OrderLineDto> shownLines = [];
    private bool paying;
    private OrderDto? SelectedOrder => ready.FirstOrDefault(row => row.Id == selected);

    public PaymentPage(IOrderService orders, IPaymentService payments, Func<Task> refreshDashboard) : base("PaymentPage")
    {
        this.orders = orders;
        this.payments = payments;
        this.refreshDashboard = refreshDashboard;
        pay = Action("Ödemeyi Tamamla", Symbol.Complete, async (_, _) => await PayAsync(), true);
        pay.Name = "CompletePayment";
        cash.Click += (_, _) => SelectTender(PaymentMethod.Cash);
        card.Click += (_, _) => SelectTender(PaymentMethod.Card);
        lines.Columns[0].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        lines.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells;
        for (int i = 1; i < lines.Columns.Count; i++)
        {
            var column = lines.Columns[i];
            column.HeaderCell.Style.Alignment = column.DefaultCellStyle.Alignment =
                i == 1 ? DataGridViewContentAlignment.MiddleCenter : DataGridViewContentAlignment.MiddleRight;
            column.MinimumWidth = i == 1 ? 45 : 82;
        }

        queue.Controls.AddRange([queueTitle, count, emptyQueue, cards]);
        summary.Controls.AddRange([totalLabel, total]);
        bill.Controls.AddRange([billTitle, billContext, emptyBill, lines, summary, methodLabel, cash, card, pay, hint]);
        content.Controls.AddRange([queue, bill]);
        content.Layout += (_, _) => LayoutPayment();
        cards.SizeChanged += (_, _) => SizeCards();
        SetContent(content);
        Display();
    }

    private static Label Label(string text, Font font, Color? color = null,
        ContentAlignment alignment = ContentAlignment.MiddleLeft) => new()
    {
        Text = text, Font = font, ForeColor = color ?? Ink, TextAlign = alignment
    };

    public void SelectOrder(int orderId) => preselect = orderId;

    protected override async Task ReadAsync()
    {
        var rows = await Task.Run(() => orders.Active().Where(o => o.Status == OrderStatus.Ready).ToArray());
        if (IsDisposed) return;
        bool jumpToSelection = preselect.HasValue;
        int? requested = preselect ?? selected;
        preselect = null;
        bool differs = rows.Length != ready.Length || rows.Zip(ready).Any(pair =>
            pair.First.Id != pair.Second.Id || pair.First.TableNumber != pair.Second.TableNumber ||
            pair.First.Total != pair.Second.Total || pair.First.Status != pair.Second.Status);
        ready = rows;
        if (differs) BuildCards();
        ChooseOrder(rows.Any(r => r.Id == requested) ? requested : null);
        if (jumpToSelection && selected is int key &&
            cards.Controls.OfType<BillCard>().FirstOrDefault(c => c.Id == key) is { } tile)
            cards.ScrollControlIntoView(tile);
    }

    private void BuildCards()
    {
        Point scroll = cards.AutoScrollPosition;
        cards.SuspendLayout();
        try
        {
            while (cards.Controls.Count > 0) cards.Controls[0].Dispose();
            foreach (var row in ready)
            {
                var tile = new BillCard(row);
                tile.Click += (_, _) => { if (!paying) ChooseOrder(tile.Id); };
                cards.Controls.Add(tile);
            }
            SizeCards();
        }
        finally { cards.ResumeLayout(); }
        cards.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
    }

    private void ChooseOrder(int? id)
    {
        if (selected != id) tender = null;
        selected = id;
        Display();
    }

    private void SelectTender(PaymentMethod method)
    {
        if (SelectedOrder is null || paying) return;
        tender = method;
        Display();
    }

    private void Display()
    {
        var row = SelectedOrder;
        foreach (BillCard tile in cards.Controls) tile.Mark(tile.Id == selected);
        count.Text = ready.Length.ToString(Turkish);
        bool hasReady = ready.Length > 0;
        cards.Visible = hasReady;
        emptyQueue.Visible = !hasReady;
        billContext.Visible = lines.Visible = row is not null;
        emptyBill.Visible = row is null;
        emptyBill.Text = hasReady ? "Hesap detaylarını görmek için bir sipariş seçin." : "Ödemeye hazır sipariş bulunmuyor.";
        billContext.Text = row is null ? "" : $"Masa {row.TableNumber}  ·  Sipariş #{row.Id}  ·  {row.StatusLabel}";
        var items = row?.Items ?? [];
        if (!shownLines.SequenceEqual(items))
        {
            lines.ShowRows(items.Select(item => new object[]
                { item.ProductName, item.Quantity, Money(item.UnitPrice), Money(item.Subtotal) }));
            shownLines = items;
        }

        total.Text = row is null ? "—" : Money(row.Total);
        cash.Enabled = card.Enabled = row is not null && !paying;
        cash.Mark(tender == PaymentMethod.Cash);
        card.Mark(tender == PaymentMethod.Card);
        pay.Enabled = row is not null && tender.HasValue && !paying;
        pay.AccessibleDescription = row is null ? "Önce sipariş seçin." :
            tender is null ? "Önce Nakit veya Kart seçin." : "Ödeme için onay istenir.";
        methodLabel.Text = row is not null && tender is null
            ? "Ödeme Yöntemi · Nakit veya Kart seçin" : "Ödeme Yöntemi";
    }

    private void LayoutPayment()
    {
        int w = content.ClientSize.Width, h = content.ClientSize.Height;
        int gap = this.Px(12), pad = this.Px(14), left = (w - gap) * 35 / 100;
        int right = w - left - gap, queueInner = left - pad * 2, billInner = right - pad * 2;
        void At(Control child, int x, int y, int width, int height) =>
            child.SetBounds(x, y, Math.Max(0, width), Math.Max(0, height));

        At(queue, 0, 0, left, h);
        At(bill, left + gap, 0, right, h);
        At(queueTitle, pad, this.Px(10), queueInner - this.Px(32), this.Px(32));
        At(count, left - pad - this.Px(32), this.Px(10), this.Px(32), this.Px(32));
        At(cards, pad, this.Px(49), queueInner, h - this.Px(61));
        At(emptyQueue, pad, this.Px(51), queueInner, this.Px(44));

        At(billTitle, pad, this.Px(10), billInner, this.Px(32));
        At(billContext, pad, this.Px(45), billInner, this.Px(25));
        At(emptyBill, pad, this.Px(49), billInner, this.Px(56));
        int footer = Math.Max(this.Px(128), h - this.Px(206));
        At(lines, pad, this.Px(74), billInner, footer - this.Px(84));
        At(summary, pad, footer, billInner, this.Px(49));
        At(totalLabel, this.Px(10), 0, billInner * 46 / 100 - this.Px(10), summary.Height);
        At(total, billInner * 46 / 100, 0, billInner * 54 / 100 - this.Px(10), summary.Height);
        int half = (billInner - gap) / 2;
        At(methodLabel, pad, footer + this.Px(51), billInner, this.Px(22));
        At(cash, pad, footer + this.Px(78), half, this.Px(42));
        At(card, pad + half + gap, footer + this.Px(78), half, this.Px(42));
        At(pay, pad, footer + this.Px(127), billInner, this.Px(43));
        At(hint, pad, footer + this.Px(175), billInner, this.Px(26));
    }

    private void SizeCards()
    {
        int width = Math.Max(1, cards.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        foreach (Control tile in cards.Controls)
        {
            tile.Size = new Size(width, this.Px(72));
            tile.Margin = new Padding(0, 0, 0, this.Px(7));
        }
    }

    private async Task PayAsync()
    {
        if (Busy || SelectedOrder is not { } chosen || tender is not PaymentMethod method) return;
        await Run(async () =>
        {
            string methodName = method == PaymentMethod.Cash ? "Nakit" : "Kart";
            if (!Feedback.Confirm(FindForm()!, $"Sipariş #{chosen.Id} · Masa {chosen.TableNumber}\n{Money(chosen.Total)} · {methodName}\nYerel ödeme kaydedilsin mi?",
                    "Ödemeyi Tamamla")) return;

            paying = true;
            Display();
            try
            {
                await Task.Run(() => payments.Pay(chosen.Id, method));
                if (IsDisposed) return;
                tender = null;
                selected = null;
                Message($"Sipariş #{chosen.Id} ödendi. Masa {chosen.TableNumber} boşaldı.");
                await ReadAsync();
                await refreshDashboard();
            }
            finally
            {
                paying = false;
                if (!IsDisposed) Display();
            }
        });
    }

    private abstract class SelectableCard : Button
    {
        private bool marked, hover;

        protected SelectableCard()
        {
            FlatStyle = FlatStyle.Flat;
            Cursor = Cursors.Hand;
            DoubleBuffered = ResizeRedraw = true;
        }

        public void Mark(bool value)
        {
            if (marked == value) return;
            marked = value;
            AccessibleDescription = value ? "Seçili" : null;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var (w, h) = g.Prepare(this);
            g.Clear(Paper);
            var background = !Enabled ? Canvas : marked ? Color.MistyRose : hover ? Quiet : Paper;
            g.Box(new RectangleF(1, 1, w - 2, h - 2), background, 9,
                Enabled && marked ? Accent : hover && Enabled ? SoftInk : Border, marked && Enabled ? 1.5f : 1);
            Draw(g, w, h, Enabled ? Ink : Muted);
            if (Focused && ShowFocusCues)
                g.Box(new RectangleF(4, 4, w - 8, h - 8), Color.Transparent, 6, Ink);
        }

        protected abstract void Draw(Graphics graphics, float width, float height, Color ink);
    }

    private sealed class BillCard : SelectableCard
    {
        private readonly OrderDto order;
        public int Id => order.Id;

        public BillCard(OrderDto order)
        {
            this.order = order;
            Text = $"Masa {order.TableNumber}";
            AccessibleName = $"{Text}, Sipariş #{order.Id}, {order.StatusLabel}, {Money(order.Total)}";
        }

        protected override void Draw(Graphics g, float w, float h, Color ink)
        {
            g.Write(Text, Strong, ink, 12, 8, w / 2 - 12, 25);
            g.Write(order.StatusLabel, Caption, ReadyInk, w / 2, 8, w / 2 - 12, 25, StringAlignment.Far);
            g.Write($"Sipariş #{order.Id}", Small, SoftInk, 12, 34, w / 2 - 12, 25);
            g.Write(Money(order.Total), Strong, ink, w / 2 - 10, 34, w / 2 - 2, 25, StringAlignment.Far);
        }
    }

    private sealed class TenderButton : SelectableCard
    {
        private readonly Symbol icon;

        public TenderButton(string title, Symbol icon)
        {
            Text = title;
            this.icon = icon;
        }

        protected override void Draw(Graphics g, float w, float h, Color ink)
        {
            float left = (w - g.MeasureString(Text, Strong).Width - 28) / 2;
            g.IconAt(icon, ink, left, (h - 20) / 2, 20);
            g.Write(Text, Strong, ink, left + 28, 0, w - left - 28, h);
        }
    }
}
