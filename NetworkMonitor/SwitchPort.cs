using System.Drawing;

namespace NetworkMonitor
{
    public class SwitchPort
    {
        public int PortNumber { get; set; }
        public string PortName { get; set; }
        public bool IsUp { get; set; }
        public int SpeedMbps { get; set; } // 0, 10, 100, 1000
        public string ConnectedDevice { get; set; }
        public string StatusText => IsUp ? "Up" : "Down";
        public string SpeedText => IsUp ? $"{SpeedMbps} Mbps" : "Down";

        public Color StatusColor
        {
            get
            {
                if (!IsUp) return Color.LightGray;

                // Заменяем switch expression на традиционный switch для C# 7.3
                switch (SpeedMbps)
                {
                    case 1000:
                        return Color.Green;
                    case 100:
                        return Color.Orange;
                    case 10:
                        return Color.Red;
                    default:
                        return Color.LightGray;
                }
            }
        }

    }
}