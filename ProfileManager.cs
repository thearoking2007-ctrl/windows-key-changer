using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace KeyChanger
{
    public class AppSettings
    {
        public bool AutoStart { get; set; }
        public bool RemapEnabled { get; set; }
        public List<KeyMapping> Mappings { get; set; }

        public AppSettings()
        {
            AutoStart = false;
            RemapEnabled = true;
            Mappings = new List<KeyMapping>();
        }
    }

    public static class ProfileManager
    {
        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KeyChangerPC",
            "key_mappings.cfg"
        );

        public static AppSettings LoadSettings()
        {
            AppSettings settings = new AppSettings();

            // Default preset if no config exists: Remap Insert -> Delete
            settings.Mappings.Add(new KeyMapping(Keys.Insert, Keys.Delete, true));

            try
            {
                if (File.Exists(ConfigPath))
                {
                    settings.Mappings.Clear();
                    string[] lines = File.ReadAllLines(ConfigPath, Encoding.UTF8);
                    foreach (string line in lines)
                    {
                        string trimmed = line.Trim();
                        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#")) continue;

                        string[] parts = trimmed.Split('|');
                        if (parts.Length >= 2)
                        {
                            if (parts[0] == "SETTING")
                            {
                                if (parts[1] == "AutoStart" && parts.Length >= 3)
                                    settings.AutoStart = bool.Parse(parts[2]);
                                else if (parts[1] == "RemapEnabled" && parts.Length >= 3)
                                    settings.RemapEnabled = bool.Parse(parts[2]);
                            }
                            else if (parts[0] == "MAPPING" && parts.Length >= 4)
                            {
                                Keys src = (Keys)Enum.Parse(typeof(Keys), parts[1]);
                                Keys tgt = (Keys)Enum.Parse(typeof(Keys), parts[2]);
                                bool enabled = bool.Parse(parts[3]);
                                settings.Mappings.Add(new KeyMapping(src, tgt, enabled));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading settings: " + ex.Message);
            }

            return settings;
        }

        public static void SaveSettings(AppSettings settings)
        {
            try
            {
                string dir = Path.GetDirectoryName(ConfigPath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Key Changer PC Configuration File");
                sb.AppendLine(string.Format("SETTING|AutoStart|{0}", settings.AutoStart));
                sb.AppendLine(string.Format("SETTING|RemapEnabled|{0}", settings.RemapEnabled));
                sb.AppendLine("# MAPPINGS: MAPPING|SourceKey|TargetKey|IsEnabled");

                foreach (var m in settings.Mappings)
                {
                    sb.AppendLine(string.Format("MAPPING|{0}|{1}|{2}", m.SourceKey, m.TargetKey, m.IsEnabled));
                }

                File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error saving settings: " + ex.Message);
            }
        }
    }
}
