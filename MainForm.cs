using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyChanger
{
    public class MainForm : Form
    {
        private KeyboardHook _hook;
        private AppSettings _settings;
        private bool _startMinimized;

        // UI Controls
        private Panel headerPanel;
        private Label lblTitle;
        private Label lblSubtitle;
        private Button btnStatusToggle;

        private GroupBox grpAddRule;
        private ComboBox cboPresets;
        private ComboBox cboSourceKey;
        private ComboBox cboTargetKey;
        private Button btnDetectSource;
        private Button btnDetectTarget;
        private Button btnAddMapping;

        private GroupBox grpMappings;
        private ListView lstMappings;
        private Button btnRemoveMapping;
        private Button btnClearAll;

        private Panel bottomPanel;
        private CheckBox chkAutoStart;
        private Button btnMinimizeTray;
        private Label lblFootprint;

        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem trayItemStatus;

        private bool _detectingSource = false;
        private bool _detectingTarget = false;

        public MainForm(bool startMinimized = false)
        {
            _startMinimized = startMinimized;
            _hook = new KeyboardHook();
            _settings = ProfileManager.LoadSettings();

            InitializeComponent();
            ApplyDarkTheme();
            PopulateKeyDropdowns();
            LoadSavedState();

            _hook.KeyCaptured += OnKeyCaptured;
            _hook.SetMappings(_settings.Mappings);

            if (_settings.RemapEnabled)
            {
                _hook.Start();
            }

            UpdateStatusUI();

            if (_startMinimized)
            {
                this.WindowState = FormWindowState.Minimized;
                this.ShowInTaskbar = false;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_startMinimized)
            {
                this.Hide();
                trayIcon.ShowBalloonTip(2000, "Key Changer", "Running in System Tray. Key remapping is ACTIVE.", ToolTipIcon.Info);
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Key Changer PC - Low Resource Remapper";
            this.Size = new Size(720, 560);
            this.MinimumSize = new Size(680, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Icon = SystemIcons.Application;

            // Header Panel
            headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 70;
            headerPanel.Padding = new Padding(15, 10, 15, 10);

            lblTitle = new Label();
            lblTitle.Text = "⌨️ Key Changer for PC";
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(15, 12);

            lblSubtitle = new Label();
            lblSubtitle.Text = "Ultra-lightweight Windows Key Remapper (0% CPU | ~12MB RAM)";
            lblSubtitle.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(18, 43);

            btnStatusToggle = new Button();
            btnStatusToggle.Size = new Size(160, 42);
            btnStatusToggle.Location = new Point(520, 14);
            btnStatusToggle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnStatusToggle.FlatStyle = FlatStyle.Flat;
            btnStatusToggle.Cursor = Cursors.Hand;
            btnStatusToggle.Click += BtnStatusToggle_Click;

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);
            headerPanel.Controls.Add(btnStatusToggle);

            // Left GroupBox: Add Rule
            grpAddRule = new GroupBox();
            grpAddRule.Text = "Add / Edit Key Mapping";
            grpAddRule.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            grpAddRule.Location = new Point(15, 80);
            grpAddRule.Size = new Size(330, 370);

            Label lblPresets = new Label { Text = "Quick Presets:", Location = new Point(15, 30), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Regular) };
            cboPresets = new ComboBox { Location = new Point(15, 52), Size = new Size(300, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
            cboPresets.Items.Add("-- Select Preset or Custom --");
            cboPresets.Items.Add("Fix Broken Delete Key (Insert ➔ Delete)");
            cboPresets.Items.Add("Fix Broken Backspace (Backslash \\ ➔ Backspace)");
            cboPresets.Items.Add("CapsLock ➔ Control (Ctrl)");
            cboPresets.Items.Add("Right Alt ➔ Windows Key");
            cboPresets.Items.Add("F1 ➔ Escape");
            cboPresets.SelectedIndex = 0;
            cboPresets.SelectedIndexChanged += CboPresets_SelectedIndexChanged;

            Label lblSource = new Label { Text = "Broken / Source Key (Key to Press):", Location = new Point(15, 95), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Regular) };
            cboSourceKey = new ComboBox { Location = new Point(15, 118), Size = new Size(190, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
            btnDetectSource = new Button { Text = "🎯 Detect", Location = new Point(212, 117), Size = new Size(103, 27), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnDetectSource.Click += (s, e) => StartKeyDetection(true);

            Label lblTarget = new Label { Text = "Action / Target Key (Key to Perform):", Location = new Point(15, 160), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Regular) };
            cboTargetKey = new ComboBox { Location = new Point(15, 183), Size = new Size(190, 25), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
            btnDetectTarget = new Button { Text = "🎯 Detect", Location = new Point(212, 182), Size = new Size(103, 27), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnDetectTarget.Click += (s, e) => StartKeyDetection(false);

            btnAddMapping = new Button();
            btnAddMapping.Text = "➕ Add Key Mapping";
            btnAddMapping.Location = new Point(15, 235);
            btnAddMapping.Size = new Size(300, 42);
            btnAddMapping.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnAddMapping.FlatStyle = FlatStyle.Flat;
            btnAddMapping.Cursor = Cursors.Hand;
            btnAddMapping.Click += BtnAddMapping_Click;

            Label lblHelp = new Label();
            lblHelp.Text = "💡 Tip: E.g., if your Delete key is broken, set Broken Key to 'Insert' and Target Key to 'Delete'. When you press Insert, it will delete files/text!";
            lblHelp.Location = new Point(15, 290);
            lblHelp.Size = new Size(300, 70);
            lblHelp.Font = new Font("Segoe UI", 8.5F, FontStyle.Italic);

            grpAddRule.Controls.Add(lblPresets);
            grpAddRule.Controls.Add(cboPresets);
            grpAddRule.Controls.Add(lblSource);
            grpAddRule.Controls.Add(cboSourceKey);
            grpAddRule.Controls.Add(btnDetectSource);
            grpAddRule.Controls.Add(lblTarget);
            grpAddRule.Controls.Add(cboTargetKey);
            grpAddRule.Controls.Add(btnDetectTarget);
            grpAddRule.Controls.Add(btnAddMapping);
            grpAddRule.Controls.Add(lblHelp);

            // Right GroupBox: Active Mappings List
            grpMappings = new GroupBox();
            grpMappings.Text = "Active Key Remappings";
            grpMappings.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            grpMappings.Location = new Point(360, 80);
            grpMappings.Size = new Size(330, 370);

            lstMappings = new ListView();
            lstMappings.Location = new Point(15, 30);
            lstMappings.Size = new Size(300, 275);
            lstMappings.View = View.Details;
            lstMappings.FullRowSelect = true;
            lstMappings.CheckBoxes = true;
            lstMappings.GridLines = true;
            lstMappings.Font = new Font("Segoe UI", 9.5F);
            lstMappings.Columns.Add("Source Key", 120);
            lstMappings.Columns.Add("➔  Target Key", 120);
            lstMappings.ItemChecked += LstMappings_ItemChecked;

            btnRemoveMapping = new Button { Text = "🗑️ Remove Selected", Location = new Point(15, 315), Size = new Size(145, 35), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnRemoveMapping.Click += BtnRemoveMapping_Click;

            btnClearAll = new Button { Text = "⚠️ Clear All", Location = new Point(170, 315), Size = new Size(145, 35), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnClearAll.Click += BtnClearAll_Click;

            grpMappings.Controls.Add(lstMappings);
            grpMappings.Controls.Add(btnRemoveMapping);
            grpMappings.Controls.Add(btnClearAll);

            // Bottom Panel
            bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 50;
            bottomPanel.Padding = new Padding(15, 5, 15, 5);

            chkAutoStart = new CheckBox();
            chkAutoStart.Text = "🚀 Auto-start on PC boot (Minimized in Tray)";
            chkAutoStart.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            chkAutoStart.AutoSize = true;
            chkAutoStart.Location = new Point(15, 14);
            chkAutoStart.CheckedChanged += ChkAutoStart_CheckedChanged;

            btnMinimizeTray = new Button();
            btnMinimizeTray.Text = "📥 Minimize to Tray";
            btnMinimizeTray.Size = new Size(130, 30);
            btnMinimizeTray.Location = new Point(360, 10);
            btnMinimizeTray.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnMinimizeTray.FlatStyle = FlatStyle.Flat;
            btnMinimizeTray.Cursor = Cursors.Hand;
            btnMinimizeTray.Click += (s, e) => { this.Hide(); trayIcon.ShowBalloonTip(1500, "Key Changer PC", "Minimized to tray. Remapping is running.", ToolTipIcon.Info); };

            lblFootprint = new Label();
            lblFootprint.Text = "RAM: ~12 MB | CPU: 0%";
            lblFootprint.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblFootprint.AutoSize = true;
            lblFootprint.Location = new Point(540, 17);

            bottomPanel.Controls.Add(chkAutoStart);
            bottomPanel.Controls.Add(btnMinimizeTray);
            bottomPanel.Controls.Add(lblFootprint);

            this.Controls.Add(grpAddRule);
            this.Controls.Add(grpMappings);
            this.Controls.Add(headerPanel);
            this.Controls.Add(bottomPanel);

            // System Tray Setup
            trayMenu = new ContextMenuStrip();
            trayItemStatus = new ToolStripMenuItem("Status: Active", null, (s, e) => BtnStatusToggle_Click(s, e));
            ToolStripMenuItem trayOpen = new ToolStripMenuItem("Open Key Changer", null, (s, e) => RestoreFromTray());
            ToolStripMenuItem trayExit = new ToolStripMenuItem("Exit Application", null, (s, e) => ExitApplication());

            trayMenu.Items.Add(trayItemStatus);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(trayOpen);
            trayMenu.Items.Add(trayExit);

            trayIcon = new NotifyIcon();
            trayIcon.Text = "Key Changer PC";
            trayIcon.Icon = SystemIcons.Application;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += (s, e) => RestoreFromTray();

            this.FormClosing += MainForm_FormClosing;
            this.Resize += MainForm_Resize;
        }

        private void ApplyDarkTheme()
        {
            Color bgDark = Color.FromArgb(30, 30, 46);       // Catppuccin Base / Dark
            Color bgCard = Color.FromArgb(42, 42, 60);       // Surface
            Color fgText = Color.FromArgb(205, 214, 244);    // Text
            Color fgSubtext = Color.FromArgb(166, 173, 200); // Subtext
            Color accentBlue = Color.FromArgb(116, 199, 236); // Cyan/Blue
            Color accentRed = Color.FromArgb(243, 139, 168);  // Pink/Red

            this.BackColor = bgDark;
            this.ForeColor = fgText;

            headerPanel.BackColor = bgCard;
            lblTitle.ForeColor = accentBlue;
            lblSubtitle.ForeColor = fgSubtext;

            grpAddRule.ForeColor = fgText;
            grpAddRule.BackColor = bgDark;

            grpMappings.ForeColor = fgText;
            grpMappings.BackColor = bgDark;

            bottomPanel.BackColor = bgCard;
            lblFootprint.ForeColor = accentBlue;
            chkAutoStart.ForeColor = fgText;

            cboPresets.BackColor = bgCard; cboPresets.ForeColor = fgText;
            cboSourceKey.BackColor = bgCard; cboSourceKey.ForeColor = fgText;
            cboTargetKey.BackColor = bgCard; cboTargetKey.ForeColor = fgText;

            btnDetectSource.BackColor = bgCard; btnDetectSource.ForeColor = accentBlue; btnDetectSource.FlatAppearance.BorderColor = accentBlue;
            btnDetectTarget.BackColor = bgCard; btnDetectTarget.ForeColor = accentBlue; btnDetectTarget.FlatAppearance.BorderColor = accentBlue;

            btnAddMapping.BackColor = accentBlue;
            btnAddMapping.ForeColor = bgDark;
            btnAddMapping.FlatAppearance.BorderSize = 0;

            lstMappings.BackColor = bgCard;
            lstMappings.ForeColor = fgText;

            btnRemoveMapping.BackColor = bgCard; btnRemoveMapping.ForeColor = accentRed; btnRemoveMapping.FlatAppearance.BorderColor = accentRed;
            btnClearAll.BackColor = bgCard; btnClearAll.ForeColor = accentRed; btnClearAll.FlatAppearance.BorderColor = accentRed;
            btnMinimizeTray.BackColor = bgCard; btnMinimizeTray.ForeColor = fgText; btnMinimizeTray.FlatAppearance.BorderColor = fgSubtext;
        }

        private void PopulateKeyDropdowns()
        {
            cboSourceKey.Items.Clear();
            cboTargetKey.Items.Clear();

            // Common keyboard keys listed cleanly
            List<Keys> availableKeys = new List<Keys>
            {
                Keys.Insert, Keys.Delete, Keys.Back, Keys.Return, Keys.Tab, Keys.Space, Keys.Capital, Keys.Escape,
                Keys.Home, Keys.End, Keys.PageUp, Keys.Next, Keys.Left, Keys.Up, Keys.Right, Keys.Down,
                Keys.OemPipe, Keys.OemQuestion, Keys.OemSemicolon, Keys.OemQuotes, Keys.OemOpenBrackets, Keys.OemCloseBrackets,
                Keys.Oemcomma, Keys.OemPeriod, Keys.Oemplus, Keys.OemMinus, Keys.Oemtilde,
                Keys.F1, Keys.F2, Keys.F3, Keys.F4, Keys.F5, Keys.F6, Keys.F7, Keys.F8, Keys.F9, Keys.F10, Keys.F11, Keys.F12,
                Keys.LControlKey, Keys.RControlKey, Keys.LMenu, Keys.RMenu, Keys.LShiftKey, Keys.RShiftKey, Keys.LWin, Keys.RWin,
                Keys.Apps, Keys.PrintScreen, Keys.Scroll, Keys.Pause, Keys.NumLock
            };

            // Add A-Z, 0-9
            for (Keys k = Keys.A; k <= Keys.Z; k++) availableKeys.Add(k);
            for (Keys k = Keys.D0; k <= Keys.D9; k++) availableKeys.Add(k);

            availableKeys.Sort((a, b) => a.ToString().CompareTo(b.ToString()));

            foreach (Keys k in availableKeys)
            {
                cboSourceKey.Items.Add(k);
                cboTargetKey.Items.Add(k);
            }

            cboSourceKey.SelectedItem = Keys.Insert;
            cboTargetKey.SelectedItem = Keys.Delete;
        }

        private void LoadSavedState()
        {
            chkAutoStart.Checked = AutoStartManager.IsAutoStartEnabled();
            RefreshMappingsListView();
        }

        private void RefreshMappingsListView()
        {
            lstMappings.Items.Clear();
            foreach (var m in _settings.Mappings)
            {
                ListViewItem item = new ListViewItem(m.SourceKey.ToString());
                item.SubItems.Add(m.TargetKey.ToString());
                item.Checked = m.IsEnabled;
                item.Tag = m;
                lstMappings.Items.Add(item);
            }
        }

        private void CboPresets_SelectedIndexChanged(object sender, EventArgs e)
        {
            int idx = cboPresets.SelectedIndex;
            if (idx == 1) // Insert -> Delete
            {
                cboSourceKey.SelectedItem = Keys.Insert;
                cboTargetKey.SelectedItem = Keys.Delete;
            }
            else if (idx == 2) // \ -> Backspace
            {
                cboSourceKey.SelectedItem = Keys.OemPipe;
                cboTargetKey.SelectedItem = Keys.Back;
            }
            else if (idx == 3) // CapsLock -> Control
            {
                cboSourceKey.SelectedItem = Keys.Capital;
                cboTargetKey.SelectedItem = Keys.LControlKey;
            }
            else if (idx == 4) // Right Alt -> Win
            {
                cboSourceKey.SelectedItem = Keys.RMenu;
                cboTargetKey.SelectedItem = Keys.LWin;
            }
            else if (idx == 5) // F1 -> Escape
            {
                cboSourceKey.SelectedItem = Keys.F1;
                cboTargetKey.SelectedItem = Keys.Escape;
            }
        }

        private void StartKeyDetection(bool isSource)
        {
            _detectingSource = isSource;
            _detectingTarget = !isSource;
            _hook.CapturingMode = true;

            Button targetBtn = isSource ? btnDetectSource : btnDetectTarget;
            targetBtn.Text = "PRESS KEY...";
            targetBtn.BackColor = Color.FromArgb(249, 226, 175); // Yellow accent
            targetBtn.ForeColor = Color.Black;
        }

        private void OnKeyCaptured(Keys key)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<Keys>(OnKeyCaptured), key);
                return;
            }

            _hook.CapturingMode = false;

            if (_detectingSource)
            {
                if (!cboSourceKey.Items.Contains(key)) cboSourceKey.Items.Add(key);
                cboSourceKey.SelectedItem = key;
                btnDetectSource.Text = "🎯 Detect";
                btnDetectSource.BackColor = Color.FromArgb(42, 42, 60);
                btnDetectSource.ForeColor = Color.FromArgb(116, 199, 236);
                _detectingSource = false;
            }
            else if (_detectingTarget)
            {
                if (!cboTargetKey.Items.Contains(key)) cboTargetKey.Items.Add(key);
                cboTargetKey.SelectedItem = key;
                btnDetectTarget.Text = "🎯 Detect";
                btnDetectTarget.BackColor = Color.FromArgb(42, 42, 60);
                btnDetectTarget.ForeColor = Color.FromArgb(116, 199, 236);
                _detectingTarget = false;
            }
        }

        private void BtnAddMapping_Click(object sender, EventArgs e)
        {
            if (cboSourceKey.SelectedItem == null || cboTargetKey.SelectedItem == null)
            {
                MessageBox.Show("Please select both a broken source key and a target key.", "Invalid Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Keys src = (Keys)cboSourceKey.SelectedItem;
            Keys tgt = (Keys)cboTargetKey.SelectedItem;

            if (src == tgt)
            {
                MessageBox.Show("Source key and Target key cannot be the same!", "Invalid Mapping", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Remove existing mapping for same source key if exists
            _settings.Mappings.RemoveAll(m => m.SourceKey == src);
            _settings.Mappings.Add(new KeyMapping(src, tgt, true));

            SaveAndUpdateHook();
            RefreshMappingsListView();
        }

        private void LstMappings_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            KeyMapping m = e.Item.Tag as KeyMapping;
            if (m != null && m.IsEnabled != e.Item.Checked)
            {
                m.IsEnabled = e.Item.Checked;
                SaveAndUpdateHook();
            }
        }

        private void BtnRemoveMapping_Click(object sender, EventArgs e)
        {
            if (lstMappings.SelectedItems.Count > 0)
            {
                foreach (ListViewItem item in lstMappings.SelectedItems)
                {
                    KeyMapping m = item.Tag as KeyMapping;
                    if (m != null) _settings.Mappings.Remove(m);
                }
                SaveAndUpdateHook();
                RefreshMappingsListView();
            }
        }

        private void BtnClearAll_Click(object sender, EventArgs e)
        {
            if (_settings.Mappings.Count > 0)
            {
                if (MessageBox.Show("Are you sure you want to clear all key remappings?", "Clear All", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _settings.Mappings.Clear();
                    SaveAndUpdateHook();
                    RefreshMappingsListView();
                }
            }
        }

        private void BtnStatusToggle_Click(object sender, EventArgs e)
        {
            _settings.RemapEnabled = !_settings.RemapEnabled;
            if (_settings.RemapEnabled)
            {
                _hook.Start();
            }
            else
            {
                _hook.Stop();
            }
            SaveAndUpdateHook();
            UpdateStatusUI();
        }

        private void ChkAutoStart_CheckedChanged(object sender, EventArgs e)
        {
            _settings.AutoStart = chkAutoStart.Checked;
            AutoStartManager.SetAutoStart(chkAutoStart.Checked);
            ProfileManager.SaveSettings(_settings);
        }

        private void SaveAndUpdateHook()
        {
            ProfileManager.SaveSettings(_settings);
            _hook.SetMappings(_settings.Mappings);
        }

        private void UpdateStatusUI()
        {
            if (_settings.RemapEnabled && _hook.IsHookActive)
            {
                btnStatusToggle.Text = "🟢 REMAP ACTIVE";
                btnStatusToggle.BackColor = Color.FromArgb(166, 227, 161); // Light Green
                btnStatusToggle.ForeColor = Color.FromArgb(30, 30, 46);
                trayItemStatus.Text = "Status: ACTIVE (Click to Disable)";
                trayIcon.Text = "Key Changer PC - ACTIVE";
            }
            else
            {
                btnStatusToggle.Text = "🔴 REMAP OFF";
                btnStatusToggle.BackColor = Color.FromArgb(243, 139, 168); // Soft Red
                btnStatusToggle.ForeColor = Color.FromArgb(30, 30, 46);
                trayItemStatus.Text = "Status: DISABLED (Click to Enable)";
                trayIcon.Text = "Key Changer PC - DISABLED";
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
            this.BringToFront();
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                this.ShowInTaskbar = false;
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Close to tray on user clicking 'X' unless exiting application explicitly
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                this.ShowInTaskbar = false;
                trayIcon.ShowBalloonTip(1500, "Key Changer PC", "App is running minimized in system tray.", ToolTipIcon.Info);
            }
        }

        private void ExitApplication()
        {
            _hook.Dispose();
            trayIcon.Visible = false;
            trayIcon.Dispose();
            Application.ExitThread();
            Environment.Exit(0);
        }
    }
}
