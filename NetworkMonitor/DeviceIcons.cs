using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace NetworkMonitor
{
    /// <summary>
    /// Векторные значки типов устройств для таблицы. Геометрия повторяет
    /// SVG-символы утверждённого макета (viewBox 24×24, штрих 1.8),
    /// поэтому внешний вид совпадает со согласованным скриншотом.
    /// </summary>
    internal static class DeviceIcons
    {
        private const int IconSize = 16;
        private const float DesignSize = 24f;
        private const float Scale = IconSize / DesignSize;
        private const float Stroke = 1.8f;

        private static readonly Dictionary<string, Image> cache =
            new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        private static readonly object sync = new object();

        public static Image Get(string iconName)
        {
            string key = Normalize(iconName);

            lock (sync)
            {
                Image image;
                if (cache.TryGetValue(key, out image))
                    return image;

                image = Create(key);
                cache[key] = image;
                return image;
            }
        }

        private static string Normalize(string iconName)
        {
            switch ((iconName ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "router":
                    return "Router";
                case "server":
                    return "Server";
                case "printer":
                    return "Printer";
                case "switch":
                    return "Switch";
                case "telephone":
                    return "Telephone";
                default:
                    return "Computer";
            }
        }

        private static Image Create(string key)
        {
            Bitmap bitmap = new Bitmap(IconSize, IconSize);

            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(Scale, Scale);

                switch (key)
                {
                    case "Router":
                        DrawRouter(g);
                        break;
                    case "Server":
                        DrawServer(g);
                        break;
                    case "Printer":
                        DrawPrinter(g);
                        break;
                    case "Switch":
                        DrawSwitch(g);
                        break;
                    case "Telephone":
                        DrawTelephone(g);
                        break;
                    default:
                        DrawComputer(g);
                        break;
                }
            }

            return bitmap;
        }

        // rect 3,4 18×12 r2 + стойка
        private static void DrawComputer(Graphics g)
        {
            Color color = Color.FromArgb(100, 116, 139);

            using (Pen pen = MakePen(color))
            using (GraphicsPath body = RoundedRect(3f, 4f, 18f, 12f, 2f))
            {
                g.DrawPath(pen, body);
                g.DrawLine(pen, 12f, 16f, 12f, 20f);
                g.DrawLine(pen, 8f, 20f, 16f, 20f);
            }
        }

        // rect 3,13 18×7 r2 + антенна + Wi-Fi-дуги + индикаторы
        private static void DrawRouter(Graphics g)
        {
            Color color = Color.FromArgb(109, 91, 208);

            using (Pen pen = MakePen(color))
            using (SolidBrush brush = new SolidBrush(color))
            using (GraphicsPath body = RoundedRect(3f, 13f, 18f, 7f, 2f))
            {
                g.DrawPath(pen, body);
                g.DrawLine(pen, 12f, 13f, 12f, 9f);
                g.DrawArc(pen, 7f, 1.5f, 10f, 10f, 180f, 180f);
                g.DrawArc(pen, 9.5f, 6f, 5f, 5f, 180f, 180f);

                FillDot(g, brush, 7f, 16.5f);
                FillDot(g, brush, 11f, 16.5f);
            }
        }

        // два блока 4,4/4,14 16×6 r1.5 + индикаторы и линии
        private static void DrawServer(Graphics g)
        {
            Color color = Color.FromArgb(31, 157, 97);

            using (Pen pen = MakePen(color))
            using (SolidBrush brush = new SolidBrush(color))
            using (GraphicsPath top = RoundedRect(4f, 4f, 16f, 6f, 1.5f))
            using (GraphicsPath bottom = RoundedRect(4f, 14f, 16f, 6f, 1.5f))
            {
                g.DrawPath(pen, top);
                g.DrawPath(pen, bottom);

                FillDot(g, brush, 8f, 7f);
                FillDot(g, brush, 8f, 17f);

                g.DrawLine(pen, 12f, 7f, 17f, 7f);
                g.DrawLine(pen, 12f, 17f, 17f, 17f);
            }
        }

        // лоток подачи + корпус 4,8 16×8 r2 + вывод 7,16 10×4 + индикатор
        private static void DrawPrinter(Graphics g)
        {
            Color color = Color.FromArgb(183, 121, 31);

            using (Pen pen = MakePen(color))
            using (SolidBrush brush = new SolidBrush(color))
            using (GraphicsPath body = RoundedRect(4f, 8f, 16f, 8f, 2f))
            {
                g.DrawPath(pen, body);
                g.DrawLine(pen, 7f, 8f, 7f, 4f);
                g.DrawLine(pen, 7f, 4f, 17f, 4f);
                g.DrawLine(pen, 17f, 4f, 17f, 8f);
                g.DrawRectangle(pen, 7f, 16f, 10f, 4f);

                FillDot(g, brush, 17f, 11f);
            }
        }

        // корпус 3,7 18×10 r2 + четыре вертикальных порта
        private static void DrawSwitch(Graphics g)
        {
            Color color = Color.FromArgb(47, 111, 237);

            using (Pen pen = MakePen(color))
            using (GraphicsPath body = RoundedRect(3f, 7f, 18f, 10f, 2f))
            {
                g.DrawPath(pen, body);
                g.DrawLine(pen, 7f, 10f, 7f, 14f);
                g.DrawLine(pen, 11f, 10f, 11f, 14f);
                g.DrawLine(pen, 15f, 10f, 15f, 14f);
                g.DrawLine(pen, 19f, 10f, 19f, 14f);
            }
        }

        // корпус 7,3 10×18 r2 + линия динамика
        private static void DrawTelephone(Graphics g)
        {
            Color color = Color.FromArgb(14, 116, 144);

            using (Pen pen = MakePen(color))
            using (GraphicsPath body = RoundedRect(7f, 3f, 10f, 18f, 2f))
            {
                g.DrawPath(pen, body);
                g.DrawLine(pen, 10f, 18f, 14f, 18f);
            }
        }

        private static void FillDot(Graphics g, Brush brush, float x, float y)
        {
            const float radius = Stroke / 2f;
            g.FillEllipse(brush, x - radius, y - radius, radius * 2f, radius * 2f);
        }

        private static Pen MakePen(Color color)
        {
            return new Pen(color, Stroke)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
        }

        private static GraphicsPath RoundedRect(float x, float y, float width, float height, float radius)
        {
            float diameter = radius * 2f;
            GraphicsPath path = new GraphicsPath();

            path.AddArc(x, y, diameter, diameter, 180f, 90f);
            path.AddArc(x + width - diameter, y, diameter, diameter, 270f, 90f);
            path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(x, y + height - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();

            return path;
        }
    }
}
