using System.Drawing.Drawing2D;

namespace RestaurantFlowAI.UI;

internal enum Symbol
{
    Panel, Menu, Table, Receipt, Kitchen, Card, Forecast, Serve, Refresh, Calendar,
    Clock, Wallet, Complete, Active, Empty, Occupied, Average, Coffee, Warning, Back, Add, Edit, Delete, Power, Manager
}

internal static class Symbols
{
    // Aynı 24 birimlik ızgara hem menü simgelerini hem servis kapağı amblemini taşır.
    public static void IconAt(this Graphics g, Symbol symbol, Color color, float x, float y, float size)
    {
        var state = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(size / 24, size / 24);
        using var p = new Pen(color, 1.7f)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        };
        void Line(float x1, float y1, float x2, float y2) => g.DrawLine(p, x1, y1, x2, y2);
        void Rect(int left, int top, int width, int height, int radius = 2) =>
            g.DrawRoundedRectangle(p, new Rectangle(left, top, width, height), new Size(radius, radius));
        void Check() => g.DrawLines(p, new Point[] { new(8, 12), new(11, 15), new(16, 9) });

        switch (symbol)
        {
            case Symbol.Manager:
                g.DrawEllipse(p, 8, 2, 8, 8);
                g.DrawArc(p, 3, 13, 18, 16, 180, 180);
                Line(9, 13, 12, 17); Line(15, 13, 12, 17); Line(12, 17, 12, 21);
                break;
            case Symbol.Serve:
                g.DrawArc(p, 3, 6, 18, 18, 180, 180);
                Line(3, 15, 21, 15); Line(1, 19, 23, 19); Line(11, 3, 13, 3);
                break;
            case Symbol.Panel:
                Rect(3, 3, 7, 7); Rect(14, 3, 7, 7); Rect(3, 14, 7, 7); Rect(14, 14, 7, 7);
                break;
            case Symbol.Menu:
                Rect(4, 3, 16, 18); Line(8, 3, 8, 21); Line(11, 8, 17, 8); Line(11, 12, 15, 12);
                break;
            case Symbol.Table:
            case Symbol.Empty:
            case Symbol.Occupied:
                Rect(2, 8, 20, 4, 1); Line(6, 12, 4, 21); Line(18, 12, 20, 21); Line(6, 17, 18, 17);
                if (symbol == Symbol.Occupied) g.DrawArc(p, 8, 3, 8, 8, 180, 180);
                break;
            case Symbol.Receipt:
                g.DrawLines(p, new Point[] { new(4, 3), new(8, 5), new(12, 3), new(16, 5), new(20, 3),
                    new(20, 21), new(16, 19), new(12, 21), new(8, 19), new(4, 21), new(4, 3) });
                Line(8, 10, 16, 10); Line(8, 14, 13, 14);
                break;
            case Symbol.Kitchen:
                using (var hat = new GraphicsPath())
                {
                    hat.AddArc(2, 5, 9, 9, 90, 195);
                    hat.AddArc(7, 2, 10, 10, 198, 144);
                    hat.AddArc(13, 5, 9, 9, 255, 195);
                    hat.AddLines(new Point[] { new(18, 14), new(18, 21), new(6, 21), new(6, 14) });
                    hat.CloseFigure();
                    g.DrawPath(p, hat);
                }
                Line(6, 17, 18, 17);
                break;
            case Symbol.Card:
                Rect(2, 5, 20, 14, 3); Line(2, 10, 22, 10); Line(6, 15, 10, 15);
                break;
            case Symbol.Forecast:
                g.DrawLines(p, new Point[] { new(10, 3), new(12, 10), new(19, 12), new(12, 14),
                    new(10, 21), new(8, 14), new(1, 12), new(8, 10), new(10, 3) });
                Line(19, 2, 19, 8); Line(16, 5, 22, 5); Line(19, 17, 19, 21); Line(17, 19, 21, 19);
                break;
            case Symbol.Refresh:
                g.DrawArc(p, 4, 4, 16, 16, 182, 145); Line(19, 3, 19, 8); Line(14, 8, 19, 8);
                g.DrawArc(p, 4, 4, 16, 16, 2, 145); Line(5, 21, 5, 16); Line(10, 16, 5, 16);
                break;
            case Symbol.Calendar:
                Rect(3, 5, 18, 16); Line(3, 10, 21, 10); Line(8, 3, 8, 7); Line(16, 3, 16, 7);
                break;
            case Symbol.Clock:
            case Symbol.Active:
                g.DrawEllipse(p, 3, 3, 18, 18); Line(12, 7, 12, 12); Line(12, 12, 16, 14);
                break;
            case Symbol.Wallet:
                Rect(3, 7, 18, 14); Rect(15, 12, 6, 4, 1); Line(4, 7, 17, 3); Line(17, 3, 18, 7);
                break;
            case Symbol.Complete:
                g.DrawEllipse(p, 3, 3, 18, 18); Check();
                break;
            case Symbol.Average:
                Line(3, 20, 21, 20); p.Width = 3;
                Line(6, 16, 6, 12); Line(12, 16, 12, 4); Line(18, 16, 18, 8);
                break;
            case Symbol.Coffee:
                g.DrawArc(p, 4, 6, 13, 12, 0, 180);
                Line(4, 12, 4, 8); Line(4, 8, 17, 8); Line(17, 8, 17, 12);
                g.DrawArc(p, 14, 8, 7, 6, -90, 180); Line(2, 21, 20, 21);
                Line(8, 2, 8, 4); Line(13, 2, 13, 4);
                break;
            case Symbol.Warning:
                g.DrawEllipse(p, 3, 3, 18, 18); Line(12, 7, 12, 13); Line(12, 16, 12, 16.2f);
                break;
            case Symbol.Add:
                Line(4, 12, 20, 12); Line(12, 4, 12, 20);
                break;
            case Symbol.Edit:
                g.DrawLines(p, new Point[] { new(4, 16), new(17, 3), new(21, 7), new(8, 20), new(3, 21), new(4, 16) });
                Line(14, 6, 18, 10);
                break;
            case Symbol.Delete:
                Line(3, 6, 21, 6); Line(9, 3, 15, 3); Rect(6, 6, 12, 15);
                Line(10, 10, 10, 17); Line(14, 10, 14, 17);
                break;
            case Symbol.Power:
                g.DrawArc(p, 3, 3, 18, 18, -55, 290); Line(12, 2, 12, 11);
                break;
            case Symbol.Back:
                Line(3, 12, 21, 12); Line(3, 12, 10, 5); Line(3, 12, 10, 19);
                break;
        }
        g.Restore(state);
    }
}
