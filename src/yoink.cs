// yoink - a throwaway copy window for text pulled out of Claude Code replies.
// Usage: yoink.exe <file.yoink>
// Shows the file's text in an editable box with a Copy button. Deletes the file on close.
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length < 1)
        {
            MessageBox.Show("Usage: yoink.exe <file.yoink>", "yoink");
            return;
        }
        string path = args[0];
        if (path.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            path = new Uri(path).LocalPath;

        if (!File.Exists(path))
        {
            MessageBox.Show("That copy block is gone (it was already closed or pruned).", "yoink",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string text = File.ReadAllText(path, Encoding.UTF8);
        Application.Run(new PopForm(path, text));
    }
}

class PopForm : Form
{
    readonly string _path;
    readonly TextBox _box;
    readonly Button _copy;
    readonly Timer _reset;

    static readonly Color Bg = Color.FromArgb(32, 32, 32);
    static readonly Color BoxBg = Color.FromArgb(24, 24, 24);
    static readonly Color Fg = Color.FromArgb(230, 230, 230);
    static readonly Color BtnBg = Color.FromArgb(48, 48, 48);
    static readonly Color Accent = Color.FromArgb(217, 119, 87);

    public PopForm(string path, string text)
    {
        _path = path;
        text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");

        string first = text.Split(new[] { "\r\n" }, StringSplitOptions.None)[0].Trim();
        if (first.Length > 50) first = first.Substring(0, 50) + "...";
        Text = "yoink - " + (first.Length > 0 ? first : "text");
        BackColor = Bg;
        ForeColor = Fg;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        ShowInTaskbar = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(10);

        _box = new TextBox();
        _box.Multiline = true;
        _box.ReadOnly = false;
        _box.WordWrap = true;
        _box.ScrollBars = ScrollBars.Vertical;
        _box.Font = new Font("Consolas", 10.5f);
        _box.BackColor = BoxBg;
        _box.ForeColor = Fg;
        _box.BorderStyle = BorderStyle.FixedSingle;
        _box.Dock = DockStyle.Fill;
        _box.Text = text;
        _box.AcceptsTab = true;

        var bar = new FlowLayoutPanel();
        bar.Dock = DockStyle.Bottom;
        bar.FlowDirection = FlowDirection.RightToLeft;
        bar.Height = 46;
        bar.Padding = new Padding(0, 8, 0, 0);
        bar.BackColor = Bg;

        var close = MakeButton("Close");
        close.Click += delegate { Close(); };

        _copy = MakeButton("Copy");
        _copy.FlatAppearance.BorderColor = Accent;
        _copy.Click += delegate { DoCopy(); };

        var wrap = new CheckBox();
        wrap.Text = "Wrap";
        wrap.Checked = true;
        wrap.AutoSize = true;
        wrap.ForeColor = Fg;
        wrap.Margin = new Padding(0, 8, 14, 0);
        wrap.CheckedChanged += delegate
        {
            _box.WordWrap = wrap.Checked;
            _box.ScrollBars = wrap.Checked ? ScrollBars.Vertical : ScrollBars.Both;
        };

        var pin = new CheckBox();
        pin.Text = "On top";
        pin.AutoSize = true;
        pin.ForeColor = Fg;
        pin.Margin = new Padding(0, 8, 14, 0);
        pin.CheckedChanged += delegate { TopMost = pin.Checked; };

        bar.Controls.Add(close);
        bar.Controls.Add(_copy);
        bar.Controls.Add(wrap);
        bar.Controls.Add(pin);

        Controls.Add(_box);
        Controls.Add(bar);

        _reset = new Timer();
        _reset.Interval = 1500;
        _reset.Tick += delegate { _reset.Stop(); _copy.Text = "Copy"; };

        SizeToText(text);
        AcceptButton = null;
        Shown += delegate { _box.SelectionStart = 0; _box.SelectionLength = 0; _copy.Focus(); Activate(); };
        FormClosed += delegate { TryDelete(); };
    }

    Button MakeButton(string label)
    {
        var b = new Button();
        b.Text = label;
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = BtnBg;
        b.ForeColor = Fg;
        b.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
        b.Size = new Size(96, 30);
        b.Margin = new Padding(8, 0, 0, 0);
        b.Cursor = Cursors.Hand;
        return b;
    }

    void SizeToText(string text)
    {
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        var lines = text.Split(new[] { "\r\n" }, StringSplitOptions.None);
        int longest = 0;
        foreach (var l in lines) if (l.Length > longest) longest = l.Length;
        Size ch = TextRenderer.MeasureText("M", _box.Font);
        int charW = Math.Max(6, ch.Width - 6);
        int w = Math.Min(Math.Max(longest * charW + 80, 480), (int)(screen.Width * 0.6));
        int h = Math.Min(Math.Max(lines.Length * _box.Font.Height + 140, 200), (int)(screen.Height * 0.7));
        ClientSize = new Size(w, h);
        MinimumSize = new Size(360, 180);
    }

    void DoCopy()
    {
        string t = _box.Text;
        for (int i = 0; i < 5; i++)
        {
            try { Clipboard.SetText(t.Length == 0 ? " " : t, TextDataFormat.UnicodeText); break; }
            catch (ExternalException) { System.Threading.Thread.Sleep(60); }
        }
        _copy.Text = "Copied ✓";
        _reset.Stop();
        _reset.Start();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        if (keyData == (Keys.Control | Keys.Enter)) { DoCopy(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.C)) { DoCopy(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1;
        try { DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { } // dark title bar (Win10 20H1+)
    }

    void TryDelete()
    {
        try { if (File.Exists(_path)) File.Delete(_path); } catch { }
    }
}
