using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using DVLDSystem_Business;

namespace DVLDSystem.Global
{
    /// <summary>Theme + small helpers used to build all forms in code with a consistent look.</summary>
    internal static class UI
    {
        public static readonly Color Primary = Color.FromArgb(33, 87, 138);
        public static readonly Color PrimaryDark = Color.FromArgb(22, 60, 98);
        public static readonly Color Back = Color.FromArgb(245, 247, 250);
        public static readonly Color Danger = Color.FromArgb(192, 57, 43);
        public static readonly Color Success = Color.FromArgb(39, 128, 72);

        public static readonly Font Normal = new Font("Segoe UI", 9.75f);
        public static readonly Font Bold = new Font("Segoe UI", 9.75f, FontStyle.Bold);
        public static readonly Font TitleFont = new Font("Segoe UI", 16f, FontStyle.Bold);

        public const string Unknown = "[????]";

        // ---------------- Forms ----------------
        public static void SetupDialog(Form f, string title, int width, int height)
        {
            f.Text = title;
            f.ClientSize = new Size(width, height);
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ShowInTaskbar = false;
            f.Font = Normal;
            f.BackColor = Back;
            f.AutoScaleMode = AutoScaleMode.Font;
        }

        public static Label Title(Control parent, string text, int y = 12)
        {
            var l = new Label
            {
                Text = text, Font = TitleFont, ForeColor = Primary, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, y), Size = new Size(parent.ClientSize.Width, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            parent.Controls.Add(l);
            return l;
        }

        // ---------------- Controls ----------------
        public static Label Lbl(Control p, string text, int x, int y, int w = 0, bool bold = false)
        {
            var l = new Label { UseMnemonic = false, Text = text, Location = new Point(x, y + 3), Font = bold ? Bold : Normal, ForeColor = Color.Black };
            if (w > 0) { l.AutoSize = false; l.Size = new Size(w, 22); } else l.AutoSize = true;
            p.Controls.Add(l);
            return l;
        }

        /// <summary>Caption label + bold value label. Returns the value label.</summary>
        public static Label Field(Control p, string caption, int x, int y, int captionW = 120, int valueW = 190)
        {
            Lbl(p, caption, x, y, captionW).ForeColor = Color.DimGray;
            var v = Lbl(p, Unknown, x + captionW, y, valueW, true);
            v.AutoEllipsis = true;
            return v;
        }

        public static TextBox Txt(Control p, int x, int y, int w = 200, int maxLength = 0, bool multiline = false, int h = 0)
        {
            var t = new TextBox { Location = new Point(x, y), Width = w, Multiline = multiline, Font = Normal, ForeColor = Color.Black };
            if (maxLength > 0) t.MaxLength = maxLength;
            if (multiline) { t.Height = h > 0 ? h : 60; t.ScrollBars = ScrollBars.Vertical; }
            p.Controls.Add(t);
            return t;
        }

        public static Button Btn(Control p, string text, int x, int y, EventHandler click = null, int w = 110, int h = 34, bool primary = true)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(w, h), FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Primary : Color.White, ForeColor = primary ? Color.White : Primary,
                Font = Bold, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Primary;
            if (click != null) b.Click += click;
            p.Controls.Add(b);
            return b;
        }

        public static ComboBox Cbo(Control p, int x, int y, int w = 200)
        {
            var c = new ComboBox { Location = new Point(x, y), Width = w, DropDownStyle = ComboBoxStyle.DropDownList, Font = Normal, ForeColor = Color.Black };
            p.Controls.Add(c);
            return c;
        }

        public static DateTimePicker Dtp(Control p, int x, int y, int w = 200, bool withTime = false)
        {
            var d = new DateTimePicker { Location = new Point(x, y), Width = w, Format = DateTimePickerFormat.Custom,
                CustomFormat = withTime ? "dd/MMM/yyyy  hh:mm tt" : "dd/MMM/yyyy", Font = Normal };
            p.Controls.Add(d);
            return d;
        }

