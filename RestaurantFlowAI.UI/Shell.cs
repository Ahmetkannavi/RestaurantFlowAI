using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class Sidebar : Panel
{
    private static readonly (string Title, Symbol Icon)[] Pages =
    [
        ("Kontrol Paneli", Symbol.Panel), ("Menü Yönetimi", Symbol.Menu), ("Masa Yönetimi", Symbol.Table),
        ("Sipariş Yönetimi", Symbol.Receipt), ("Mutfak Ekranı", Symbol.Kitchen),
        ("Ödeme ve Hesap", Symbol.Card), ("Yapay Zeka", Symbol.Forecast)
    ];
    private readonly ActionButton[] entries;
    private string update = "Henüz yenilenmedi";

    public Sidebar(Action<int> navigate)
    {
        AccessibleName = "Ana menü";
        BackColor = Ink;
        DoubleBuffered = ResizeRedraw = true;
        entries = Pages.Select((page, index) =>
        {
            var button = new ActionButton(page.Title, page.Icon, ActionStyle.Navigation)
            {
                Name = $"Page{index}", TabIndex = index, AccessibleName = $"{page.Title}, Alt+{index + 1}"
            };
            button.Click += (_, _) => navigate(index);
            return button;
        }).ToArray();
        Controls.AddRange(entries);
    }

    public (string Title, Symbol Icon) SelectPage(int index, bool focus)
    {
        for (int i = 0; i < entries.Length; i++) entries[i].SelectPage(index == i);
        if (focus) entries[index].Focus();
        return Pages[index];
    }

    public void SetUpdate(string text)
    {
        update = text;
        AccessibleDescription = $"Son güncelleme, {text}";
        Invalidate();
    }

    private int ItemTop(int i)
    {
        bool compact = Height < this.Px(636);
        int section = compact ? 28 : 40;
        return (compact ? 112 : 124) + i * (compact ? 48 : 52) + (i >= 1 ? section : 0) + (i >= 6 ? section : 0);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (entries == null) return;
        for (int i = 0; i < entries.Length; i++)
            entries[i].SetBounds(this.Px(12), this.Px(ItemTop(i)), Width - this.Px(24), this.Px(ButtonHeight));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (w, h) = g.Prepare(this);
        g.Box(new RectangleF(20, 27, 36, 36), Accent, 10);
        g.IconAt(Symbol.Serve, Paper, 25, 32, 26);
        g.Write("RestaurantFlow AI", Brand, Paper, 65, 24, w - 68, 40);
        g.Write("Akıllı Yönetim, Güçlü Restoranlar.", Small, OnDark, 20, 66, w - 28, 24);
        using var divider = new Pen(DarkRule);
        g.DrawLine(divider, 20, 105, w - 20, 105);
        int offset = h < 636 ? 28 : 32;
        g.Write("İŞLEMLER", Caption, OnDark, 26, ItemTop(1) - offset, w - 30, 24);
        g.Write("ANALİZ", Caption, OnDark, 26, ItemTop(6) - offset, w - 30, 24);
        if (h < ItemTop(6) + 130)
        {
            g.IconAt(Symbol.Clock, OnDark, 24, h - 36, 18);
            g.Write("Son güncelleme", Small, OnDark, 51, h - 40, 100, 26);
            g.Write(update, Small, Paper, 148, h - 40, w - 160, 26, StringAlignment.Far);
            return;
        }
        g.DrawLine(divider, 20, h - 85, w - 20, h - 85);
        g.IconAt(Symbol.Clock, OnDark, 24, h - 54, 20);
        g.Write("Son güncelleme", Small, OnDark, 56, h - 65, w - 64, 20);
        g.Write(update, Strong, Paper, 56, h - 45, w - 64, 24);
    }
}

internal sealed class PageHeader : Panel
{
    public ActionButton Reload { get; } = new("Yenile", Symbol.Refresh) { Name = "Reload", AccessibleName = "Yenile, F5" };
    private string subtitle = "";

    public PageHeader()
    {
        DoubleBuffered = ResizeRedraw = true;
        Controls.Add(Reload);
    }

    public void ShowTitle(string title, string detail)
    {
        Text = title;
        subtitle = detail;
        AccessibleName = $"{title}, {detail}";
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Reload != null) Reload.SetBounds(Width - this.Px(120), (Height - this.Px(ButtonHeight)) / 2,
            this.Px(120), this.Px(ButtonHeight));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (w, h) = g.Prepare(this);
        g.Write(Text, Title, Ink, 0, h / 2 - 32, w - 130, 38);
        g.IconAt(Symbol.Calendar, Muted, 1, h / 2 + 11, 17);
        g.Write(subtitle, Body, Ink, 26, h / 2 + 6, w - 160, 26);
    }
}

internal sealed class MessagePanel : Panel
{
    private Symbol icon;
    private string detail = "";
    public ActionButton Back { get; } = new("Kontrol Paneline Dön", Symbol.Back, ActionStyle.Secondary);

    public MessagePanel()
    {
        DoubleBuffered = ResizeRedraw = true;
        Controls.Add(Back);
    }

    public void Display(Symbol symbol, string heading, string message, bool showBack)
    {
        icon = symbol;
        Text = heading;
        detail = message;
        AccessibleName = $"{heading}. {message}";
        Back.Visible = showBack;
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Back != null) Back.SetBounds((Width - this.Px(228)) / 2, Height / 2 + this.Px(48),
            this.Px(228), this.Px(ButtonHeight));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (w, h) = g.Prepare(this);
        g.Box(new RectangleF(1, 1, w - 2, h - 2), Paper, Radius, Border);
        float center = h / 2 + (Back.Visible ? 0 : 24);
        g.Box(new RectangleF(w / 2 - 32, center - 100, 64, 64), Quiet, 20);
        g.IconAt(icon, Accent, w / 2 - 17, center - 85, 34);
        g.Write(Text, Brand, Ink, 16, center - 28, w - 32, 32, StringAlignment.Center);
        using var brush = new SolidBrush(Muted);
        using var format = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(detail, Body, brush, new RectangleF(24, center + 10, w - 48, Back.Visible ? 32 : 90), format);
    }
}
