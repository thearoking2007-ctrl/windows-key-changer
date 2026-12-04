using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyChanger
{
    public class KeyMapping
    {
        public Keys SourceKey { get; set; }
        public Keys TargetKey { get; set; }
        public bool IsEnabled { get; set; }

        public KeyMapping()
        {
            IsEnabled = true;
        }

        public KeyMapping(Keys source, Keys target, bool enabled = true)
        {
            SourceKey = source;
            TargetKey = target;
            IsEnabled = enabled;
        }

        public override string ToString()
        {
            return string.Format("{0}  ➔  {1}  ({2})", SourceKey, TargetKey, IsEnabled ? "Active" : "Disabled");
        }
    }

    public class KeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private const uint LLKHF_INJECTED = 0x10;
        private const uint LLKHF_LOWER_IL_INJECTED = 0x02;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private LowLevelKeyboardProc _proc;
        private IntPtr _hookID = IntPtr.Zero;
        private bool _isHookActive = false;

        // Active key mappings: Source VirtualKey -> Target VirtualKey
        private readonly Dictionary<Keys, Keys> _activeMappings = new Dictionary<Keys, Keys>();

        // Event raised when a raw key is captured (used for key detection feature in UI)
        public event Action<Keys> KeyCaptured;
        public bool CapturingMode { get; set; }

        public bool IsHookActive
        {
            get { return _isHookActive; }
        }

        public KeyboardHook()
        {
            _proc = HookCallback;
        }

        public void SetMappings(IEnumerable<KeyMapping> mappings)
        {
            lock (_activeMappings)
            {
                _activeMappings.Clear();
                if (mappings != null)
                {
                    foreach (var m in mappings)
                    {
                        if (m.IsEnabled && m.SourceKey != Keys.None && m.TargetKey != Keys.None)
                        {
                            _activeMappings[m.SourceKey] = m.TargetKey;
                        }
                    }
                }
            }
        }

        public void Start()
        {
            if (!_isHookActive)
            {
                _hookID = SetHook(_proc);
                _isHookActive = (_hookID != IntPtr.Zero);
            }
        }

        public void Stop()
        {
            if (_isHookActive && _hookID != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookID);
                _hookID = IntPtr.Zero;
                _isHookActive = false;
            }
        }

        private IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT hookStruct = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                Keys vkCode = (Keys)hookStruct.vkCode;
                bool isInjected = (hookStruct.flags & LLKHF_INJECTED) != 0 || (hookStruct.flags & LLKHF_LOWER_IL_INJECTED) != 0;

                // Handle key capture mode for UI picker
                if (CapturingMode && !isInjected && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
                {
                    if (KeyCaptured != null)
                    {
                        KeyCaptured(vkCode);
                    }
                    return (IntPtr)1; // Suppress during key detection
                }

                // If event was injected by SendInput (our app), pass it through to avoid infinite loops
                if (!isInjected)
                {
                    Keys targetKey = Keys.None;
                    bool found = false;

                    lock (_activeMappings)
                    {
                        found = _activeMappings.TryGetValue(vkCode, out targetKey);
                    }

                    if (found)
                    {
                        int msg = wParam.ToInt32();
                        bool isKeyDown = (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN);
                        bool isKeyUp = (msg == WM_KEYUP || msg == WM_SYSKEYUP);

                        if (isKeyDown || isKeyUp)
                        {
                            SendInjectedKey((ushort)targetKey, isKeyUp);
                            return (IntPtr)1; // Suppress original key
                        }
                    }
                }
            }

            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private static void SendInjectedKey(ushort vkCode, bool keyUp)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].U.ki.wVk = vkCode;
            inputs[0].U.ki.wScan = (ushort)MapVirtualKey(vkCode, 0);
            inputs[0].U.ki.dwFlags = keyUp ? KEYEVENTF_KEYUP : 0;

            // Add extended key flag for keys like Insert, Delete, Arrow keys, Home, End, PageUp, PageDown
            if (IsExtendedKey(vkCode))
            {
                inputs[0].U.ki.dwFlags |= KEYEVENTF_EXTENDEDKEY;
            }

            inputs[0].U.ki.time = 0;
            inputs[0].U.ki.dwExtraInfo = UIntPtr.Zero;

            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private static bool IsExtendedKey(ushort vk)
        {
            switch (vk)
            {
                case 0x2D: // Insert
                case 0x2E: // Delete
                case 0x24: // Home
                case 0x23: // End
                case 0x21: // Prior (PageUp)
                case 0x22: // Next (PageDown)
                case 0x25: // Left
                case 0x26: // Up
                case 0x27: // Right
                case 0x28: // Down
                case 0x90: // NumLock
                case 0x2C: // PrintScreen
                case 0x6F: // Divide
                case 0x0D: // Return (Numpad enter flag handled separately if needed)
                    return true;
                default:
                    return false;
            }
        }

        public void Dispose()
        {
            Stop();
        }

        #region Native Win32 API Structs & Imports

        private const int INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        #endregion
    }
}
