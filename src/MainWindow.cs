using System;
using System.Drawing;
using System.Windows.Forms;

namespace KeyDebounce
{
    internal sealed class MainWindow : Form
    {
        static readonly Color Paper = Color.FromArgb(239, 244, 247);
        static readonly Color Petrol = Color.FromArgb(25, 78, 104);
        static readonly Color Ink = Color.FromArgb(24, 51, 68);
        static readonly Color Muted = Color.FromArgb(80, 104, 121);

        readonly FilterController filter;
        readonly StartupRegistration startup;
        readonly CheckBox startAtSignIn;
        readonly Label startupHint;
        readonly Font body = new Font("Segoe UI", 10f);
        readonly Font heading = new Font("Segoe UI", 13f, FontStyle.Bold);
        readonly Font display = new Font("Segoe UI", 19f, FontStyle.Bold);
        readonly Label status, count, warning;
        readonly Button toggle;
        readonly NumericUpDown cutoff;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu;
        readonly ToolStripMenuItem trayToggle;
        readonly Timer refresh;
        readonly Icon appIcon;
        bool cleaned;

        internal MainWindow(FilterController filter, StartupRegistration startup)
        {
            if (filter == null) throw new ArgumentNullException("filter");
            if (startup == null) throw new ArgumentNullException("startup");
            this.filter = filter;
            this.startup = startup;
            SuspendLayout();
            Text = "Key Debounce";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = body;
            ForeColor = Ink;
            BackColor = Color.White;
            ClientSize = new Size(474, 510);
            MinimumSize = new Size(428, 524);
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (System.ComponentModel.Win32Exception) { }
            catch (ArgumentException) { }
            if (appIcon != null) Icon = appIcon;

            TableLayoutPanel root = Grid(1);
            root.Dock = DockStyle.Fill;
            root.AutoScroll = true;
            Controls.Add(root);

            TableLayoutPanel top = Grid(2);
            top.BackColor = Petrol;
            top.Padding = new Padding(20, 13, 20, 15);
            top.AutoSize = true;
            top.Dock = DockStyle.Top;
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            status = Caption("Filter active", display, Color.White);
            count = Caption("", body, Color.White);
            toggle = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(88, 34), UseVisualStyleBackColor = true, ForeColor = Ink,
                Anchor = AnchorStyles.Right, Margin = Padding.Empty, TabIndex = 0 };
            toggle.Click += delegate { ToggleFilter(); };
            top.Controls.Add(status, 0, 0);
            top.Controls.Add(count, 0, 1);
            top.Controls.Add(toggle, 1, 0);
            top.SetRowSpan(toggle, 2);
            AddRow(root, top, false);

            TableLayoutPanel settings = Grid(1);
            settings.Padding = new Padding(20, 14, 20, 15);
            settings.AutoSize = true;
            settings.Dock = DockStyle.Top;
            AddRow(root, settings, false);
            AddRow(settings, Caption("Debounce window", heading, Ink), false);
            AddRow(settings, Description("Ignore a new press of the same key this soon after release.", 6), false);

            FlowLayoutPanel timing = new FlowLayoutPanel { AutoSize = true, WrapContents = false,
                Dock = DockStyle.Top, Margin = new Padding(0, 2, 0, 8) };
            cutoff = new NumericUpDown { Minimum = 5, Maximum = 200, Width = 78,
                Value = Math.Max(5, Math.Min(200, filter.WindowMs)), Font = heading,
                AccessibleName = "Debounce window in milliseconds", Margin = Padding.Empty };
            cutoff.ValueChanged += delegate {
                if (filter.Available) filter.WindowMs = (int)cutoff.Value;
                UpdateState();
            };
            timing.Controls.Add(cutoff);
            Label unit = Caption("ms", body, Ink);
            unit.Anchor = AnchorStyles.Left;
            unit.Margin = new Padding(7, 0, 0, 0);
            timing.Controls.Add(unit);
            AddRow(settings, timing, false);
            AddRow(settings, Description("Lower it if intended double presses go missing.\nRaise it if a single press still types twice.", 0), false);
            warning = Caption("", body, Color.FromArgb(121, 58, 16));
            warning.Dock = DockStyle.Top;
            warning.Margin = new Padding(0, 8, 0, 0);
            warning.Visible = false;
            AddRow(settings, warning, false);

            startAtSignIn = new CheckBox { Text = "Start when I sign in", AutoSize = true,
                AutoCheck = false, Margin = new Padding(0, 14, 0, 0), UseVisualStyleBackColor = true };
            startAtSignIn.Click += delegate { UpdateStartup(!startAtSignIn.Checked); };
            AddRow(settings, startAtSignIn, false);
            startupHint = Description("", 0);
            startupHint.Margin = new Padding(19, 1, 0, 0);
            AddRow(settings, startupHint, false);
            UpdateStartup(null);
            Activated += delegate { UpdateStartup(null); };

            TableLayoutPanel test = Grid(1);
            test.Padding = new Padding(20, 14, 20, 16);
            test.BackColor = Paper;
            test.Dock = DockStyle.Fill;
            AddRow(root, test, true);
            AddRow(test, Caption("Typing test", heading, Ink), false);
            AddRow(test, Description("Try a word like “letter”. Nothing typed here is saved.", 8), false);
            TextBox pad = new TextBox { Multiline = true, AcceptsReturn = true, AcceptsTab = false,
                Dock = DockStyle.Fill, Margin = Padding.Empty, MinimumSize = new Size(0, 64),
                ScrollBars = ScrollBars.Vertical, AccessibleName = "Typing test scratchpad" };
            AddRow(test, pad, true);
            test.MinimumSize = new Size(0, 154);