        public static NumericUpDown Num(Control p, int x, int y, int w, decimal min, decimal max, int decimals = 0)
        {
            var n = new NumericUpDown { Location = new Point(x, y), Width = w, Minimum = min, Maximum = max, DecimalPlaces = decimals,
                ThousandsSeparator = true, Font = Normal };
            p.Controls.Add(n);
            return n;
        }

        public static CheckBox Chk(Control p, string text, int x, int y)
        {
            var c = new CheckBox { Text = text, Location = new Point(x, y), AutoSize = true, Font = Normal, ForeColor = Color.Black };
            p.Controls.Add(c);
            return c;
        }

        public static GroupBox Grp(Control p, string text, int x, int y, int w, int h)
        {
            var g = new GroupBox { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = Bold, ForeColor = PrimaryDark };
            p.Controls.Add(g);
            return g;
        }

        public static LinkLabel Link(Control p, string text, int x, int y, LinkLabelLinkClickedEventHandler click)
        {
            var l = new LinkLabel { Text = text, Location = new Point(x, y + 3), AutoSize = true, LinkColor = Primary, Font = Normal };
            l.LinkClicked += click;
            p.Controls.Add(l);
            return l;
        }

        public static PictureBox Pic(Control p, int x, int y, int w = 130, int h = 150)
        {
            var pb = new PictureBox { Location = new Point(x, y), Size = new Size(w, h), SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            p.Controls.Add(pb);
            return pb;
        }

        // ---------------- Messages ----------------
        public static void Info(string msg, string title = "DVLD") =>
            MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Warn(string msg, string title = "Not allowed") =>
            MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Error(string msg, string title = "Error") =>
            MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static bool Confirm(string msg, string title = "Confirm") =>
            MessageBox.Show(msg, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        /// <summary>Runs an action; business-rule errors are shown as warnings, other errors as errors.</summary>
        public static bool Try(Action action)
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                action();
                return true;
            }
            catch (clsBusinessException ex) { Warn(ex.Message); }
            catch (Exception ex) { Error("Something went wrong:\n" + ex.Message); }
            finally { Cursor.Current = Cursors.Default; }
            return false;
        }

        public static string Money(decimal value) => value.ToString("0.##") + " $";
        public static string Date(DateTime d) => d.ToString("dd/MMM/yyyy");
        public static string Date(DateTime? d) => d.HasValue ? Date(d.Value) : "-";
        public static string YesNo(bool b) => b ? "Yes" : "No";

        // ---------------- Images ----------------
        public static Image LoadImageNoLock(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (var img = Image.FromStream(fs))
                    return new Bitmap(img);
            }
            catch { return null; }
        }

        public static Image PersonImage(string path, byte gender) => LoadImageNoLock(path) ?? DefaultPersonImage(gender);

        /// <summary>Draws a simple placeholder silhouette (blue for male, pink for female).</summary>
        public static Image DefaultPersonImage(byte gender)
        {
            var bmp = new Bitmap(120, 140);
            Color c = gender == 1 ? Color.FromArgb(214, 110, 150) : Color.FromArgb(90, 130, 180);
            using (var g = Graphics.FromImage(bmp))
            using (var brush = new SolidBrush(c))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(235, 240, 245));
                g.FillEllipse(brush, 35, 18, 50, 50);
                g.FillPie(brush, 15, 75, 90, 110, 180, 180);
            }
            return bmp;
        }

        /// <summary>Paints a dark header band at the top of a form.</summary>
        public static Panel Header(Control parent, string text, int height = 56)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = height, BackColor = Primary };
            var l = new Label { UseMnemonic = false, Text = text, Dock = DockStyle.Fill, ForeColor = Color.White, Font = TitleFont,
                TextAlign = ContentAlignment.MiddleCenter };
            p.Controls.Add(l);
            parent.Controls.Add(p);
            return p;
        }
    }
}
