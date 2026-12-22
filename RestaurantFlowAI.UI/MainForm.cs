using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

public partial class MainForm : Form
{
    private readonly IDashboardService service;
    private readonly Sidebar menu;
    private readonly PageHeader header = new();
    private readonly Dashboard dashboard = new();
    private readonly MessagePanel notice = new();
    private readonly MenuPage? catalog;
    private readonly TablePage? tables;
    private readonly OrderPage? orders;
    private readonly KitchenPage? kitchen;
    private readonly PaymentPage? payment;
    private readonly ForecastPage? forecast;
    private readonly System.Windows.Forms.Timer poll = new() { Interval = 8000 };
    private int[] allowed = [0, 1, 2, 3, 4, 5, 6];
    private readonly bool academicDemo;
    public bool LogOutRequested { get; private set; }
    private int current;
    private Task? dashboardRefresh;
    private string? error;
    private string date = RestaurantTime.Local(DateTime.UtcNow).ToString("d MMMM yyyy • dddd", Turkish);

    public MainForm(RestaurantServices services, RestaurantSession? session = null) : this(services.Dashboard)
    {
        academicDemo = session?.IsAcademicDemo == true;
        var role = session?.Role ?? StaffRole.Administrator;
        allowed = role switch
        {
            StaffRole.Waiter => [3, 5],
            StaffRole.Cook => [4],
            _ => [0, 1, 2, 3, 4, 5, 6]
        };
        if (role == StaffRole.Administrator)
        {
            catalog = new MenuPage(services.Categories, services.Products) { TabIndex = 2 };
            tables = new TablePage(services.Tables, services.Orders, RefreshAfterTableChangeAsync, OpenPayment) { TabIndex = 2 };
            forecast = new ForecastPage(services.Forecasts, academicDemo) { TabIndex = 2 };
            Controls.AddRange([catalog, tables, forecast]);
        }
        if (role != StaffRole.Cook)
        {
            orders = new OrderPage(services, OpenPayment, waiterLayout: true,
                availableTableLabel: role == StaffRole.Administrator ? "Müsait" : "Boş");
            payment = new PaymentPage(services.Orders, services.Payments,
                role == StaffRole.Administrator ? RefreshAfterTableChangeAsync : () => Task.CompletedTask);
            Controls.AddRange([orders, payment]);
        }
        if (role != StaffRole.Waiter)
        {
            kitchen = new KitchenPage(services.Kitchen);
            Controls.Add(kitchen);
        }
        if (session != null)
        {
            var title = role switch { StaffRole.Administrator => "Yönetici", StaffRole.Waiter => "Garson", _ => "Aşçı" };
            menu.SetSession(allowed, $"{title} · {session.Username}", () =>
            {
                LogOutRequested = true;
                Close();
            });
        }
        poll.Tick += async (_, _) => { if (Visible && Operation is { } page) await page.ReloadAsync(); };
        current = allowed[0];
        Navigate(current);
    }

    private ManagementPage? Management => current switch { 1 => catalog, 2 => tables, _ => null };
    private OperationsPage? Operation => current switch { 3 => orders, 4 => kitchen, 5 => payment, _ => null };

    private void OpenPayment(int orderId)
    {
        if (payment is null || !allowed.Contains(5)) return;
        payment.SelectOrder(orderId);
        Navigate(5, true);
    }