            menu = new ContextMenuStrip();
            menu.Items.Add("&Open Key Debounce", null, delegate { Reveal(); });
            trayToggle = (ToolStripMenuItem)menu.Items.Add("&Pause filter", null, delegate { ToggleFilter(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("E&xit", null, delegate { Close(); });
            tray = new NotifyIcon { Icon = appIcon ?? SystemIcons.Application,
                Text = "Key Debounce", ContextMenuStrip = menu };
            tray.MouseDoubleClick += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left) Reveal();
            };
            UpdateState();
            tray.Visible = true;
            refresh = new Timer { Interval = 500 };
            refresh.Tick += delegate { UpdateState(); };
            refresh.Start();
            ResumeLayout(true);
        }

        static TableLayoutPanel Grid(int columns)
        {
            return new TableLayoutPanel { ColumnCount = columns, Margin = Padding.Empty,
                Padding = Padding.Empty, GrowStyle = TableLayoutPanelGrowStyle.AddRows };
        }

        static void AddRow(TableLayoutPanel panel, Control child, bool fill)
        {
            int row = panel.RowCount++;
            panel.RowStyles.Add(fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            panel.Controls.Add(child, 0, row);
        }

        static Label Caption(string text, Font font, Color color)
        {
            return new Label { Text = text, Font = font, ForeColor = color, AutoSize = true,
                Margin = Padding.Empty, UseMnemonic = false };
        }

        Label Description(string text, int bottom)
        {
            Label label = Caption(text, body, Muted);
            label.Dock = DockStyle.Top;
            label.Margin = new Padding(0, 2, 0, bottom);
            return label;
        }

        void ToggleFilter()
        {
            if (filter.Available) filter.Enabled = !filter.Enabled;
            UpdateState();
        }

        // Refresh reads only; checkbox clicks are the only actions that write.
        void UpdateStartup(bool? requested)
        {
            try
            {
                if (requested.HasValue) startup.SetEnabled(requested.Value);
                StartupState state = startup.Read();
                startAtSignIn.Checked = state == StartupState.On;
                startAtSignIn.Enabled = state != StartupState.Conflict;
                startupHint.ForeColor = state == StartupState.Conflict ? Color.FromArgb(121, 58, 16) : Muted;
                startupHint.Text = state == StartupState.OtherCopy ? "Another copy is set to start. Check this to use this copy." :
                    state == StartupState.Conflict ? "Another startup entry already uses this name. It was left unchanged." :
                    "Start filtering in the tray without opening this window.";
            }
            catch (Exception ex)
            {
                if (!(ex is System.IO.IOException || ex is UnauthorizedAccessException ||
                    ex is System.Security.SecurityException || ex is InvalidOperationException)) throw;
                if (requested.HasValue) UpdateStartup(null); // restore the actual Windows state
                else { startAtSignIn.Checked = false; startAtSignIn.Enabled = false; }
                startupHint.ForeColor = Color.FromArgb(121, 58, 16);
                startupHint.Text = (requested.HasValue ? "Couldn't change startup: " : "Couldn't read startup: ") + ex.Message;
            }
        }

        void UpdateState()
        {
            bool available = filter.Available;
            bool active = available && filter.Enabled;
            string state = !available ? "Filter unavailable" : active ? "Filter active" : "Filter paused";
            if (status.Text != state) status.Text = state;
            string action = active || !available ? "&Pause" : "&Resume";
            if (toggle.Text != action) toggle.Text = action;
            if (trayToggle.Text != action + " filter") trayToggle.Text = action + " filter";
            trayToggle.Enabled = toggle.Enabled = cutoff.Enabled = available;
            string tip = "Key Debounce: " + state;
            if (tray.Text != tip) tray.Text = tip;
            long n = filter.BlockedCount;
            string tally = n.ToString("N0") + (n == 1 ? " duplicate blocked this session" : " duplicates blocked this session");
            if (count.Text != tally) count.Text = tally;
            string message = available ? "" : (String.IsNullOrWhiteSpace(filter.Problem) ? "The filter could not start." : filter.Problem);
            if (!String.IsNullOrWhiteSpace(filter.SaveWarning))
                message += (message.Length == 0 ? "" : "\n") + "Settings not saved: " + filter.SaveWarning;
            if (warning.Text != message)
            {
                warning.Text = message;
                warning.Visible = message.Length != 0;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && tray != null && tray.Visible) Hide();
        }

        internal void Reveal()
        {
            if (IsDisposed || Disposing) return;
            WindowState = FormWindowState.Normal;
            Show();
            Activate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !cleaned)
            {
                cleaned = true;
                if (refresh != null) { refresh.Stop(); refresh.Dispose(); }
                if (tray != null) { tray.Visible = false; tray.Dispose(); }
                if (menu != null) menu.Dispose();
                base.Dispose(true);
                if (appIcon != null) appIcon.Dispose();
                display.Dispose(); heading.Dispose(); body.Dispose();
                return;
            }
            base.Dispose(disposing);
        }
    }
}
