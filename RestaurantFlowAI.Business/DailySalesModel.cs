using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace RestaurantFlowAI.Business;

internal static class DailySalesModel
{
    private const int Window = 7;
    private const int Holdout = 14;
    private const int MinimumDays = 56;

    private sealed class Row
    {
        [VectorType(11)]
        public float[] Features { get; init; } = [];
        public float Label { get; init; }
    }

    private sealed class Output
    {
        public float Score { get; set; }
    }

    public static SalesForecast Forecast(IReadOnlyList<DailySales> days, SalesSource source)
    {
        if (days.Count < MinimumDays)
            throw new BusinessException("Tahmin için en az 56 tamamlanmış takvim günü gerekir.");
        for (var i = 0; i < days.Count; i++)
        {
            if (days[i].Revenue < 0 || (i > 0 && days[i].Day.DayNumber != days[i - 1].Day.DayNumber + 1))
                throw new BusinessException("Satış günleri ardışık, tutarlar sıfır veya pozitif olmalıdır.");
        }

        var split = days.Count - Holdout;
        if (days.Take(split).Skip(Window).Count(day => day.Revenue > 0) < 21)
            throw new BusinessException("Eğitim bölümünde en az 21 satış günü gerekir.");

        // Ölçek ve katsayılar yalnızca değerlendirme öncesindeki kayıtlardan öğrenilir.
        using var model = Train(days, split, out var scale);
        var errors = new List<double>();
        var baseline = new List<double>();
        for (var i = split; i < days.Count; i++)
        {
            var prediction = Predict(model, Features(days, i, scale), scale);
            errors.Add(prediction - (double)days[i].Revenue);
            baseline.Add((double)(days[i - Window].Revenue - days[i].Revenue));
        }

        using var finalModel = Train(days, days.Count, out var finalScale);
        var next = Predict(finalModel, Features(days, days.Count, finalScale), finalScale);
        return new SalesForecast(days[^1].Day.AddDays(1), decimal.Round((decimal)next, 2), source,
            days.Count, split - Window, days.Count - Window, Holdout, Metrics(errors), Metrics(baseline));
    }

    private static PredictionEngine<Row, Output> Train(IReadOnlyList<DailySales> days, int count, out float scale)
    {
        var ml = new MLContext(seed: 42);
        var maximum = (float)days.Take(count).Max(day => day.Revenue);
        scale = maximum;
        var rows = Enumerable.Range(Window, count - Window).Select(i => new Row
        {
            Features = Features(days, i, maximum),
            Label = (float)days[i].Revenue / maximum
        }).ToArray();
        var trainer = ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
        {
            NumberOfThreads = 1,
            MaximumNumberOfIterations = 200
        });
        var model = trainer.Fit(ml.Data.LoadFromEnumerable(rows));
        return ml.Model.CreatePredictionEngine<Row, Output>(model);
    }

    private static float[] Features(IReadOnlyList<DailySales> days, int index, float scale)
    {
        var values = new float[11];
        var date = days[index - 1].Day.AddDays(1);
        values[(int)date.DayOfWeek] = 1;
        values[7] = index / 365f;
        values[8] = (float)days[index - 1].Revenue / scale;
        values[9] = (float)days[index - Window].Revenue / scale;
        for (var lag = 1; lag <= Window; lag++)
            values[10] += (float)days[index - lag].Revenue / scale / Window;
        return values;
    }

    private static double Predict(PredictionEngine<Row, Output> model, float[] features, float scale)
    {
        var score = model.Predict(new Row { Features = features }).Score;
        var predicted = Math.Max(0, (double)score * scale);
        if (!double.IsFinite(predicted) || predicted >= (double)decimal.MaxValue)
            throw new BusinessException("Bu verilerle geçerli bir satış tahmini üretilemedi.");
        return predicted;
    }

    private static ForecastErrors Metrics(List<double> errors) =>
        new(errors.Average(Math.Abs), Math.Sqrt(errors.Average(error => error * error)));
}
