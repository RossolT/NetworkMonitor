using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Фильтр списка устройств в верхней панели.
    /// </summary>
    public enum DeviceFilter
    {
        All,
        Available,
        Offline
    }

    /// <summary>
    /// Переключатель «Все / Доступные / Недоступные» в стиле макета:
    /// сегменты на сером фоне, выбранный пункт — белая карточка с рамкой.
    /// </summary>
    public sealed class DeviceFilterBar : Control
    {
        private const int OuterPadding = 3;
        private const int CornerRadius = 8;

        // Ширины подобраны под самые длинные подписи, чтобы текст
        // не переносился и не обрезался при любом количестве устройств.
        private static readonly int[] SegmentWidths = { 88, 96, 112 };

        private DeviceFilter selectedFilter = DeviceFilter.All;
        private int allCount;
        private int availableCount;
        private int offlineCount;

        public DeviceFilterBar()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(306, 32);
            Font = ThemeManager.FilterFont;
        }

        public event EventHandler SelectedFilterChanged;

        public DeviceFilter SelectedFilter
        {
            get { return selectedFilter; }
            set
            {
                if (selectedFilter == value)
                    return;

                selectedFilter = value;
                Invalidate();
                OnSelectedFilterChanged();
            }
        }

        public int AllCount
        {
            get { return allCount; }
            set
            {
                if (allCount == value)
                    return;

                allCount = value;
                Invalidate();
            }
        }

        public int AvailableCount
        {
            get { return availableCount; }
            set
            {
                if (availableCount == value)
                    return;

                availableCount = value;
                Invalidate();
            }
        }

        public int OfflineCount
        {
            get { return offlineCount; }
            set
            {
                if (offlineCount == value)
                    return;

                offlineCount = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            SmoothingMode previousSmoothing = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            try
            {
                Color parentColor = Parent != null
                    ? Parent.BackColor
                    : ThemeManager.Surface;

                using (var background = new SolidBrush(parentColor))
                    graphics.FillRectangle(background, ClientRectangle);

                using (GraphicsPath outerPath = CreateRoundedPath(
                    new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
                using (var outerBrush = new SolidBrush(ThemeManager.Surface3))
                {
                    graphics.FillPath(outerBrush, outerPath);
                }

                for (int index = 0; index < SegmentWidths.Length; index++)
                {
                    Rectangle bounds = GetSegmentBounds(index);
                    bool isSelected = index == (int)selectedFilter;

                    if (isSelected)
                        PaintSelectedSegment(graphics, bounds);

                    TextRenderer.DrawText(
                        graphics,
                        GetSegmentText(index),
                        isSelected ? ThemeManager.FilterBoldFont : ThemeManager.FilterFont,
                        bounds,
                        isSelected ? ThemeManager.Text : ThemeManager.Muted,
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix);
                }
            }
            finally
            {
                graphics.SmoothingMode = previousSmoothing;
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            if (e.Button != MouseButtons.Left)
                return;

            for (int index = 0; index < SegmentWidths.Length; index++)
            {
                if (!GetSegmentBounds(index).Contains(e.Location))
                    continue;

                SelectedFilter = (DeviceFilter)index;
                return;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = Cursors.Hand;
        }

        private static void PaintSelectedSegment(Graphics graphics, Rectangle bounds)
        {
            using (GraphicsPath fillPath = CreateRoundedPath(bounds, CornerRadius - 1))
            using (var fillBrush = new SolidBrush(ThemeManager.Surface))
            {
                graphics.FillPath(fillBrush, fillPath);
            }

            Rectangle borderBounds = new Rectangle(
                bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);

            using (GraphicsPath borderPath = CreateRoundedPath(
                borderBounds, CornerRadius - 1))
            using (var pen = new Pen(ThemeManager.Line))
            {
                pen.Alignment = PenAlignment.Inset;
                graphics.DrawPath(pen, borderPath);
            }
        }

        private Rectangle GetSegmentBounds(int index)
        {
            int x = OuterPadding;

            for (int i = 0; i < index; i++)
                x += SegmentWidths[i];

            return new Rectangle(
                x,
                OuterPadding,
                SegmentWidths[index],
                Height - OuterPadding * 2);
        }

        private string GetSegmentText(int index)
        {
            switch (index)
            {
                case 1:
                    return "Доступные";
                case 2:
                    return "Недоступные";
                default:
                    return $"Все ({allCount})";
            }
        }

        private void OnSelectedFilterChanged()
        {
            EventHandler handler = SelectedFilterChanged;
            if (handler != null)
                handler(this, EventArgs.Empty);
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
