using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Кнопка боковой панели с векторным значком.
    /// Обычный режим — плоская строка или иконка-стрелка (рисуется базовым
    /// Button, значок добавляется поверх). Режим Rounded — скруглённая
    /// кнопка, которая целиком рисуется здесь же.
    /// </summary>
    public sealed class PanelIconButton : Button
    {
        private bool isHover;
        private bool isPressed;

        public string IconName { get; set; }

        public int IconSize { get; set; } = 16;

        public int IconLeft { get; set; } = 11;

        public bool IconCentered { get; set; }

        public bool TextCentered { get; set; }

        public bool Rounded { get; set; }

        public int CornerRadius { get; set; } = 8;

        /// <summary>
        /// Цвет фона за скруглёнными углами. Нужен для кнопок на цветных
        /// карточках, когда родительская панель другого цвета.
        /// </summary>
        public Color OutsideColor { get; set; } = Color.Empty;

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!Rounded)
            {
                base.OnPaint(e);
                DrawIcon(e.Graphics, Enabled ? ForeColor : ThemeManager.Faint);
                return;
            }

            Graphics graphics = e.Graphics;
            SmoothingMode previousSmoothing = graphics.SmoothingMode;
            PixelOffsetMode previousPixelOffset = graphics.PixelOffsetMode;

            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                // Углы должны показывать фон панели, а не квадрат кнопки.
                Color outside = OutsideColor.IsEmpty
                    ? (Parent != null ? Parent.BackColor : ThemeManager.SidePanel)
                    : OutsideColor;
                using (var background = new SolidBrush(outside))
                    graphics.FillRectangle(background, ClientRectangle);

                Color fill = BackColor;
                Color textColor = ForeColor;
                Color borderColor = FlatAppearance.BorderColor;

                if (!Enabled)
                {
                    fill = ThemeManager.GraySoft;
                    textColor = ThemeManager.Faint;
                    borderColor = ThemeManager.Line;
                }
                else if (isPressed)
                {
                    fill = FlatAppearance.MouseDownBackColor;
                }
                else if (isHover)
                {
                    fill = FlatAppearance.MouseOverBackColor;
                }

                using (GraphicsPath path = CreateRoundedPath(
                    new Rectangle(0, 0, Width, Height), CornerRadius))
                using (var brush = new SolidBrush(fill))
                {
                    graphics.FillPath(brush, path);
                }

                if (FlatAppearance.BorderSize > 0)
                {
                    using (GraphicsPath path = CreateRoundedPath(
                        new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
                    using (var pen = new Pen(borderColor))
                    {
                        pen.Alignment = PenAlignment.Inset;
                        graphics.DrawPath(pen, path);
                    }
                }

                DrawIcon(graphics, textColor);

                if (!string.IsNullOrEmpty(Text))
                {
                    Rectangle textBounds = TextCentered
                        ? new Rectangle(0, 0, Width, Height)
                        : new Rectangle(
                            Padding.Left,
                            0,
                            Math.Max(0, Width - Padding.Left - Padding.Right - 2),
                            Height);

                    TextFormatFlags alignment = TextCentered
                        ? TextFormatFlags.HorizontalCenter
                        : TextFormatFlags.Left;

                    TextRenderer.DrawText(
                        graphics,
                        Text,
                        Font,
                        textBounds,
                        textColor,
                        alignment | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                        TextFormatFlags.NoPrefix);
                }
            }
            finally
            {
                graphics.SmoothingMode = previousSmoothing;
                graphics.PixelOffsetMode = previousPixelOffset;
            }
        }

        private void DrawIcon(Graphics graphics, Color color)
        {
            if (string.IsNullOrEmpty(IconName))
                return;

            Image icon = PanelIcons.Get(IconName, color, IconSize);
            if (icon == null)
                return;

            int x = IconCentered ? (Width - IconSize) / 2 : IconLeft;
            int y = (Height - IconSize) / 2;

            graphics.DrawImage(icon, x, y, IconSize, IconSize);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHover = true;
            if (Rounded)
                Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHover = false;
            isPressed = false;
            if (Rounded)
                Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Rounded)
            {
                isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (isPressed)
            {
                isPressed = false;
                if (Rounded)
                    Invalidate();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (Rounded)
                Invalidate();
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            float diameter = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();

            if (diameter <= 0f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();

            return path;
        }
    }
}
