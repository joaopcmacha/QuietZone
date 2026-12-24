using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace QuietZone.TestApp
{
    // Sends bytes to a Windows printer untouched (datatype RAW), bypassing the driver's rendering.
    internal static class RawPrinter
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private class DocInfo
        {
            public string pDocName;
            public string pOutputFile;
            public string pDataType;
        }

        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool OpenPrinter(string name, out IntPtr handle, IntPtr defaults);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool ClosePrinter(IntPtr handle);

        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int StartDocPrinter(IntPtr handle, int level, [In] DocInfo info);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool EndDocPrinter(IntPtr handle);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool StartPagePrinter(IntPtr handle);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool EndPagePrinter(IntPtr handle);

        [DllImport("winspool.drv", SetLastError = true)]
        private static extern bool WritePrinter(IntPtr handle, byte[] bytes, int count, out int written);

        public static void Send(string printerName, byte[] bytes)
        {
            if (!OpenPrinter(printerName, out IntPtr h, IntPtr.Zero)) throw new Win32Exception();
            try
            {
                if (StartDocPrinter(h, 1, new DocInfo { pDocName = "QuietZone test label", pDataType = "RAW" }) == 0) throw new Win32Exception();
                try
                {
                    if (!StartPagePrinter(h)) throw new Win32Exception();
                    if (!WritePrinter(h, bytes, bytes.Length, out int written) || written != bytes.Length) throw new Win32Exception();
                    EndPagePrinter(h);
                }
                finally { EndDocPrinter(h); }
            }
            finally { ClosePrinter(h); }
        }
    }
}
