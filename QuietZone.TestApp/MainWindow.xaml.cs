using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing.Printing;
using System.Linq;
using System.Net.Sockets;
using SkiaSharp;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using static QuietZone.TestApp.Translation;

namespace QuietZone.TestApp
{
    public partial class MainWindow : Window
    {
        private const string Gs = "\u001d";
        private const string QrName = "QR Code";
        private static readonly string PlainText = T("Text");
        private static readonly string ElementString = T("GS1 element string");
        private const string DigitalLink = "GS1 Digital Link";

        // Fixed starting values per format; the user can edit them in the box.
        // The QR Code has one per type of content.
        private static readonly Dictionary<string, string> Examples = new Dictionary<string, string>
        {
            { nameof(Symbology.Code128ABC), "QuietZone-123" },
            { nameof(Symbology.Code128BAC), "QuietZone-123" },
            { nameof(Symbology.Code128AB), "QuietZone-123" },
            { nameof(Symbology.Code128BA), "QuietZone-123" },
            { nameof(Symbology.GS1128), "(01)09506000134352(10)ABC123" },
            { nameof(Symbology.Code39), "CODE-39" },
            { nameof(Symbology.Code39Full), "Code 39 Full" },
            { nameof(Symbology.Code39C), "CODE-39" },
            { nameof(Symbology.Code39FullC), "Code 39 Full" },
            { nameof(Symbology.I2of5), "1234567890" },
            { nameof(Symbology.I2of5C), "123456789" },
            { nameof(Symbology.Ean13), "590123412345" },
            { nameof(Symbology.UpcA), "03600029145" },
            { nameof(Symbology.Ean8), "9638507" },
            { PlainText, "https://github.com/" },
            { ElementString, "(01)09506000134352(10)ABC123(17)261231" },
            { DigitalLink, "https://id.gs1.org/01/09506000134352/10/ABC123?17=261231" },
        };

        private byte[] _png;
        private string _fieldData;     // last ^FD data from the library
        private Symbology? _symbology; // null = QR
        private int _modules;          // symbol width in modules, quiet zone excluded
        private bool _ready;
        private QrCodeBarcode _qr;     // last QR, for image printing

        public MainWindow()
        {
            InitializeComponent();
            FormatBox.ItemsSource = LinearBarcode.GetSymbologies().Concat(new[] { QrName }).ToList();
            HriBox.ItemsSource = LinearBarcode.GetHumanReadablePositions();
            HriBox.SelectedItem = nameof(HumanReadablePosition.Below);
            RotationBox.ItemsSource = Enum.GetNames(typeof(Rotation));
            RotationBox.SelectedIndex = 0;
            EcBox.ItemsSource = Enum.GetNames(typeof(QrErrorCorrection));
            EcBox.SelectedItem = nameof(QrErrorCorrection.M);
            QrContentBox.ItemsSource = new[] { PlainText, ElementString, DigitalLink };
            QrContentBox.SelectedIndex = 0;
            RulesBox.ItemsSource = new[] { nameof(Gs1Validation.All), nameof(Gs1Validation.Relaxed) };
            RulesBox.SelectedIndex = 0;
            foreach (string name in PrinterSettings.InstalledPrinters) PrinterBox.Items.Add(name);
            if (PrinterBox.Items.Count > 0) PrinterBox.SelectedIndex = 0;
            ZDpiBox.ItemsSource = new[] { 203, 300, 600 };
            ZDpiBox.SelectedIndex = 0;
            _ready = true;
            FormatBox.SelectedIndex = 0;
            AddLocalTabs();
        }

        // Optional tabs in files that are not in the repository. Without them, the compiler removes the call.
        partial void AddLocalTabs();

        private bool IsQr => (string)FormatBox.SelectedItem == QrName;

        private string QrContent => (string)QrContentBox.SelectedItem;
        private Gs1Validation Rules => (Gs1Validation)Enum.Parse(typeof(Gs1Validation), (string)RulesBox.SelectedItem);

        private void QrContentBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (Examples.ContainsValue(ValueBox.Text)) ValueBox.Text = Examples[QrContent]; // keep what the user typed
            ShowRules();
            Generate();
        }

