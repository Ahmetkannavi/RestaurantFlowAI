using RestaurantFlowAI.Business;
using static RestaurantFlowAI.UI.Theme;

namespace RestaurantFlowAI.UI;

internal sealed class ForecastPage : UserControl
{
    private const string PickSource = "Tahmin için bir veri kaynağı seçin.";
    private readonly ComboBox source = new()
    {
        Name = "ForecastSource", AccessibleName = "Veri kaynağı", DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Top, TabIndex = 0
    };
    private readonly ActionButton run = new("Tahmini Çalıştır", Symbol.Forecast)
    {
        Name = "RunForecast", Enabled = false, Width = 200, TabIndex = 1
    };
    private readonly Label status = Line("ForecastStatus", PickSource, Body, SoftInk);
    private readonly Label amount = Line("ForecastAmount", "", Number, Accent);
    private readonly Label details = Line("ForecastDetails", "", Body, Ink);
    private readonly Label errors = Line("ForecastErrors", "", Body, SoftInk);

    public ForecastPage(ISalesForecastService service, bool academicDemo)
    {
        Name = "ForecastPage";
        AutoScroll = true;
        BackColor = Canvas;
        Font = FieldFont;
        source.Items.AddRange([academicDemo ? "Gösterim veritabanındaki siparişler" : "Restoran verileri", "Sentetik gösterim verisi"]);

        var layout = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(Card(Line("", "Günlük ciro tahmini", Section, Ink),
            Line("", "Veri kaynağı", Strong, Ink), source, run));
        layout.Controls.Add(Card(Line("", "Tahmin sonucu", Section, Ink), status, amount, details, errors));
        Controls.Add(layout);
        ResetResult();

        source.SelectedIndexChanged += (_, _) =>
        {
            run.Enabled = source.SelectedIndex >= 0;
            ResetResult();
            status.Text = $"Seçili kaynak: {source.SelectedItem}";
        };
        run.Click += async (_, _) =>
        {
            if (!run.Enabled) return;
            bool synthetic = source.SelectedIndex == 1;
            string selectedSource = source.SelectedItem!.ToString()!;
            source.Enabled = run.Enabled = false;
            ResetResult();
            status.Text = $"{selectedSource} ile tahmin hazırlanıyor…";
            try
            {
                var result = await Task.Run(synthetic ? service.ForecastDemo : (Func<SalesForecast>)service.ForecastToday);
                if (IsDisposed || Disposing) return;
                status.Text = $"Veri kaynağı: {(academicDemo && !synthetic ? selectedSource : result.SourceLabel)}";
                amount.Text = Money(result.ExpectedRevenue);
                details.Text = $"Hedef tarih: {result.TargetDay.ToString("d MMMM yyyy", Turkish)}";
                errors.Text = $"Geçmiş değerlendirmesi ({result.EvaluationDays} gün)\n" +
                    $"ML.NET modeli: {FormatErrors(result.Model)}\n" +
                    $"Önceki haftanın aynı günü: {FormatErrors(result.WeeklyBaseline)}";
                amount.Visible = details.Visible = errors.Visible = true;
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing) return;
                status.Text = $"Veri kaynağı: {selectedSource}\n{Feedback.Error(ex)}";
                status.ForeColor = Accent;
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                {
                    source.Enabled = run.Enabled = true;
                }
            }
        };
    }

    private void ResetResult()
    {
        amount.Visible = details.Visible = errors.Visible = false;
        amount.Text = details.Text = errors.Text = "";
        status.ForeColor = SoftInk;
    }

    private static string FormatErrors(ForecastErrors errors) =>
        $"MAE {errors.Mae.ToString("C2", Turkish)} · RMSE {errors.Rmse.ToString("C2", Turkish)}";

    private static Label Line(string name, string text, Font font, Color color) => new()
    {
        Name = name, Text = text, Font = font, ForeColor = color, AutoSize = true, Dock = DockStyle.Fill,
        Margin = new Padding(0, 0, 0, 8), TabStop = false
    };

    private static TableLayoutPanel Card(params Control[] rows)
    {
        var card = new TableLayoutPanel
        {
            AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1, BackColor = Paper,
            Padding = new Padding(16), Margin = new Padding(0, 0, 0, 12), BorderStyle = BorderStyle.FixedSingle
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var row in rows) card.Controls.Add(row);
        return card;
    }
}
