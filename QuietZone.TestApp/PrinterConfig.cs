using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Management;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using static QuietZone.TestApp.Translation;

namespace QuietZone.TestApp
{
    // What we could learn about a printer; null = unknown.
    internal class PrinterConfig
    {
        public int? Dpi;
        public int? WidthDots;
        public int? LengthDots;
        public bool? Continuous;
        public string Raw = "";

        // Zebra answers ~HI (model + dpi) and ^HH (configuration label as text); parsing is best effort.
        public static PrinterConfig Parse(string text)
        {
            var c = new PrinterConfig { Raw = text };
            Match m;
            if ((m = Regex.Match(text, @"(\d{3})\s*dpi", RegexOptions.IgnoreCase)).Success) c.Dpi = int.Parse(m.Groups[1].Value);
            else if ((m = Regex.Match(text, @"(\d+)\s*DPMM", RegexOptions.IgnoreCase)).Success) c.Dpi = (int)Math.Round(int.Parse(m.Groups[1].Value) * 25.4);
            if ((m = Regex.Match(text, @"(\d+)\s+PRINT WIDTH", RegexOptions.IgnoreCase)).Success) c.WidthDots = int.Parse(m.Groups[1].Value);
            if ((m = Regex.Match(text, @"(\d+)\s+LABEL LENGTH", RegexOptions.IgnoreCase)).Success) c.LengthDots = int.Parse(m.Groups[1].Value);
            if ((m = Regex.Match(text, @"(NON-CONTINUOUS|CONTINUOUS)\s+MEDIA TYPE", RegexOptions.IgnoreCase)).Success)
                c.Continuous = !m.Groups[1].Value.StartsWith("NON", StringComparison.OrdinalIgnoreCase);
            return c;
        }

        // Network: ask the printer itself. Works over TCP 9100 only; the printer answers on the same connection.
        public static PrinterConfig QueryTcp(string host, int port)
        {
            using (var client = new TcpClient())
            {
                if (!client.ConnectAsync(host, port).Wait(3000)) throw new TimeoutException(T("Could not connect to {0}:{1}.", host, port));
                var stream = client.GetStream();
                byte[] q = Encoding.ASCII.GetBytes("~HI\r\n^XA^HH^XZ\r\n");
                stream.Write(q, 0, q.Length);
                var sb = new StringBuilder();
                var buf = new byte[4096];
                var idle = DateTime.UtcNow;
                // the printer sends no end marker: read until it has been quiet for a while
                while ((DateTime.UtcNow - idle).TotalMilliseconds < 1500 && sb.Length < 20000)
                {
                    if (stream.DataAvailable)
                    {
                        sb.Append(Encoding.ASCII.GetString(buf, 0, stream.Read(buf, 0, buf.Length)));
                        idle = DateTime.UtcNow;
                    }
                    else Thread.Sleep(50);
                }
                if (sb.Length == 0) throw new InvalidOperationException(T("The printer did not answer (not a Zebra, or port 9100 is not raw)."));
                return Parse(sb.ToString());
            }
        }

        // Windows driver defaults: no printer I/O, so it also works over USB. Paper size is in 1/100 inch.
        public static PrinterConfig FromDriver(string printerName, out double widthMm, out double heightMm)
        {
            var ps = new PrinterSettings { PrinterName = printerName };
            widthMm = heightMm = 0;
            if (!ps.IsValid) return new PrinterConfig();
            var page = ps.DefaultPageSettings;
            widthMm = page.PaperSize.Width * 0.254;
            heightMm = page.PaperSize.Height * 0.254;
            return new PrinterConfig { Dpi = page.PrinterResolution.X > 0 ? page.PrinterResolution.X : (int?)null };
        }

        // A Windows printer on a Standard TCP/IP port has an address we can query; USB printers have none.
        public static bool TryGetHost(string printerName, out string host, out int port)
        {
            host = null; port = 9100;
            string safe = printerName.Replace("\\", "\\\\").Replace("'", "\\'");
            foreach (ManagementObject p in new ManagementObjectSearcher("SELECT PortName FROM Win32_Printer WHERE Name='" + safe + "'").Get())
            {
                string portName = ((string)p["PortName"] ?? "").Replace("'", "\\'");
                foreach (ManagementObject tp in new ManagementObjectSearcher("SELECT HostAddress, PortNumber FROM Win32_TCPIPPrinterPort WHERE Name='" + portName + "'").Get())
                {
                    host = (string)tp["HostAddress"];
                    port = Convert.ToInt32(tp["PortNumber"]);
                    return true;
                }
            }
            return false;
        }
    }
}