        private void RulesBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready) Generate();
        }

        private void ShowRules() => RulesPanel.Visibility = (IsQr ? QrContent != PlainText : (string)FormatBox.SelectedItem == nameof(Symbology.GS1128))
            ? Visibility.Visible : Visibility.Collapsed;

        private QrCodeBarcode NewQr()
        {
            string value = ValueBox.Text.Replace("<GS>", Gs);
            var level = (QrErrorCorrection)Enum.Parse(typeof(QrErrorCorrection), (string)EcBox.SelectedItem);
            if (QrContent == DigitalLink)
                return QrCodeBarcode.FromDigitalLink(value.Contains("://")
                    ? Gs1DigitalLink.Parse(value, Rules)
                    : Gs1ElementString.Parse(value).ToDigitalLink(validation: Rules), level);
            return new QrCodeBarcode(value, level) { Gs1 = QrContent == ElementString, Gs1Rules = Rules };
        }

        private void FormatBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ValueBox.Text = Examples[IsQr ? QrContent : (string)FormatBox.SelectedItem];
            ShowRules();
            QrPanel.Visibility = IsQr ? Visibility.Visible : Visibility.Collapsed;
            HriBox.IsEnabled = !IsQr;
            SizeLabel.Text = T(IsQr ? "Module size (px)" : "Bar height (px)");
            SizeBox.Text = IsQr ? "6" : "100";
            Generate();
        }

        private void ValueBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Generate();
        }

        private void Generate_Click(object sender, RoutedEventArgs e) => Generate();

        private void Generate()
        {
            ErrorText.Text = "";
            ZplBox.Text = "";
            Preview.Source = null;
            _png = null;
            SaveButton.IsEnabled = false;
            if (FormatBox.SelectedItem == null) return;

            try
            {
                int dpi = int.Parse(DpiBox.Text);
                int size = int.Parse(SizeBox.Text);
                var rotation = (Rotation)Enum.Parse(typeof(Rotation), (string)RotationBox.SelectedItem);

                if (IsQr)
                {
                    QrCodeBarcode qr = NewQr();
                    qr.Dpi = dpi;
                    qr.ModuleSize = size;
                    qr.Quietzone = QuietCheck.IsChecked == true;
                    qr.Rotation = rotation;
                    _png = ToPng(path => qr.SaveImageToFile(path, ImageFormat.Png));
                    _qr = qr;
                    TrySetZpl(() => QrImageCheck.IsChecked == true ? "" : qr.ZplEncode, null);
                }
                else
                {
                    var barcode = new LinearBarcode(ValueBox.Text.Replace("<GS>", Gs), (string)FormatBox.SelectedItem) { Gs1Rules = Rules };
                    barcode.Encoder.Dpi = dpi;
                    barcode.Encoder.BarcodeHeight = size;
                    barcode.Encoder.Quietzone = QuietCheck.IsChecked == true;
                    barcode.Encoder.Rotation = rotation;
                    barcode.Encoder.SetHumanReadablePosition((string)HriBox.SelectedItem);
                    _png = ToPng(path => barcode.SaveImageToFile(path, ImageFormat.Png));
                    _qr = null;
                    TrySetZpl(() => barcode.ZplEncode, barcode.Symbology);
                }

                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.StreamSource = new MemoryStream(_png);
                img.EndInit();
                Preview.Source = img;
                SaveButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                // Validation errors from the library are the point of a test app: show them, don't crash.
                ErrorText.Text = ex.GetType().Name + ": " + ex.Message;
            }
        }

        // The library only returns the ^FD data; the label commands around it are built here.
        private void TrySetZpl(Func<string> data, Symbology? symbology)
        {
            try
            {
                _fieldData = data();
                _symbology = symbology;
                _modules = symbology == null ? QrModules() : new LinearBarcode(ValueBox.Text.Replace("<GS>", Gs), symbology.Value) { Gs1Rules = Rules }.MinimumPointWidth;
            }
            catch (Exception ex) { _fieldData = null; ZplBox.Text = "(" + ex.Message + ")"; ZInfo.Text = ""; return; }
            RebuildLabel();
        }

        // A QR at 1 px per module and no quiet zone is exactly as wide as it has modules.
        private int QrModules()
        {
            QrCodeBarcode probe = NewQr();
            probe.ModuleSize = 1;
            probe.Quietzone = false;
            using (var bmp = probe.Image) return bmp.Width;
        }

        // Size fields are in mm; ZPL wants dots, which depend on the printer's DPI.
        private void PrintSize_Changed(object sender, EventArgs e)
        {
            if (_ready && _fieldData != null) RebuildLabel();
        }

        private void RebuildLabel()
        {
            try
            {
                ZplBox.Text = BuildLabel(_fieldData, _symbology);
            }
            catch (Exception ex) { ZInfo.Text = T("Check the size fields: {0}", ex.Message); }
        }

        private string BuildLabel(string fieldData, Symbology? symbology)
        {
            double dotsPerMm = (int)ZDpiBox.SelectedItem / 25.4;
            double modMm = double.Parse(ZModBox.Text.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            double hMm = double.Parse(ZHeightBox.Text.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            int wanted = (int)Math.Round(modMm * dotsPerMm);
            int maxMod = symbology == null ? 100 : 10; // ^BQ magnification 1-100, ^BY module width 1-10
            int mod = Math.Max(1, Math.Min(maxMod, wanted));
            int h = Math.Max(1, (int)Math.Round(hMm * dotsPerMm));
            // Fit the symbol to the label: the printer silently cuts whatever is outside ^PW / ^LL.
            double labelWMm = double.Parse(LabelWBox.Text.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            double labelHMm = double.Parse(LabelHBox.Text.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            int margin = (int)Math.Round(2 * dotsPerMm); // 2 mm quiet area on every side
            int pw = (int)Math.Round(labelWMm * dotsPerMm);
            bool image = symbology == null && QrImageCheck.IsChecked == true;
            int modules = _modules + (image && QuietCheck.IsChecked == true ? 8 : 0); // the library's bitmap carries its own quiet zone
            int fit = Math.Max(1, (pw - 2 * margin) / modules);
            if (symbology == null && labelHMm > 0) fit = Math.Min(fit, Math.Max(1, ((int)Math.Round(labelHMm * dotsPerMm) - 2 * margin) / modules));
            string fitNote = "";
            if (mod > fit) { fitNote = T(" (reduced from {0} to fit the label)", mod); mod = fit; }
            if (modules * mod > pw - 2 * margin) fitNote += T(" WARNING: does not fit the label width even at 1 dot");
            if (symbology != null && labelHMm > 0) h = Math.Max(1, Math.Min(h, (int)Math.Round(labelHMm * dotsPerMm) - 2 * margin));
            int symbolH = symbology == null ? modules * mod : h;
            // Pre-cut: the label has the height typed. Continuous: only as much as the symbol needs, never more than the typed maximum.
            bool continuous = ZMediaBox.SelectedIndex == 1;
            int maxLl = (int)Math.Round(labelHMm * dotsPerMm);
            int ll = continuous ? Math.Min(maxLl, symbolH + 2 * margin + (symbology != null ? (int)Math.Round(8 * dotsPerMm) : 0)) : maxLl;
            string head = string.Join("\r\n", new[] { "^XA", continuous ? "^MNN" : null, "^PW" + pw, "^LL" + ll, "^LH0,0", "^FO" + margin + "," + margin }.Where(x => x != null));

            ZInfo.Text = T("Module {0} dots = {1:0.00} mm", mod, mod / dotsPerMm)
                + (wanted > maxMod ? T(" (you asked {0} mm = {1} dots; ZPL max is {2})", modMm, wanted, maxMod) : "") + fitNote
                + T(". Symbol {0} modules = {1} dots = {2:0.0} mm wide", modules, modules * mod, modules * mod / dotsPerMm)
                + (symbology == null ? T(" (square)") : T(", {0} dots = {1:0.0} mm high", h, h / dotsPerMm))
                + (continuous ? T(". Label {0} x {1} dots (continuous, max {2}).", pw, ll, maxLl) : T(". Label {0} x {1} dots.", pw, ll));

            if (image) return ImageLabel(mod, head);

            string hri = (string)HriBox.SelectedItem == nameof(HumanReadablePosition.Hidden) ? "N" : "Y";
            string above = (string)HriBox.SelectedItem == nameof(HumanReadablePosition.Above) ? "Y" : "N";
            // ZPL orientation: N normal, R 90, I 180, B 270 (clockwise)
            string o = ((string)RotationBox.SelectedItem) == nameof(Rotation.Rotate90) ? "R"
                     : ((string)RotationBox.SelectedItem) == nameof(Rotation.Rotate180) ? "I"
                     : ((string)RotationBox.SelectedItem) == nameof(Rotation.Rotate270) ? "B" : "N";
            string cmd;
            switch (symbology)
            {
                case null: cmd = $"^BQN,2,{mod}"; break;
                case Symbology.Code39C:
                case Symbology.Code39FullC: cmd = $"^B3{o},Y,{h},{hri},{above}"; break;
                case Symbology.Code39:
                case Symbology.Code39Full: cmd = $"^B3{o},N,{h},{hri},{above}"; break;
                // I2of5C: the library already appends the check digit to the data, so the printer must not add another
                case Symbology.I2of5:
                case Symbology.I2of5C: cmd = $"^B2{o},{h},{hri},{above},N"; break;
                case Symbology.Ean13: cmd = $"^BE{o},{h},{hri},{above}"; break;
                case Symbology.UpcA: cmd = $"^BU{o},{h},{hri},{above},Y"; break;
                case Symbology.Ean8: cmd = $"^B8{o},{h},{hri},{above}"; break;
                default: cmd = $"^BC{o},{h},{hri},{above},N,N"; break; // Code 128 family and GS1-128: invocation codes are in the data
            }
            // A raw GS (char 29) can't travel in ^FD; with ^FH it is written as _1D (and a literal _ as _5F)
            bool hex = fieldData.Contains(Gs);
            if (hex) fieldData = fieldData.Replace("_", "_5F").Replace(Gs, "_1D");
            return string.Join("\r\n", head, "^CI28", "^BY" + mod, cmd, (hex ? "^FH" : "") + "^FD" + fieldData + "^FS", "^XZ");
        }

        private void PrinterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready && WinRadio.IsChecked == true) ReadConfig_Click(null, null);
        }

        // Fills DPI, label size and media type from the selected printer; whatever cannot be read stays as typed.
        private async void ReadConfig_Click(object sender, RoutedEventArgs e)
        {
            PrinterInfo.Text = T("Reading...");
            try
            {
                var found = new List<string>();
                string host = null; int port = 9100;
                PrinterConfig cfg = new PrinterConfig();
                double wMm = 0, hMm = 0;
                if (WinRadio.IsChecked == true)
                {
                    string name = (string)PrinterBox.SelectedItem;
                    if (name == null) { PrinterInfo.Text = T("No Windows printer selected."); return; }
                    cfg = PrinterConfig.FromDriver(name, out wMm, out hMm);
                    found.Add(T("driver defaults"));
                    var hp = await Task.Run(() => { string hh; int pp; return PrinterConfig.TryGetHost(name, out hh, out pp) ? Tuple.Create(hh, pp) : null; });
                    if (hp != null) { host = hp.Item1; port = hp.Item2; }
                }
                else { host = HostBox.Text.Trim(); port = int.Parse(PortBox.Text); }

                string error = null;
                if (!string.IsNullOrEmpty(host))
                {
                    try
                    {
                        var q = await Task.Run(() => PrinterConfig.QueryTcp(host, port));
                        cfg.Dpi = q.Dpi ?? cfg.Dpi; cfg.WidthDots = q.WidthDots; cfg.LengthDots = q.LengthDots; cfg.Continuous = q.Continuous;
                        found.Add(T("printer {0}:{1}", host, port));
                        PrinterInfo.ToolTip = q.Raw;
                    }
                    catch (Exception ex0) { error = (ex0 is AggregateException ? ex0.GetBaseException() : ex0).Message; }
                }
                else if (WinRadio.IsChecked == true) error = T("no network address (USB?), only the driver was read");

                if (cfg.Dpi is int d && ZDpiBox.Items.Contains(d)) ZDpiBox.SelectedItem = d;
                double dpi = (int)ZDpiBox.SelectedItem;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (cfg.WidthDots > 0) wMm = cfg.WidthDots.Value / dpi * 25.4;
                if (cfg.LengthDots > 0) hMm = cfg.LengthDots.Value / dpi * 25.4;
                if (wMm > 0) LabelWBox.Text = wMm.ToString("0.#", inv);
                if (hMm > 0) LabelHBox.Text = hMm.ToString("0.#", inv);
                if (cfg.Continuous != null) ZMediaBox.SelectedIndex = cfg.Continuous.Value ? 1 : 0;
                PrinterInfo.Text = T("Read from {0}: {1} dpi, label {2} x {3} mm", found.Count == 0 ? T("nothing") : string.Join(" + ", found), (int)dpi, LabelWBox.Text, LabelHBox.Text)
                    + (cfg.Continuous == null ? "" : T(cfg.Continuous.Value ? ", continuous" : ", pre-cut"))
                    + (error != null ? ". " + error : "") + T(". Check the values.");
            }
            catch (Exception ex) { PrinterInfo.Text = T("Could not read: {0}", ex.Message); }
        }

        // The library's own QR bitmap as a ZPL ^GFA graphic: one bit per dot, 1 = black, so the printer prints exactly these modules.
        private string ImageLabel(int moduleDots, string head)
        {
            _qr.ModuleSize = moduleDots;
            using (SKBitmap bmp = _qr.Image)
            {
                int w = bmp.Width, h = bmp.Height, bytesPerRow = (w + 7) / 8;
                var hex = new StringBuilder();
                for (int y = 0; y < h; y++)
                    for (int bx = 0; bx < bytesPerRow; bx++)
                    {
                        int b = 0;
                        for (int k = 0; k < 8; k++)
                        {
                            int x = bx * 8 + k;
                            b <<= 1;
                            if (x < w && bmp.GetPixel(x, y).Red < 128) b |= 1;
                        }
                        hex.Append(b.ToString("X2"));
                    }
                int total = bytesPerRow * h;
                return string.Join("\r\n", head, $"^GFA,{total},{total},{bytesPerRow},{hex}^FS", "^XZ");
            }
        }

        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            string zpl = ZplBox.Text;
            if (string.IsNullOrWhiteSpace(zpl) || zpl.StartsWith("(")) { SendStatus.Text = T("No ZPL to send."); return; }
            SendStatus.Foreground = System.Windows.Media.Brushes.Black;
            SendStatus.Text = T("Sending...");
            try
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(zpl);
                if (NetRadio.IsChecked == true)
                {
                    string host = HostBox.Text.Trim();
                    int port = int.Parse(PortBox.Text);
                    await Task.Run(() => SendTcp(host, port, bytes));
                    SendStatus.Text = T("Sent {0} bytes to {1}:{2}.", bytes.Length, host, port);
                }
                else
                {
                    string printer = (string)PrinterBox.SelectedItem;
                    if (printer == null) throw new InvalidOperationException(T("No Windows printer selected."));
                    await Task.Run(() => RawPrinter.Send(printer, bytes));
                    SendStatus.Text = T("Sent {0} bytes to '{1}'.", bytes.Length, printer);
                }
            }
            catch (Exception ex0)
            {
                Exception ex = ex0 is AggregateException ? ex0.GetBaseException() : ex0;
                SendStatus.Foreground = System.Windows.Media.Brushes.Firebrick;
                SendStatus.Text = ex.GetType().Name + ": " + ex.Message;
            }
        }

        private static void SendTcp(string host, int port, byte[] bytes)
        {
            using (var client = new TcpClient())
            {
                if (!client.ConnectAsync(host, port).Wait(3000)) throw new TimeoutException(T("Could not connect to {0}:{1}.", host, port));
                client.GetStream().Write(bytes, 0, bytes.Length);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "PNG|*.png", FileName = (string)FormatBox.SelectedItem + ".png" };
            if (dlg.ShowDialog(this) == true) File.WriteAllBytes(dlg.FileName, _png);
        }

        // SaveImageToFile is the only path that keeps the DPI in the PNG, so go through a temp file.
        private static byte[] ToPng(Action<string> save)
        {
            string path = Path.GetTempFileName();
            try { save(path); return File.ReadAllBytes(path); }
            finally { File.Delete(path); }
        }
    }
}
