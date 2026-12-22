using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

public sealed class RoleSelectionForm : Form
{
    private static readonly Color Secondary = Color.FromArgb(163, 163, 163);
    private static readonly Color Surface = Color.FromArgb(48, 48, 48);
    private static readonly Color Outline = Color.FromArgb(72, 72, 72);
    private static readonly Font HeadingFont = new("Segoe UI", 21, FontStyle.Bold);
    private static readonly Font DetailFont = new("Segoe UI", 11);
    private readonly Label heading = LabelFor("Hoş Geldiniz", Paper, HeadingFont);
    private readonly Label detail = LabelFor("Devam etmek için giriş türünü seçin.", Secondary, DetailFont);
    private readonly RoleButton manager = new("Yöneticiyim", Symbol.Manager, true) { TabIndex = 0 };
    private readonly RoleButton waiter = new("Garsonum", Symbol.Serve) { TabIndex = 1 };
    private readonly RoleButton cook = new("Aşçıyım", Symbol.Kitchen) { TabIndex = 2 };
    private readonly Label userLabel = LabelFor("Kullanıcı adı", Paper, DetailFont);
    private readonly Label passwordLabel = LabelFor("Parola", Paper, DetailFont);
    private readonly TextBox username = Input("Kullanıcı adı", 0);
    private readonly TextBox password = Input("Parola", 1);
    private readonly RoleButton signIn = new("Giriş Yap", Symbol.Complete, true) { TabIndex = 2 };
    private readonly RoleAccounts accounts;
    private StaffRole selectedRole;
    private bool busy;
    public RestaurantSession? Session { get; private set; }
    private readonly RoleButton back = new("Geri Dön", Symbol.Back) { TabIndex = 3 };
    private Control? previous;

    public RoleSelectionForm(RoleAccounts accounts)
    {
        this.accounts = accounts;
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

        password.UseSystemPasswordChar = true;
        password.MaxLength = 128;
        username.MaxLength = 64;
        userLabel.TextAlign = passwordLabel.TextAlign = ContentAlignment.MiddleLeft;
        Controls.AddRange([heading, detail, manager, waiter, cook, userLabel, username, passwordLabel, password, signIn, back]);
        ToggleLogin(false);
        manager.Click += (_, _) => ShowPage(manager, StaffRole.Administrator, "Yönetici Girişi");
        waiter.Click += (_, _) => ShowPage(waiter, StaffRole.Waiter, "Garson Girişi");
        cook.Click += (_, _) => ShowPage(cook, StaffRole.Cook, "Aşçı Girişi");
        back.Click += (_, _) => ShowHome();
        signIn.Click += async (_, _) => await SignInAsync();
    }

    private static TextBox Input(string label, int tab) => new()
    {
        Name = tab == 0 ? "Username" : "Password", AccessibleName = label, TabIndex = tab, Font = DetailFont,
        BackColor = Surface, ForeColor = Paper, BorderStyle = BorderStyle.FixedSingle
    };

    private async Task SignInAsync()
    {
        if (busy) return;
        busy = true;
        signIn.Enabled = back.Enabled = username.Enabled = password.Enabled = false;
        string secret = password.Text;
        password.Clear();
        try { Session = await accounts.SignInAsync(selectedRole, username.Text, secret); }
        catch (Exception ex)
        {
            detail.Text = ex is BusinessException ? ex.Message : "Hesap ayarları okunamadı.";
        }
        finally
        {
            busy = false;
            signIn.Enabled = back.Enabled = username.Enabled = password.Enabled = true;
        }
        if (Session is not null) DialogResult = DialogResult.OK;
        else password.Focus();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (busy) e.Cancel = true;
    }
    private static Label LabelFor(string text, Color color, Font font) => new()
    {
        Text = text, ForeColor = color, BackColor = Ink, TextAlign = ContentAlignment.MiddleCenter,
        Font = font,
        UseMnemonic = false
    };

    private void ShowPage(Control source, StaffRole role, string title)
    {
        previous = source;
        selectedRole = role;
        heading.Text = AccessibleName = title;
        detail.Text = accounts.IsConfigured ? "Kullanıcı adınızı ve parolanızı girin."
            : "Rol hesapları kurulmadı. Yerel hesap kurulumunu çalıştırın.";
        username.Text = RoleAccounts.Username(role);
        manager.Hide();
        waiter.Hide();
        cook.Hide();
        ToggleLogin(true);
        AcceptButton = signIn;
        PerformLayout();
        password.Focus();
    }

    private void ShowHome()
    {
        var focus = previous;
        previous = null;
        heading.Text = "Hoş Geldiniz";
        detail.Text = "Devam etmek için giriş türünü seçin.";
        AccessibleName = "Giriş türü seçimi";
        password.Clear();
        username.Clear();
        ToggleLogin(false);
        AcceptButton = null;
        manager.Show();
        waiter.Show();
        cook.Show();
        PerformLayout();
        focus?.Focus();
    }

    private void ToggleLogin(bool show) =>
        username.Visible = password.Visible = userLabel.Visible = passwordLabel.Visible = signIn.Visible = back.Visible = show;

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData != Keys.Escape || previous is null) return base.ProcessDialogKey(keyData);
        if (!busy) ShowHome();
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
        if (Controls.Count != 11) return;
        int width = Math.Min(this.Px(396), ClientSize.Width - this.Px(48));
        int left = (ClientSize.Width - width) / 2;
        bool home = previous is null;

        int groupHeight = home ? 212 : 328;
        int top = (ClientSize.Height - this.Px(groupHeight)) / 2;
        heading.SetBounds(left, top, width, this.Px(40));
        detail.SetBounds(left, top + this.Px(48), width, this.Px(home ? 26 : 42));

        if (home)
        {
            int gap = this.Px(12);
            int half = (width - gap) / 2;
            manager.SetBounds(left, top + this.Px(98), width, this.Px(54));
            waiter.SetBounds(left, top + this.Px(164), half, this.Px(48));
            cook.SetBounds(left + width - half, waiter.Top, half, waiter.Height);
        }
        else
        {
            userLabel.SetBounds(left, top + this.Px(96), width, this.Px(25));
            username.SetBounds(left, top + this.Px(123), width, username.PreferredHeight);
            passwordLabel.SetBounds(left, top + this.Px(158), width, this.Px(25));
            password.SetBounds(left, top + this.Px(185), width, password.PreferredHeight);
            signIn.SetBounds(left, top + this.Px(228), width, this.Px(48));
            back.SetBounds(left, top + this.Px(286), width, this.Px(42));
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
