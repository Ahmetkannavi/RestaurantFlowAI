using System.Drawing.Drawing2D;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

public sealed class RoleSelectionForm : Form
{
    private static readonly Color Secondary = Color.FromArgb(163, 163, 163);
    private static readonly Color Surface = Color.FromArgb(48, 48, 48);
    private static readonly Color Outline = Color.FromArgb(72, 72, 72);
    private static readonly Font HeadingFont = new("Segoe UI", 21, FontStyle.Bold);
    private static readonly Font DetailFont = new("Segoe UI", 11);
    private static readonly Font AccountFont = new("Segoe UI", 10);
    private readonly Label heading = LabelFor("Hoş Geldiniz", Paper, HeadingFont);
    private readonly Label detail = LabelFor("Devam etmek için giriş türünü seçin.", Secondary, DetailFont);
    private readonly RoleButton manager = new("Yöneticiyim", Symbol.Manager, true) { TabIndex = 0 };
    private readonly RoleButton waiter = new("Garsonum", Symbol.Serve) { TabIndex = 1 };
    private readonly RoleButton cook = new("Aşçıyım", Symbol.Kitchen) { TabIndex = 2 };
    private readonly Label account = LabelFor("Henüz hesabınız yok mu?", Secondary, AccountFont);
    private readonly LinkLabel register = new()
    {
        Text = "Kaydol", AutoSize = true, BackColor = Ink,
        LinkColor = Color.White, ActiveLinkColor = Color.White, TabIndex = 3
    };
    private readonly RoleButton preview = new("Yönetim Panelini Aç", Symbol.Panel, true)
    {
        TabIndex = 0, DialogResult = DialogResult.OK
    };
    private readonly RoleButton back = new("Geri Dön", Symbol.Back) { TabIndex = 1 };
    private Control? previous;

    public RoleSelectionForm()
    {
        Text = "RestaurantFlow AI";
        AccessibleName = "Giriş türü seçimi";
        ShowIcon = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Ink;
        Font = FieldFont;
        MinimumSize = new Size(520, 480);
        ClientSize = new Size(1120, 680);
        WindowState = FormWindowState.Maximized;

        Controls.AddRange([heading, detail, manager, waiter, cook, account, register, preview, back]);
        back.Hide();
        preview.Hide();
        manager.Click += (_, _) => ShowPage(manager, "Yönetici Girişi",
            "Yönetici hesabıyla giriş henüz kullanılamıyor. Yönetim panelini önizleme modunda açabilirsiniz.");
        waiter.Click += (_, _) => ShowPage(waiter, "Garson Girişi", "Garson hesabıyla giriş henüz kullanılamıyor.");
        cook.Click += (_, _) => ShowPage(cook, "Aşçı Girişi", "Aşçı hesabıyla giriş henüz kullanılamıyor.");
        register.LinkClicked += (_, _) => ShowPage(register, "Kaydol",
            "Hesap kaydı henüz kullanılamıyor. Çalışan kaydı Garson ve Aşçı rolleri için planlanıyor.");
        back.Click += (_, _) => ShowHome();
    }

    private static Label LabelFor(string text, Color color, Font font) => new()
    {
        Text = text, ForeColor = color, BackColor = Ink, TextAlign = ContentAlignment.MiddleCenter,
        Font = font,
        UseMnemonic = false
    };

    private void ShowPage(Control source, string title, string message)
    {
        previous = source;
        heading.Text = title;
        AccessibleName = title;
        detail.Text = message;
        ToggleHome(false);
        back.Show();
        preview.Visible = source == manager;
        PerformLayout();
        (source == manager ? preview : back).Focus();
    }

    private void ShowHome()
    {
        var focus = previous;
        previous = null;
        heading.Text = "Hoş Geldiniz";
        detail.Text = "Devam etmek için giriş türünü seçin.";
        AccessibleName = "Giriş türü seçimi";
        ToggleHome(true);
        preview.Hide();
        back.Hide();
        PerformLayout();
        focus?.Focus();
    }