    public MainForm(IDashboardService service)
    {
        this.service = service;
        InitializeComponent();
        BackColor = Canvas;
        DoubleBuffered = true;
        menu = new Sidebar(i => Navigate(i)) { TabIndex = 0 };
        header.TabIndex = 1;
        dashboard.TabIndex = notice.TabIndex = 2;
        header.Reload.Click += async (_, _) =>
        {
            if (Management is { } page) await page.ReloadAsync();
            else if (Operation is { } operations) await operations.ReloadAsync();
            else await RefreshAsync();
        };
        notice.Back.Click += (_, _) => Navigate(0, true);
        Controls.AddRange([menu, header, dashboard, notice]);
        Navigate(0);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        poll.Start();
        if (Operation is { } page) await page.ReloadAsync();
        else if (current == 0) await RefreshAsync();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(this).WorkingArea;
        if (Width >= area.Width || Height >= area.Height) WindowState = FormWindowState.Maximized;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (menu == null || WindowState == FormWindowState.Minimized) return;
        var w = ClientSize.Width;
        var h = ClientSize.Height;
        var gap = this.Px(w < this.Px(1150) ? 16 : Inset);
        int side = Math.Clamp(w * 155 / 800, this.Px(210), this.Px(288));
        int top = Math.Clamp(h * 61 / 480, this.Px(76), this.Px(106));
        menu.SetBounds(0, 0, side, h);
        header.SetBounds(side + gap, 0, w - side - 2 * gap, top);
        dashboard.Bounds = notice.Bounds = new Rectangle(header.Left, top, header.Width, h - top - gap);
        if (catalog != null) catalog.Bounds = dashboard.Bounds;
        if (tables != null) tables.Bounds = dashboard.Bounds;
        if (orders != null) orders.Bounds = dashboard.Bounds;
        if (kitchen != null) kitchen.Bounds = dashboard.Bounds;
        if (payment != null) payment.Bounds = dashboard.Bounds;
        if (forecast != null) forecast.Bounds = dashboard.Bounds;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F5 && (current == 0 || Management != null || Operation != null))
        {
            header.Reload.PerformClick();
            return true;
        }
        if ((keyData & Keys.Modifiers) == Keys.Alt && (keyData & Keys.KeyCode) is >= Keys.D1 and <= Keys.D7)
        {
            Navigate((keyData & Keys.KeyCode) - Keys.D1, true);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Navigate(int index, bool focus = false)
    {
        if (!allowed.Contains(index) || (index != current && (Management?.Busy == true || Operation?.Busy == true))) return;
        bool changed = current != index;
        current = index;
        var page = menu.SelectPage(index, focus);
        Text = $"{page.Title} — RestaurantFlow AI{(academicDemo ? " · Akademik Gösterim" : "")}";
        header.ShowTitle(page.Title, date);
        header.Reload.Visible = index == 0 || Management != null || Operation != null;
        if (catalog != null) catalog.Visible = index == 1;
        if (tables != null) tables.Visible = index == 2;
        if (orders != null) orders.Visible = index == 3;
        if (kitchen != null) kitchen.Visible = index == 4;
        if (payment != null) payment.Visible = index == 5;
        if (forecast != null) forecast.Visible = index == 6;
        if (index == 6 && forecast != null)
        {
            notice.Visible = dashboard.Visible = false;
            return;
        }
        if (Operation is { } operations)
        {
            notice.Visible = dashboard.Visible = false;
            if (changed || focus) _ = operations.ReloadAsync();
            return;
        }
        if (Management is { } management)
        {
            notice.Visible = dashboard.Visible = false;
            if (changed) _ = management.ReloadAsync();
            return;
        }
        if (changed && current == 0 && catalog != null) _ = RefreshAsync();
        if (index != 0)
            notice.Display(page.Icon, "Bu ekran henüz hazır değil", $"{page.Title} işlevleri sonraki aşamada eklenecek.", true);
        else if (error != null)
            notice.Display(Symbol.Warning, "Kontrol paneli yüklenemedi", error + " Yeniden denemek için F5’e basın.", false);
        else if (!dashboard.Loaded)
            notice.Display(Symbol.Clock, "Kontrol paneli yükleniyor", "Siparişler ve masa bilgileri okunuyor.", false);

        bool showData = index == 0 && error == null && dashboard.Loaded;
        dashboard.Visible = showData;
        notice.Visible = !showData;
    }

    private Task RefreshAsync() =>
        dashboardRefresh is { IsCompleted: false } ? dashboardRefresh : dashboardRefresh = ReadDashboardAsync();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel |= Management?.Busy == true || Operation?.Busy == true;
            if (!e.Cancel && orders?.HasDraft == true)
                e.Cancel = !Feedback.Confirm(this, "Mutfağa gönderilmemiş sipariş taslağı silinsin mi?");
        }
        if (e.Cancel) LogOutRequested = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) poll?.Dispose();
        base.Dispose(disposing);
    }

    private async Task RefreshAfterTableChangeAsync()
    {
        if (dashboardRefresh is { IsCompleted: false } pending) await pending;
        await RefreshAsync();
    }

    private async Task ReadDashboardAsync()
    {
        if (IsDisposed || Disposing) return;
        bool restoreFocus = header.Reload.Focused;
        header.Reload.Enabled = false;
        header.Reload.Text = "Okunuyor";
        header.SetUpdate("Yenileniyor…");
        try
        {
            var data = await Task.Run(service.Get);
            if (IsDisposed || Disposing) return;
            dashboard.Bind(data);
            date = data.Today.ToString("d MMMM yyyy • dddd", Turkish);
            header.SetUpdate(RestaurantTime.Local(DateTime.UtcNow).ToString("HH:mm:ss", Turkish));
            error = null;
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            error = Feedback.Error(ex);
            header.SetUpdate("Yenilenemedi");
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                header.Reload.Enabled = true;
                header.Reload.Text = "Yenile";
                Navigate(current);
                if (restoreFocus && current == 0 && !menu.ContainsFocus) header.Reload.Focus();
            }
        }
    }
}
