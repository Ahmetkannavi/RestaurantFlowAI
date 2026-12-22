using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class KitchenPage : OperationsPage
{
    private static readonly OrderStatus[] States = [OrderStatus.Pending, OrderStatus.Preparing, OrderStatus.Ready];
    private readonly IKitchenService kitchen;
    private readonly FlowLayoutPanel[] cards = new FlowLayoutPanel[3];

    public KitchenPage(IKitchenService kitchen) : base("KitchenPage")
    {
        this.kitchen = kitchen;
        string[] headings = ["Bekliyor", "Hazırlanıyor", "Hazır"];
        for (int i = 0; i < headings.Length; i++)
        {
            var box = new FlowLayoutPanel { AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown };
            box.SizeChanged += (_, _) => ResizeCards(box);
            cards[i] = box;
            Column(headings[i], 33, box);
        }
    }

    protected override async Task ReadAsync()
    {
        var tickets = await Task.Run(kitchen.Tickets);
        if (IsDisposed) return;
        for (int i = 0; i < States.Length; i++)
        {
            var container = cards[i];
            var group = tickets.Where(t => t.Status == States[i]).ToArray();
            string key = string.Join("|", group.Select(t =>
                $"{t.Id}/{t.TableNumber}/{t.CreatedAtLocal:O}/{string.Join(";", t.Items)}"));
            if (container.Tag is string last && last == key) continue;
            container.Tag = key;
            container.SuspendLayout();
            try
            {
                while (container.Controls.Count > 0) container.Controls[0].Dispose();
                if (group.Length == 0)
                    container.Controls.Add(new Label { Text = "Bu durumda sipariş yok.", Height = this.Px(42), ForeColor = Muted });
                foreach (var ticket in group) container.Controls.Add(Card(ticket));
                ResizeCards(container);
            }
            finally { container.ResumeLayout(); }
        }
    }

    private Control Card(KitchenTicket ticket)
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(8), Margin = new Padding(0, 0, 0, 8), BackColor = Canvas
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label
        {
            Text = $"#{ticket.Id}  ·  Masa {ticket.TableNumber}\nAçılış {ticket.CreatedAtLocal:dd.MM HH:mm}",
            Dock = DockStyle.Fill, AutoSize = true, ForeColor = Ink
        });
        foreach (var item in ticket.Items)
            panel.Controls.Add(new Label
            {
                Text = $"{item.Quantity} × {item.ProductName}", Dock = DockStyle.Fill, AutoSize = true,
                ForeColor = SoftInk, Padding = new Padding(0, 2, 0, 2)
            });
        if (ticket.Status != OrderStatus.Ready && ticket.Items.Count > 0)
        {
            var button = Action(ticket.Status == OrderStatus.Pending ? "Hazırlamaya Başla" : "Hazır Olarak İşaretle",
                Symbol.Complete, async (_, _) => await Run(async () =>
                {
                    await Task.Run(() =>
                    {
                        if (ticket.Status == OrderStatus.Pending) kitchen.Start(ticket.Id);
                        else kitchen.MarkReady(ticket.Id);
                    });
                    await ReadAsync();
                    Message($"Sipariş #{ticket.Id} güncellendi.");
                }), true);
            button.Dock = DockStyle.Fill;
            button.Height = this.Px(44);
            panel.Controls.Add(button);
        }
        return panel;
    }

    private static void ResizeCards(FlowLayoutPanel box)
    {
        int w = Math.Max(48, box.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
        foreach (Control card in box.Controls)
        {
            card.MinimumSize = new Size(w, 0);
            card.MaximumSize = new Size(w, 0);
        }
    }
}
