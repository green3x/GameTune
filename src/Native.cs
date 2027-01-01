using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GameTune
{
    internal static class Native
    {
        public const int WM_HOTKEY = 0x0312;
        public const int WM_DISPLAYCHANGE = 0x007E;
        public const int WM_POWERBROADCAST = 0x0218;
        public const int WM_WTSSESSION_CHANGE = 0x02B1;
        public const int PBT_APMRESUMECRITICAL = 0x0006;
        public const int PBT_APMRESUMESUSPEND = 0x0007;
        public const int PBT_APMRESUMEAUTOMATIC = 0x0012;
        public const int WTS_SESSION_UNLOCK = 0x8;
        public const int NOTIFY_FOR_THIS_SESSION = 0;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_NOREPEAT = 0x4000;
        public const int HOTKEY_QUICK_PANEL = 0x4754;
        public const int HOTKEY_COLOR_TOGGLE = 0x4755;
        public const int HOTKEY_PRESET_BASE = 0x4760;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateDC(string lpszDriver, string lpszDevice, string lpszOutput, IntPtr lpInitData);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool GetDeviceGammaRamp(IntPtr hdc, [Out] ushort[] lpRamp);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool SetDeviceGammaRamp(IntPtr hdc, [In] ushort[] lpRamp);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        public static extern bool WTSRegisterSessionNotification(IntPtr hWnd, int dwFlags);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        public static extern bool WTSUnRegisterSessionNotification(IntPtr hWnd);

        // ------------------------------------------------------------------
        // Display Configuration API (HDR / advanced colour detection)
        // ------------------------------------------------------------------

        private const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO = 9;

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_RATIONAL
        {
            public uint Numerator;
            public uint Denominator;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public DISPLAYCONFIG_RATIONAL refreshRate;
            public uint scanLineOrdering;
            public int targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_MODE_INFO
        {
            public uint infoType;
            public uint id;
            public LUID adapterId;
            public uint u0, u1, u2, u3, u4, u5, u6, u7, u8, u9, u10, u11;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public uint type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public uint outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string monitorDevicePath;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string viewGdiDeviceName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_ADVANCED_COLOR_INFO
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value;
            public uint colorEncoding;
            public uint bitsPerColorChannel;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathInfoArray, ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, out uint currentTopologyId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "DisplayConfigGetDeviceInfo")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME packet);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "DisplayConfigGetDeviceInfo")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME packet);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "DisplayConfigGetDeviceInfo")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_ADVANCED_COLOR_INFO packet);

        /// <summary>
        /// Returns identifiers (monitor device path, GDI device name and friendly name) of displays
        /// with Windows HDR / advanced colour currently enabled. Empty set when unsupported.
        /// </summary>
        public static HashSet<string> GetHdrEnabledDisplays()
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                uint pathCount;
                uint modeCount;
                int status = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount);
                if (status != 0 || pathCount == 0) return result;

                DISPLAYCONFIG_PATH_INFO[] paths = null;
                int actualPaths = 0;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                    DISPLAYCONFIG_MODE_INFO[] modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                    uint pc = pathCount;
                    uint mc = modeCount;
                    uint topologyId;
                    status = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pc, paths, ref mc, modes, out topologyId);
                    if (status == 0)
                    {
                        actualPaths = (int)pc;
                        break;
                    }
                    if (status != ERROR_INSUFFICIENT_BUFFER) return result;
                    status = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount);
                    if (status != 0 || pathCount == 0) return result;
                }
                if (paths == null || actualPaths <= 0) return result;

                for (int i = 0; i < actualPaths && i < paths.Length; i++)
                {
                    DISPLAYCONFIG_PATH_INFO path = paths[i];
                    DISPLAYCONFIG_ADVANCED_COLOR_INFO color = new DISPLAYCONFIG_ADVANCED_COLOR_INFO();
                    color.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO;
                    color.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_ADVANCED_COLOR_INFO));
                    color.header.adapterId = path.targetInfo.adapterId;
                    color.header.id = path.targetInfo.id;
                    if (DisplayConfigGetDeviceInfo(ref color) != 0) continue;
                    if ((color.value & 2u) == 0) continue; // advancedColorEnabled

                    DISPLAYCONFIG_TARGET_DEVICE_NAME target = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
                    target.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
                    target.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
                    target.header.adapterId = path.targetInfo.adapterId;
                    target.header.id = path.targetInfo.id;
                    target.monitorFriendlyDeviceName = "";
                    target.monitorDevicePath = "";
                    if (DisplayConfigGetDeviceInfo(ref target) == 0)
                    {
                        string devicePath = (target.monitorDevicePath ?? "").Trim();
                        if (devicePath.Length > 0) result.Add(devicePath);
                        string friendly = (target.monitorFriendlyDeviceName ?? "").Trim();
                        if (friendly.Length > 0) result.Add(friendly);
                    }

                    DISPLAYCONFIG_SOURCE_DEVICE_NAME source = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                    source.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
                    source.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
                    source.header.adapterId = path.sourceInfo.adapterId;
                    source.header.id = path.sourceInfo.id;
                    source.viewGdiDeviceName = "";
                    if (DisplayConfigGetDeviceInfo(ref source) == 0)
                    {
                        string gdiName = (source.viewGdiDeviceName ?? "").Trim();
                        if (gdiName.Length > 0) result.Add(gdiName);
                    }
                }
            }
            catch
            {
                // Older Windows versions do not expose advanced colour information.
            }
            return result;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
        }

        private const uint TH32CS_SNAPPROCESS = 0x00000002;

        public static List<string> GetRunningExecutables()
        {
            List<string> result = new List<string>();
            IntPtr snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
            if (snapshot == IntPtr.Zero) return result;
            try
            {
                PROCESSENTRY32 entry = new PROCESSENTRY32();
                entry.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32));
                if (Process32First(snapshot, ref entry))
                {
                    do
                    {
                        if (!string.IsNullOrEmpty(entry.szExeFile)) result.Add(entry.szExeFile);
                    }
                    while (Process32Next(snapshot, ref entry));
                }
            }
            finally
            {
                CloseHandle(snapshot);
            }
            return result;
        }

        public static string GetForegroundExecutable()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return "";
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return "";
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName + ".exe";
                }
            }
            catch
            {
                return "";
            }
        }

        private static readonly string[] IgnoredWindowExecutables = new string[]
        {
            "explorer.exe", "ApplicationFrameHost.exe", "ShellExperienceHost.exe",
            "StartMenuExperienceHost.exe", "SearchHost.exe", "TextInputHost.exe",
            "SystemSettings.exe", "LockApp.exe", "GameTune.exe"
        };

        /// <summary>
        /// Returns running processes that own a visible top-level window (one entry per executable),
        /// excluding Windows shell hosts and GameTune itself.
        /// </summary>
        public static List<RunningWindowProcess> GetRunningWindowProcesses()
        {
            List<RunningWindowProcess> result = new List<RunningWindowProcess>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int ownPid = Process.GetCurrentProcess().Id;
            Process[] processes;
            try { processes = Process.GetProcesses(); }
            catch { return result; }

            for (int i = 0; i < processes.Length; i++)
            {
                Process p = processes[i];
                try
                {
                    if (p.Id == ownPid) continue;
                    if (p.MainWindowHandle == IntPtr.Zero) continue;
                    string title = (p.MainWindowTitle ?? "").Trim();
                    if (title.Length == 0) continue;
                    string exe = p.ProcessName + ".exe";
                    bool ignored = false;
                    for (int j = 0; j < IgnoredWindowExecutables.Length; j++)
                    {
                        if (string.Equals(exe, IgnoredWindowExecutables[j], StringComparison.OrdinalIgnoreCase))
                        {
                            ignored = true;
                            break;
                        }
                    }
                    if (ignored || seen.Contains(exe)) continue;
                    seen.Add(exe);
                    RunningWindowProcess item = new RunningWindowProcess();
                    item.Executable = exe;
                    item.Title = title;
                    result.Add(item);
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }

            result.Sort(delegate(RunningWindowProcess a, RunningWindowProcess b)
            {
                int c = string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase);
                if (c != 0) return c;
                return string.Compare(a.Executable, b.Executable, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        public static void EnableDarkTitleBar(IntPtr handle)
        {
            try
            {
                int useDark = 1;
                int hr = DwmSetWindowAttribute(handle, 20, ref useDark, sizeof(int));
                if (hr != 0)
                {
                    int legacy = 19;
                    DwmSetWindowAttribute(handle, legacy, ref useDark, sizeof(int));
                }
            }
            catch
            {
                // Older Windows versions simply keep the default title bar.
            }
        }

        public static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control == null || control.Width <= 0 || control.Height <= 0) return;
            using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                Rectangle r = new Rectangle(0, 0, control.Width, control.Height);
                int d = radius * 2;
                if (d <= 0) { control.Region = new Region(r); return; }
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                control.Region = new Region(path);
            }
        }

        public class DisplaySnapshot
        {
            public List<MonitorInfo> Monitors = new List<MonitorInfo>();
            public string DisplaySignature = "";
        }

        public static DisplaySnapshot EnumerateMonitors()
        {
            DisplaySnapshot snapshot = new DisplaySnapshot();
            Dictionary<string, DISPLAY_DEVICE> adapters = new Dictionary<string, DISPLAY_DEVICE>(StringComparer.OrdinalIgnoreCase);
            for (uint i = 0; i < 32; i++)
            {
                DISPLAY_DEVICE d = new DISPLAY_DEVICE();
                d.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (!EnumDisplayDevices(null, i, ref d, 0)) break;
                if (!string.IsNullOrEmpty(d.DeviceName)) adapters[d.DeviceName] = d;
            }

            Screen[] screens = Screen.AllScreens;
            List<MonitorInfo> monitors = new List<MonitorInfo>();
            HashSet<string> usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < screens.Length; i++)
            {
                Screen screen = screens[i];
                MonitorInfo info = new MonitorInfo();
                info.DeviceName = screen.DeviceName;
                info.Width = screen.Bounds.Width;
                info.Height = screen.Bounds.Height;
                info.X = screen.Bounds.X;
                info.Y = screen.Bounds.Y;
                info.IsPrimary = screen.Primary;
                info.DisplayNumber = ExtractDisplayNumber(screen.DeviceName, i + 1);

                string adapterId = "";
                DISPLAY_DEVICE adapter;
                if (adapters.TryGetValue(screen.DeviceName, out adapter)) adapterId = adapter.DeviceID ?? "";

                string stableId = "";
                string model = "";
                string friendly = "";
                DISPLAY_DEVICE mon = new DISPLAY_DEVICE();
                mon.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(screen.DeviceName, 0, ref mon, 1))
                {
                    stableId = mon.DeviceID ?? "";
                    model = ExtractModelCode(mon.DeviceID);
                    string fs = (mon.DeviceString ?? "").Trim();
                    if (fs.Length > 0 && !fs.Equals("Generic PnP Monitor", StringComparison.OrdinalIgnoreCase)
                        && !fs.Equals("Универсальный монитор PnP", StringComparison.OrdinalIgnoreCase))
                        friendly = fs;
                }

                if (string.IsNullOrEmpty(stableId)) stableId = adapterId + "|" + screen.DeviceName;
                if (usedIds.Contains(stableId)) stableId = stableId + "|" + info.DisplayNumber;
                usedIds.Add(stableId);

                info.StableId = stableId;
                info.ModelCode = model;
                info.FriendlyName = friendly;
                monitors.Add(info);
            }

            monitors.Sort(delegate(MonitorInfo a, MonitorInfo b)
            {
                int na, nb;
                int.TryParse(a.DisplayNumber, out na);
                int.TryParse(b.DisplayNumber, out nb);
                if (na != nb) return na.CompareTo(nb);
                return string.CompareOrdinal(a.DeviceName, b.DeviceName);
            });

            snapshot.Monitors = monitors;
            StringBuilder sig = new StringBuilder();
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo m = monitors[i];
                sig.Append(m.StableId).Append("|").Append(m.DeviceName).Append("|")
                   .Append(m.X).Append(",").Append(m.Y).Append(",").Append(m.Width).Append(",").Append(m.Height)
                   .Append("|").Append(m.IsPrimary ? "1" : "0").Append(";");
            }
            snapshot.DisplaySignature = sig.ToString();
            return snapshot;
        }

        private static string ExtractDisplayNumber(string deviceName, int fallback)
        {
            if (!string.IsNullOrEmpty(deviceName))
            {
                int i = deviceName.Length - 1;
                while (i >= 0 && char.IsDigit(deviceName[i])) i--;
                if (i < deviceName.Length - 1)
                {
                    string digits = deviceName.Substring(i + 1);
                    int n;
                    if (int.TryParse(digits, out n)) return n.ToString();
                }
            }
            return fallback.ToString();
        }

        private static string ExtractModelCode(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return "";
            string[] parts = deviceId.Split('#');
            if (parts.Length >= 2 && parts[1].Length > 0) return parts[1].Trim();
            return "";
        }
    }

    public sealed class RunningWindowProcess
    {
        public string Executable = "";
        public string Title = "";
    }
}
