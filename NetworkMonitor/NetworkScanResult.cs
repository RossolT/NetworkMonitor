namespace NetworkMonitor
{
    public class NetworkScanResult
    {
        public string IPAddress { get; set; }
        public string HostName { get; set; }
        public string MacAddress { get; set; }
        public bool IsOnline { get; set; }
        public long ResponseTime { get; set; }
        public string DeviceType { get; set; }
        public string Status { get; set; }

        public NetworkScanResult(string ipAddress)
        {
            IPAddress = ipAddress;
            HostName = "Не определено";
            MacAddress = "Не определено";
            IsOnline = false;
            ResponseTime = 0;
            DeviceType = "Неизвестно";
            Status = "Не сканировано";
        }
    }
}