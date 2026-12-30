using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GameTune
{
    /// <summary>
    /// Optional NVIDIA Digital Vibrance support through NVAPI.
    /// Controls the per-display DVC level (0..63) without touching game files.
    /// If NVAPI or the function is unavailable (non-NVIDIA GPU, laptop iGPU, etc.)
    /// the engine simply falls back to gamma-ramp-only adjustments.
    /// </summary>
    public sealed class NvapiDvc : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct NV_DISPLAY_DVC_INFO
        {
            public uint version;
            public int currentLevel;
            public int minLevel;
            public int maxLevel;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr QueryInterfaceDelegate(uint offset);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int InitDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SimpleDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetAssociatedDisplayDelegate([MarshalAs(UnmanagedType.LPStr)] string displayName, out IntPtr handle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetDvcInfoDelegate(IntPtr displayHandle, uint outputId, ref NV_DISPLAY_DVC_INFO info);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SetDvcLevelDelegate(IntPtr displayHandle, uint outputId, int level);

        private const uint ID_Initialize = 0x0150E828;
        private const uint ID_Unload = 0x0D22BDD7E;
        private const uint ID_GetAssociatedNvidiaDisplayHandle = 0x35C29134;
        private const uint ID_GetDVCInfo = 0x4085DE45;
        private const uint ID_SetDVCLevel = 0x172409B4;
        private const uint DVC_INFO_VERSION = 0x10010; // sizeof(NV_DISPLAY_DVC_INFO) | 0x10000

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string fileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr module);

        private IntPtr _module = IntPtr.Zero;
        private InitDelegate _initialize;
        private SimpleDelegate _unload;
        private GetAssociatedDisplayDelegate _getAssociatedDisplay;
        private GetDvcInfoDelegate _getDvcInfo;
        private SetDvcLevelDelegate _setDvcLevel;
        private bool _initialized;
        private readonly Dictionary<string, IntPtr> _handles = new Dictionary<string, IntPtr>(StringComparer.OrdinalIgnoreCase);

        public bool IsAvailable { get; private set; }
        public string StatusText { get; private set; }

        public NvapiDvc()
        {
            StatusText = "NVAPI не инициализирован";
            TryInitialize();
        }

        private void TryInitialize()
        {
            try
            {
                string dll = IntPtr.Size == 8 ? "nvapi64.dll" : "nvapi.dll";
                _module = LoadLibrary(dll);
                if (_module == IntPtr.Zero)
                {
                    StatusText = "Драйвер NVIDIA не найден";
                    return;
                }

                IntPtr qiPtr = GetProcAddress(_module, "nvapi_QueryInterface");
                if (qiPtr == IntPtr.Zero)
                {
                    StatusText = "NVAPI недоступен";
                    return;
                }

                QueryInterfaceDelegate qi = (QueryInterfaceDelegate)Marshal.GetDelegateForFunctionPointer(
                    qiPtr, typeof(QueryInterfaceDelegate));

                IntPtr pInit = qi(ID_Initialize);
                IntPtr pUnload = qi(ID_Unload);
                IntPtr pAssoc = qi(ID_GetAssociatedNvidiaDisplayHandle);
                IntPtr pGetInfo = qi(ID_GetDVCInfo);
                IntPtr pSet = qi(ID_SetDVCLevel);

                if (pInit == IntPtr.Zero || pUnload == IntPtr.Zero || pAssoc == IntPtr.Zero
                    || pGetInfo == IntPtr.Zero || pSet == IntPtr.Zero)
                {
                    StatusText = "Функции Digital Vibrance недоступны в этом драйвере";
                    return;
                }

                _initialize = (InitDelegate)Marshal.GetDelegateForFunctionPointer(pInit, typeof(InitDelegate));
                _unload = (SimpleDelegate)Marshal.GetDelegateForFunctionPointer(pUnload, typeof(SimpleDelegate));
                _getAssociatedDisplay = (GetAssociatedDisplayDelegate)Marshal.GetDelegateForFunctionPointer(pAssoc, typeof(GetAssociatedDisplayDelegate));
                _getDvcInfo = (GetDvcInfoDelegate)Marshal.GetDelegateForFunctionPointer(pGetInfo, typeof(GetDvcInfoDelegate));
                _setDvcLevel = (SetDvcLevelDelegate)Marshal.GetDelegateForFunctionPointer(pSet, typeof(SetDvcLevelDelegate));

                int status = _initialize();
                if (status != 0)
                {
                    StatusText = "NVAPI: " + DescribeStatus(status);
                    return;
                }
                _initialized = true;
                IsAvailable = true;
                StatusText = "NVAPI готов";
            }
            catch (Exception ex)
            {
                StatusText = "NVAPI: " + ex.Message;
                IsAvailable = false;
            }
        }

        /// <summary>
        /// Queries per-display support and current level. Returns true when DVC is supported for this monitor.
        /// </summary>
        public bool AttachMonitor(MonitorInfo monitor, out int currentLevel, out int minLevel, out int maxLevel, out string error)
        {
            currentLevel = 0; minLevel = 0; maxLevel = Limits.DvcMaxLevel; error = "";
            if (!IsAvailable)
            {
                error = StatusText;
                return false;
            }
            try
            {
                IntPtr handle;
                int status = _getAssociatedDisplay(monitor.DeviceName, out handle);
                if (status != 0 || handle == IntPtr.Zero)
                {
                    error = "Дисплей не найден в NVIDIA (" + DescribeStatus(status) + ")";
                    return false;
                }

                NV_DISPLAY_DVC_INFO info = new NV_DISPLAY_DVC_INFO();
                info.version = DVC_INFO_VERSION;
                status = _getDvcInfo(handle, 0, ref info);
                if (status != 0)
                {
                    error = "Digital Vibrance не поддерживается (" + DescribeStatus(status) + ")";
                    return false;
                }

                _handles[monitor.StableId] = handle;
                currentLevel = info.currentLevel;
                minLevel = info.minLevel;
                maxLevel = info.maxLevel > 0 ? info.maxLevel : Limits.DvcMaxLevel;
                return true;
            }
            catch (Exception ex)
            {
                error = "NVAPI: " + ex.Message;
                return false;
            }
        }

        public bool SetLevel(string monitorStableId, int level, out string error)
        {
            error = "";
            IntPtr handle;
            if (!IsAvailable || !_handles.TryGetValue(monitorStableId, out handle))
            {
                return false;
            }
            try
            {
                int status = _setDvcLevel(handle, 0, level);
                if (status != 0)
                {
                    error = "Digital Vibrance: " + DescribeStatus(status);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "Digital Vibrance: " + ex.Message;
                return false;
            }
        }

        public void ForgetMonitor(string monitorStableId)
        {
            _handles.Remove(monitorStableId);
        }

        private static string DescribeStatus(int status)
        {
            switch (status)
            {
                case 0: return "OK";
                case -1: return "ошибка NVAPI";
                case -2: return "библиотека не найдена";
                case -3: return "не реализовано";
                case -4: return "NVAPI не инициализирован";
                case -5: return "неверный аргумент";
                case -6: return "устройство NVIDIA не найдено";
                case -8: return "неверный дескриптор";
                case -9: return "несовместимая версия структуры";
                case -104: return "не поддерживается";
                case -136: return "функция не найдена";
                case -175: return "доступ запрещён";
                default: return "код " + status.ToString();
            }
        }

        public void Dispose()
        {
            try
            {
                if (_initialized && _unload != null) _unload();
            }
            catch { }
            _initialized = false;
            IsAvailable = false;
            if (_module != IntPtr.Zero)
            {
                try { FreeLibrary(_module); } catch { }
                _module = IntPtr.Zero;
            }
        }
    }
}
