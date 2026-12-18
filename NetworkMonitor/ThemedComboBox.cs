using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Выпадающий список, у которого кнопка со стрелкой перекрашивается
    /// под тёмную тему: стандартный ComboBox всегда рисует её системным
    /// светлым цветом и игнорирует BackColor.
    /// В светлой теме выглядит и ведёт себя как обычный ComboBox.
    /// </summary>
    public sealed class ThemedComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private const int ArrowAreaWidth = 22;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WM_PAINT &&
                ThemeManager.IsDark &&
                DropDownStyle == ComboBoxStyle.DropDownList)
            {
                PaintArrowArea();
            }
        }

        private void PaintArrowArea()
        {
            if (!IsHandleCreated || Width <= ArrowAreaWidth || Height <= 2)
                return;

            Rectangle bounds = ClientRectangle;
            Rectangle button = new Rectangle(
                bounds.Right - ArrowAreaWidth, bounds.Top + 1,
                ArrowAreaWidth - 1, bounds.Height - 2);

            using (Graphics graphics = Graphics.FromHwnd(Handle))
            {
                SmoothingMode previous = graphics.SmoothingMode;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                try
                {
                    using (var background = new SolidBrush(ThemeManager.Surface))
                        graphics.FillRectangle(background, button);

                    using (var separator = new Pen(ThemeManager.Line))
                    {
                        graphics.DrawLine(
                            separator,
                            button.Left,
                            button.Top,
                            button.Left,
                            button.Bottom - 1);
                    }

                    float centerX = button.Left + button.Width / 2f;
                    float centerY = button.Top + button.Height / 2f;

                    using (var pen = new Pen(ThemeManager.Text2, 1.7f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        pen.LineJoin = LineJoin.Round;

                        graphics.DrawLines(pen, new[]
                        {
                            new PointF(centerX - 3.6f, centerY - 1.8f),
                            new PointF(centerX, centerY + 2.0f),
                            new PointF(centerX + 3.6f, centerY - 1.8f)
                        });
                    }
                }
                finally
                {
                    graphics.SmoothingMode = previous;
                }
            }
        }
    }
}