    private void ToggleHome(bool show)
    {
        manager.Visible = waiter.Visible = cook.Visible = account.Visible = register.Visible = show;
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData != Keys.Escape || previous is null) return base.ProcessDialogKey(keyData);
        ShowHome();
        return true;
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        PerformLayout();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        SetMinimumSize();
        PerformLayout();
    }

    protected override void OnLoad(EventArgs e)
    {
        SetMinimumSize();
        base.OnLoad(e);
    }

    private void SetMinimumSize() => MinimumSize = new Size(this.Px(520), this.Px(480));

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Controls.Count != 9) return;
        int width = Math.Min(this.Px(396), ClientSize.Width - this.Px(48));
        int left = (ClientSize.Width - width) / 2;
        bool home = previous is null;
        bool managing = previous == manager;
        int groupHeight = home ? 250 : managing ? 242 : 185;
        int top = (ClientSize.Height - this.Px(groupHeight)) / 2;
        heading.SetBounds(left, top, width, this.Px(40));
        detail.SetBounds(left, top + this.Px(48), width, this.Px(home ? 26 : 59));

        if (home)
        {
            int gap = this.Px(12);
            int half = (width - gap) / 2;
            manager.SetBounds(left, top + this.Px(98), width, this.Px(54));
            waiter.SetBounds(left, top + this.Px(164), half, this.Px(48));
            cook.SetBounds(left + width - half, waiter.Top, half, waiter.Height);
            int linkWidth = register.PreferredWidth;
            int labelWidth = TextRenderer.MeasureText(account.Text, account.Font).Width;
            int rowLeft = (ClientSize.Width - labelWidth - linkWidth - this.Px(6)) / 2;
            account.SetBounds(rowLeft, top + this.Px(226), labelWidth, this.Px(24));
            register.Location = new Point(account.Right + this.Px(6), account.Top + (account.Height - register.PreferredHeight) / 2);
        }
        else
        {
            preview.SetBounds(left, top + this.Px(122), width, this.Px(52));
            back.SetBounds(left, top + this.Px(managing ? 186 : 122), width, this.Px(48));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Prepare(this);
        g.Box(new RectangleF(28, 28, 40, 40), Accent, 16);
        g.IconAt(Symbol.Serve, Paper, 34, 34, 28);
        g.Write("RestaurantFlow AI", Brand, Paper, 80, 27, 230, 24);
        g.Write("Restoran Yönetim Sistemi", Small, Secondary, 80, 51, 230, 18);
    }

    private sealed class RoleButton : Button
    {
        private readonly Symbol icon;
        private readonly bool primary;
        private bool hovering;
        private bool pressed;

        public RoleButton(string text, Symbol icon, bool primary = false)
        {
            this.icon = icon;
            this.primary = primary;
            Text = AccessibleName = text;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            ResizeRedraw = true;
            MouseEnter += (_, _) => { hovering = true; Invalidate(); };
            MouseLeave += (_, _) => { hovering = false; Invalidate(); };
            MouseDown += (_, e) => { pressed = e.Button == MouseButtons.Left; Invalidate(); };
            MouseCaptureChanged += (_, _) => { pressed = false; Invalidate(); };
            GotFocus += (_, _) => Invalidate();
            LostFocus += (_, _) => Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ink);
            var (width, height) = g.Prepare(this);
            var box = new RectangleF(1, 1, width - 2, height - 2);
            var fill = primary
                ? pressed ? Color.FromArgb(145, 23, 23) : hovering ? Color.FromArgb(171, 25, 25) : Accent
                : pressed ? Ink : hovering ? Color.FromArgb(58, 58, 58) : Surface;
            g.Box(box, fill, 8, primary ? null : Outline);
            if (Focused && ShowFocusCues)
                g.Box(RectangleF.Inflate(box, -3, -3), Color.Transparent, 5, Paper, 1.5f);
            var textWidth = g.MeasureString(Text, Strong, int.MaxValue, StringFormat.GenericTypographic).Width;
            float left = (width - textWidth - 26) / 2;
            g.IconAt(icon, Paper, left, (height - 18) / 2, 18);
            g.Write(Text, Strong, Paper, left + 26, 0, width - left - 30, height);
        }
    }
}
