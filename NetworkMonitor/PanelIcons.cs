using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace NetworkMonitor
{
    /// <summary>
    /// Векторные значки для кнопок боковой панели. Геометрия задана
    /// в сетке 24×24 со штрихом 1.9 и округлыми концами, как у значков
    /// типов устройств в таблице.
    /// </summary>
    internal static class PanelIcons
    {
        public const string Plus = "plus";
        public const string Trash = "trash";
        public const string ArrowUp = "arrow-up";
        public const string ArrowDown = "arrow-down";
        public const string Scan = "scan";
        public const string Swap = "swap";
        public const string Bell = "bell";
        public const string Refresh = "refresh";
        public const string Moon = "moon";
        public const string Sun = "sun";

        private const float DesignSize = 24f;
        private const float Stroke = 1.9f;

        private static readonly Dictionary<string, Image> cache =
            new Dictionary<string, Image>(StringComparer.Ordinal);

        private static readonly object sync = new object();

        public static Image Get(string name, Color color, int size)
        {
            if (string.IsNullOrEmpty(name) || size <= 0)
                return null;

            string key = $"{name}|{color.ToArgb()}|{size}";

            lock (sync)
            {
                Image image;
                if (cache.TryGetValue(key, out image))
                    return image;

                image = Create(name, color, size);
                cache[key] = image;
                return image;
            }
        }

        private static Image Create(string name, Color color, int size)
        {
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                g.ScaleTransform(size / DesignSize, size / DesignSize);

                switch (name)
                {
                    case Plus:
                        DrawPlus(g, color);
                        break;
                    case Trash:
                        DrawTrash(g, color);
                        break;
                    case ArrowUp:
                        DrawArrowUp(g, color);
                        break;
                    case ArrowDown:
                        DrawArrowDown(g, color);
                        break;
                    case Scan:
                        DrawScan(g, color);
                        break;
                    case Swap:
                        DrawSwap(g, color);
                        break;
                    case Bell:
                        DrawBell(g, color);
                        break;
                    case Refresh:
                        DrawRefresh(g, color);
                        break;
                    case Moon:
                        DrawMoon(g, color);
                        break;
                    case Sun:
                        DrawSun(g, color);
                        break;
                }
            }

            return bitmap;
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

        private static void DrawPlus(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawLine(pen, 12f, 4.6f, 12f, 19.4f);
                g.DrawLine(pen, 4.6f, 12f, 19.4f, 12f);
            }
        }

        private static void DrawTrash(Graphics g, Color color)
        {
            const float left = 6.4f;
            const float right = 17.6f;
            const float top = 6.5f;
            const float bottom = 20.8f;
            const float corner = 2f;

            using (Pen pen = MakePen(color))
            using (GraphicsPath body = new GraphicsPath())
            {
                body.AddLine(left, top, left, bottom - corner);
                body.AddArc(left, bottom - corner * 2f, corner * 2f, corner * 2f, 180f, -90f);
                body.AddLine(left + corner, bottom, right - corner, bottom);
                body.AddArc(right - corner * 2f, bottom - corner * 2f, corner * 2f, corner * 2f, 90f, -90f);
                body.AddLine(right, bottom - corner, right, top);
                g.DrawPath(pen, body);

                g.DrawLine(pen, 3.8f, top, 20.2f, top);

                using (GraphicsPath handle = RoundedRect(9.1f, 3.7f, 5.8f, 2.8f, 1.1f))
                    g.DrawPath(pen, handle);

                g.DrawLine(pen, 10.1f, 10.2f, 10.1f, 17.2f);
                g.DrawLine(pen, 13.9f, 10.2f, 13.9f, 17.2f);
            }
        }

        private static void DrawArrowUp(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawLine(pen, 12f, 19.4f, 12f, 5f);
                g.DrawLines(pen, new[]
                {
                    new PointF(6.2f, 10.8f),
                    new PointF(12f, 5f),
                    new PointF(17.8f, 10.8f)
                });
            }
        }

        private static void DrawArrowDown(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawLine(pen, 12f, 4.6f, 12f, 19f);
                g.DrawLines(pen, new[]
                {
                    new PointF(6.2f, 13.2f),
                    new PointF(12f, 19f),
                    new PointF(17.8f, 13.2f)
                });
            }
        }

        // Мишень: внешнее кольцо, внутреннее кольцо и точка в центре.
        private static void DrawScan(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.DrawEllipse(pen, 4.4f, 4.4f, 15.2f, 15.2f);
                g.DrawEllipse(pen, 8.2f, 8.2f, 7.6f, 7.6f);
                g.FillEllipse(brush, 10.9f, 10.9f, 2.2f, 2.2f);
            }
        }

        private static void DrawSwap(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawLine(pen, 4f, 8f, 20f, 8f);
                g.DrawLines(pen, new[]
                {
                    new PointF(15.8f, 3.8f),
                    new PointF(20f, 8f),
                    new PointF(15.8f, 12.2f)
                });

                g.DrawLine(pen, 20f, 16f, 4f, 16f);
                g.DrawLines(pen, new[]
                {
                    new PointF(8.2f, 11.8f),
                    new PointF(4f, 16f),
                    new PointF(8.2f, 20.2f)
                });
            }
        }

        private static void DrawBell(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawArc(pen, 6.2f, 3f, 11.6f, 11.6f, 180f, 180f);

                using (GraphicsPath sides = new GraphicsPath())
                {
                    sides.AddBezier(6.2f, 8.8f, 6.2f, 13.2f, 5.6f, 16.2f, 4f, 18.3f);
                    sides.AddLine(4f, 18.3f, 20f, 18.3f);
                    sides.AddBezier(20f, 18.3f, 18.4f, 16.2f, 17.8f, 13.2f, 17.8f, 8.8f);
                    g.DrawPath(pen, sides);
                }

                g.DrawArc(pen, 10f, 18.3f, 4f, 4f, 0f, 180f);
            }
        }

        private static void DrawRefresh(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawArc(pen, 3f, 3f, 18f, 18f, 19.45f, 295.55f);
                g.DrawLine(pen, 18.37f, 5.64f, 23f, 10f);
                g.DrawLines(pen, new[]
                {
                    new PointF(23f, 4f),
                    new PointF(23f, 10f),
                    new PointF(17f, 10f)
                });
            }
        }

        // Полумесяц: внешний круг минус смещённый внутренний.
        private static void DrawMoon(Graphics g, Color color)
        {
            using (GraphicsPath path = new GraphicsPath(FillMode.Alternate))
            using (SolidBrush brush = new SolidBrush(color))
            {
                path.AddEllipse(4.2f, 3.2f, 15.6f, 15.6f);
                path.AddEllipse(8.8f, 1.2f, 14.2f, 14.2f);
                g.FillPath(brush, path);
            }
        }

        // Солнце: круг и восемь лучей.
        private static void DrawSun(Graphics g, Color color)
        {
            using (Pen pen = MakePen(color))
            {
                g.DrawEllipse(pen, 8.1f, 8.1f, 7.8f, 7.8f);

                for (int index = 0; index < 8; index++)
                {
                    double angle = index * Math.PI / 4.0;
                    float cos = (float)Math.Cos(angle);
                    float sin = (float)Math.Sin(angle);
                    g.DrawLine(
                        pen,
                        12f + cos * 6.9f,
                        12f + sin * 6.9f,
                        12f + cos * 9.9f,
                        12f + sin * 9.9f);
                }
            }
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
