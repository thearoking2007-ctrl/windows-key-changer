using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KeyChanger
{
    public static class AutoStartManager
    {
        private const string REG_KEY_NAME = "KeyChangerPC";

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key != null)
                    {
                        object value = key.GetValue(REG_KEY_NAME);
                        return value != null;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error reading autostart registry: " + ex.Message);
            }
            return false;
        }

        public static bool SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            string appPath = Application.ExecutablePath;
                            // Add --minimized flag so app starts directly in System Tray on Windows boot
                            string command = string.Format("\"{0}\" --minimized", appPath);
                            key.SetValue(REG_KEY_NAME, command);
                        }
                        else
                        {
                            if (key.GetValue(REG_KEY_NAME) != null)
                            {
                                key.DeleteValue(REG_KEY_NAME, false);
                            }
                        }
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to update Windows Startup Registry setting:\n" + ex.Message, 
                    "Auto-Start Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return false;
        }
    }
}
