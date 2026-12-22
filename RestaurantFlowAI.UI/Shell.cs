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
    private readonly ActionButton logout = new("Oturumu Kapat", Symbol.Power, ActionStyle.Navigation);
    private int[] allowed = Enumerable.Range(0, Pages.Length).ToArray();
    private string? user;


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

    public void SetSession(int[] pages, string account, Action close)
    {
        allowed = pages;
        user = account;
        for (int i = 0; i < entries.Length; i++) entries[i].Visible = allowed.Contains(i);
        logout.Click += (_, _) => close();
        Controls.Add(logout);
        PerformLayout();
        Invalidate();
    }

    public (string Title, Symbol Icon) SelectPage(int index, bool focus)
    {
        for (int i = 0; i < entries.Length; i++) entries[i].SelectPage(index == i);
        if (focus) entries[index].Focus();
        return Pages[index];
    }

    private int ItemTop(int i)
    {
        int step = Math.Clamp((int)(Height / this.ScaleFactor() / 13), 48, 58);
        return (Height < this.Px(640) ? 76 : 90) + i * step;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (entries == null) return;
        int inset = Width / 13;
        for (int i = 0; i < allowed.Length; i++)
            entries[allowed[i]].SetBounds(inset, this.Px(ItemTop(i)), Width - 2 * inset, this.Px(ButtonHeight));
        if (user != null) logout.SetBounds(inset, Height - this.Px(126), Width - 2 * inset, this.Px(42));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (w, h) = g.Prepare(this);
        float x = w / 13;
        float y = ItemTop(0) / 2f;
        g.Box(new RectangleF(x, y - 20, 40, 40), Accent, 16);
        g.IconAt(Symbol.Serve, Paper, x + 6, y - 14, 28);
        g.Write("RestaurantFlow", w < 226 ? Section : Brand, Paper, x + 50, y - 23, w - x - 54, 26);
        g.Write("AI • Yönetim Sistemi", Small, OnDark, x + 50, y + 2, w - x - 54, 22);
        if (user != null) g.Write(user, Small, OnDark, x + 6, h - 151, w - x - 12, 21);
        using var divider = new Pen(DarkRule);
        g.DrawLine(divider, x + 4, h - 78, w - x - 4, h - 78);
        g.Write("Akıllı Yönetim,", Small, OnDark, x + 6, h - 64, w - 36, 22);
        g.Write("Güçlü Restoranlar.", Body, Paper, x + 6, h - 43, w - 36, 22);
    }
}

internal sealed class PageHeader : Panel
{
    public ActionButton Reload { get; } = new("Yenile", Symbol.Refresh) { Name = "Reload", AccessibleName = "Yenile, F5" };
    private string subtitle = "";

    public void SetUpdate(string text) => Reload.AccessibleDescription = $"Son güncelleme, {text}";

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
        float y = h / 2;
        g.Write(Text, Title, Ink, 0, y - 33, w - 138, 42);
        g.Write(subtitle, Body, Muted, 1, y + 8, w - 138, 24);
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
