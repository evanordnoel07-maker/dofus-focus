// =====================================================================
//  Dofus Focus : une barre pour passer d'un compte Dofus a l'autre
//  (dans l'esprit des "organizers" multi-compte).
//
//  - Un bouton par personnage (nom + classe), detectes tout seuls,
//    meme quand un compte est ouvert apres coup.
//  - Le perso affiche a l'ecran est en dore. Clic sur un bouton = passer dessus.
//  - Clic droit sur un perso : le deplacer (ordre d'initiative). Garde en memoire.
//  - Raccourcis reglables dans le programme (menu > Raccourcis...) :
//    par defaut Ctrl+1 a Ctrl+8, Ctrl+Espace (suivant), Ctrl+Maj+Espace (precedent).
//  - Menu : barre horizontale/verticale, toujours au premier plan,
//    rafraichir, raccourcis, quitter. Position retenue.
//
//  Il n'envoie AUCUNE touche ni aucun clic au jeu et ne lit pas le jeu :
//  il met seulement une fenetre au premier plan (1 touche = 1 action).
//
//  Reglages : %APPDATA%\DofusFocus\ (raccourcis.ini, ordre.txt, position.txt)
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Dofus Focus")]
[assembly: AssemblyDescription("Barre pour passer d'une fenetre Dofus a l'autre (multi-compte)")]
[assembly: AssemblyProduct("Dofus Focus")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

public static class Program
{
    public const int PersoCount = 8;
    const string MsgDejaLance = "Dofus Focus est d\u00e9j\u00e0 lanc\u00e9.\nDouble-clique sur son ic\u00f4ne pr\u00e8s de l'horloge pour afficher la barre.";
    public static readonly string[] Ids = {
        "Perso1", "Perso2", "Perso3", "Perso4", "Perso5", "Perso6", "Perso7", "Perso8", "Suivant", "Precedent" };
    public static readonly string[] Pretty = {
        "Personnage 1", "Personnage 2", "Personnage 3", "Personnage 4",
        "Personnage 5", "Personnage 6", "Personnage 7", "Personnage 8",
        "Personnage suivant", "Personnage pr\u00e9c\u00e9dent" };
    public static readonly string[] Defaults = {
        "Ctrl+1", "Ctrl+2", "Ctrl+3", "Ctrl+4", "Ctrl+5", "Ctrl+6", "Ctrl+7", "Ctrl+8",
        "Ctrl+Space", "Ctrl+Shift+Space" };

    [STAThread]
    static void Main()
    {
        bool created;
        using (var mutex = new Mutex(true, "Local\\DofusFocus", out created))
        {
            if (!created)
            {
                MessageBox.Show(MsgDejaLance, "Dofus Focus");
                return;
            }
            string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DofusFocus");
            Directory.CreateDirectory(dataDir);
            string ini = Path.Combine(dataDir, "raccourcis.ini");
            string[] texts = LoadKeys(ini);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new DofusFocusApp(texts, ini, dataDir));
        }
    }

    public static string[] LoadKeys(string path)
    {
        var texts = (string[])Defaults.Clone();
        try
        {
            if (!File.Exists(path)) { SaveKeys(path, texts); return texts; }
            foreach (string raw in File.ReadAllLines(path))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#") || l.StartsWith(";")) continue;
                int eq = l.IndexOf('=');
                if (eq <= 0) continue;
                int i = Array.IndexOf(Ids, l.Substring(0, eq).Trim());
                if (i >= 0) texts[i] = l.Substring(eq + 1).Trim();
            }
        }
        catch { }
        return texts;
    }

    public static void SaveKeys(string path, string[] texts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Raccourcis de Dofus Focus (se reglent dans le programme : menu > Raccourcis...).");
        for (int i = 0; i < Ids.Length; i++) sb.AppendLine(Ids[i] + "=" + texts[i]);
        try { File.WriteAllText(path, sb.ToString()); } catch { }
    }

    public static bool ParseKey(string text, out uint mods, out uint vk)
    {
        mods = 0; vk = 0;
        foreach (string part in text.Split('+'))
        {
            string t = part.Trim();
            if (t.Length == 0) continue;
            string u = t.ToLowerInvariant();
            if (u == "ctrl" || u == "control") { mods |= 2; continue; }
            if (u == "alt") { mods |= 1; continue; }
            if (u == "shift" || u == "maj") { mods |= 4; continue; }
            if (u == "espace") t = "Space";
            if (t.Length == 1 && char.IsDigit(t[0])) t = "D" + t;
            try { vk = (uint)(Keys)Enum.Parse(typeof(Keys), t, true); }
            catch { return false; }
        }
        return vk != 0;
    }

    /// Texte affiche a l'utilisateur ("Ctrl+Space" -> "Ctrl+Espace").
    public static string Display(string text)
    {
        if (text.Length == 0) return "(aucun)";
        return text.Replace("Shift", "Maj").Replace("Space", "Espace");
    }
}

/// Fenetre de reglage des raccourcis : on clique dans une case et on appuie sur la combinaison.
public class ShortcutDialog : Form
{
    public string[] Result;
    readonly TextBox[] boxes;

    public ShortcutDialog(string[] current)
    {
        Result = (string[])current.Clone();
        Text = "Dofus Focus : raccourcis";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10f);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);

        var root = new FlowLayoutPanel();
        root.FlowDirection = FlowDirection.TopDown;
        root.AutoSize = true;
        root.WrapContents = false;

        var help = new Label();
        help.AutoSize = true;
        help.MaximumSize = new Size(420, 0);
        help.Text = "Clique dans une case, puis appuie sur la combinaison voulue (par exemple Ctrl+1, Alt+A ou F2).\n" +
                    "Retour arri\u00e8re ou Suppr : aucun raccourci.  \u00c9vite F1 seul : il passe le tour dans Dofus.";
        help.Margin = new Padding(3, 3, 3, 10);
        root.Controls.Add(help);

        var grid = new TableLayoutPanel();
        grid.ColumnCount = 3;
        grid.AutoSize = true;
        boxes = new TextBox[Program.Ids.Length];
        for (int i = 0; i < Program.Ids.Length; i++)
        {
            int k = i;
            var lbl = new Label();
            lbl.Text = Program.Pretty[i];
            lbl.AutoSize = true;
            lbl.Anchor = AnchorStyles.Left;
            lbl.Margin = new Padding(3, 6, 12, 6);

            var tb = new TextBox();
            tb.ReadOnly = true;
            tb.BackColor = SystemColors.Window;
            tb.Width = 190;
            tb.Text = Program.Display(Result[i]);
            tb.Cursor = Cursors.Hand;
            tb.PreviewKeyDown += (s, e) => { e.IsInputKey = true; };
            tb.KeyDown += (s, e) => CaptureKey(k, e);
            tb.GotFocus += (s, e) => { tb.BackColor = Color.FromArgb(255, 244, 214); };
            tb.LostFocus += (s, e) => { tb.BackColor = SystemColors.Window; tb.Text = Program.Display(Result[k]); };
            boxes[i] = tb;

            var clear = new Button();
            clear.Text = "Effacer";
            clear.AutoSize = true;
            clear.TabStop = false;
            clear.Click += (s, e) => { Result[k] = ""; boxes[k].Text = Program.Display(""); };

            grid.Controls.Add(lbl, 0, i);
            grid.Controls.Add(tb, 1, i);
            grid.Controls.Add(clear, 2, i);
        }
        root.Controls.Add(grid);

        var buttons = new FlowLayoutPanel();
        buttons.AutoSize = true;
        buttons.FlowDirection = FlowDirection.LeftToRight;
        buttons.Margin = new Padding(0, 10, 0, 0);
        var save = new Button(); save.Text = "Enregistrer"; save.AutoSize = true;
        save.Click += (s, e) => { if (Validate2()) { DialogResult = DialogResult.OK; Close(); } };
        var cancel = new Button(); cancel.Text = "Annuler"; cancel.AutoSize = true;
        cancel.DialogResult = DialogResult.Cancel;
        var reset = new Button(); reset.Text = "Par d\u00e9faut"; reset.AutoSize = true;
        reset.Click += (s, e) =>
        {
            Result = (string[])Program.Defaults.Clone();
            for (int i = 0; i < boxes.Length; i++) boxes[i].Text = Program.Display(Result[i]);
        };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(reset);
        root.Controls.Add(buttons);

        Controls.Add(root);
        AcceptButton = null;
        CancelButton = cancel;
    }

    static string KeyName(Keys k)
    {
        if (k >= Keys.D0 && k <= Keys.D9) return ((int)(k - Keys.D0)).ToString();
        return k.ToString();
    }

    void CaptureKey(int i, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        Keys k = e.KeyCode;
        string mods = (e.Control ? "Ctrl+" : "") + (e.Alt ? "Alt+" : "") + (e.Shift ? "Shift+" : "");
        if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin)
        {
            boxes[i].Text = Program.Display(mods) + "\u2026";
            return;
        }
        if (mods.Length == 0 && (k == Keys.Back || k == Keys.Delete))
        {
            Result[i] = "";
            boxes[i].Text = Program.Display("");
            return;
        }
        if (mods.Length == 0 && k == Keys.Escape) { boxes[i].Text = Program.Display(Result[i]); return; }
        Result[i] = mods + KeyName(k);
        boxes[i].Text = Program.Display(Result[i]);
    }

    bool Validate2()
    {
        for (int i = 0; i < Result.Length; i++)
        {
            if (Result[i].Length == 0) continue;
            for (int j = i + 1; j < Result.Length; j++)
            {
                if (string.Equals(Result[i], Result[j], StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Le raccourci " + Program.Display(Result[i]) + " est utilis\u00e9 deux fois :\n" +
                        Program.Pretty[i] + " et " + Program.Pretty[j] + ".", "Dofus Focus");
                    return false;
                }
            }
        }
        return true;
    }
}

public class DofusFocusApp : Form
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr lParam);

    static readonly Color Bg   = Color.FromArgb(30, 28, 26);
    static readonly Color Btn  = Color.FromArgb(60, 56, 51);
    static readonly Color Act  = Color.FromArgb(214, 162, 60);
    static readonly Color Txt  = Color.FromArgb(236, 229, 216);
    static readonly Color Dark = Color.FromArgb(28, 22, 12);
    const string Waiting = "Connexion\u2026";

    string[] keyTexts;
    readonly uint[] mods = new uint[10];
    readonly uint[] vks = new uint[10];
    readonly string[] labels = new string[10];
    readonly int nPersos = Program.PersoCount;
    readonly string iniPath;
    readonly string orderFile;
    readonly string posFile;
    readonly string layoutFile;

    readonly List<IntPtr> wins = new List<IntPtr>();
    readonly List<string> names = new List<string>();
    readonly List<string> classes = new List<string>();
    readonly List<string> titles = new List<string>();
    readonly List<string> order = new List<string>();
    readonly List<Button> buttons = new List<Button>();
    readonly List<string> failed = new List<string>();

    readonly FlowLayoutPanel bar = new FlowLayoutPanel();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly ToolTip tip = new ToolTip();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    string signature = "";
    IntPtr lastFg = IntPtr.Zero;
    int current = -1;
    int tickCount = 0;
    bool vertical = false;
    bool reallyQuit = false;
    bool trayHintShown = false;
    readonly NotifyIcon tray = new NotifyIcon();

    public DofusFocusApp(string[] keyTexts, string iniPath, string dataDir)
    {
        this.keyTexts = keyTexts; this.iniPath = iniPath;
        orderFile = Path.Combine(dataDir, "ordre.txt");
        posFile = Path.Combine(dataDir, "position.txt");
        layoutFile = Path.Combine(dataDir, "vertical.txt");
        vertical = File.Exists(layoutFile);

        Text = "Dofus Focus";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { Icon = SystemIcons.Application; }
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        MaximizeBox = false;
        TopMost = true;
        BackColor = Bg;
        ForeColor = Txt;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        StartPosition = FormStartPosition.Manual;

        bar.AutoSize = true;
        bar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        bar.WrapContents = false;
        bar.FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight;
        bar.Padding = new Padding(4);
        bar.Location = new Point(0, 0);
        Controls.Add(bar);

        var keys = new ToolStripMenuItem("Raccourcis\u2026");
        keys.Font = new Font(keys.Font, FontStyle.Bold);
        keys.Click += (s, e) => EditKeys();
        var layout = new ToolStripMenuItem("Barre verticale");
        layout.Checked = vertical;
        layout.Click += (s, e) =>
        {
            vertical = !vertical;
            layout.Checked = vertical;
            bar.FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight;
            try { if (vertical) File.WriteAllText(layoutFile, "1"); else File.Delete(layoutFile); } catch { }
            FindWindows(true);
        };
        var pin = new ToolStripMenuItem("Toujours au premier plan");
        pin.Checked = true;
        pin.Click += (s, e) => { TopMost = !TopMost; pin.Checked = TopMost; };
        var refresh = new ToolStripMenuItem("Rafra\u00eechir");
        refresh.Click += (s, e) => FindWindows(true);
        var hide = new ToolStripMenuItem("Masquer la barre (raccourcis toujours actifs)");
        hide.Click += (s, e) => HideBar();
        var quit = new ToolStripMenuItem("Quitter Dofus Focus");
        quit.Click += (s, e) => Quit();
        menu.Items.Add(keys);
        menu.Items.Add(hide);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(layout);
        menu.Items.Add(pin);
        menu.Items.Add(refresh);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(quit);

        // Icone pres de l'horloge : la barre peut etre masquee, les raccourcis restent actifs.
        tray.Icon = Icon;
        tray.Text = "Dofus Focus (double-clic : afficher la barre)";
        var trayMenu = new ContextMenuStrip();
        var tShow = new ToolStripMenuItem("Afficher la barre");
        tShow.Font = new Font(tShow.Font, FontStyle.Bold);
        tShow.Click += (s, e) => ShowBar();
        var tKeys = new ToolStripMenuItem("Raccourcis\u2026");
        tKeys.Click += (s, e) => { ShowBar(); EditKeys(); };
        var tQuit = new ToolStripMenuItem("Quitter Dofus Focus");
        tQuit.Click += (s, e) => Quit();
        trayMenu.Items.Add(tShow);
        trayMenu.Items.Add(tKeys);
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add(tQuit);
        tray.ContextMenuStrip = trayMenu;
        tray.DoubleClick += (s, e) => ShowBar();
        tray.Visible = true;

        LoadOrder();
        LoadPosition();

        tick.Interval = 300;
        tick.Tick += (s, e) => OnTick();

        Shown += (s, e) =>
        {
            ShowWindow(Handle, 1);
            WindowState = FormWindowState.Normal;
            Activate();
            tick.Start();
            WarnFailed();
        };
    }

    // ------------------------------------------------------------ fichiers
    void LoadOrder()
    {
        order.Clear();
        try { if (File.Exists(orderFile)) foreach (string l in File.ReadAllLines(orderFile)) if (l.Trim().Length > 0) order.Add(l.Trim()); }
        catch { }
    }

    void SaveOrder()
    {
        try { File.WriteAllLines(orderFile, order.ToArray()); } catch { }
    }

    void LoadPosition()
    {
        Point p = new Point(-1, -1);
        try
        {
            if (File.Exists(posFile))
            {
                string[] xy = File.ReadAllText(posFile).Split(',');
                p = new Point(int.Parse(xy[0]), int.Parse(xy[1]));
            }
        }
        catch { }
        bool visible = false;
        foreach (Screen sc in Screen.AllScreens) if (sc.WorkingArea.Contains(p)) visible = true;
        if (!visible)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            p = new Point(wa.Left + wa.Width / 2 - 200, wa.Top + 8);
        }
        Location = p;
    }

    void SavePosition()
    {
        if (!Visible || WindowState != FormWindowState.Normal) return;
        try { File.WriteAllText(posFile, Location.X + "," + Location.Y); } catch { }
    }

    void HideBar()
    {
        SavePosition();
        Hide();
        if (!trayHintShown)
        {
            trayHintShown = true;
            tray.ShowBalloonTip(3000, "Dofus Focus continue en arri\u00e8re-plan",
                "Les raccourcis restent actifs. Double-clique sur cette ic\u00f4ne pour r\u00e9afficher la barre.", ToolTipIcon.Info);
        }
    }

    void ShowBar()
    {
        Show();
        WindowState = FormWindowState.Normal;
        ShowWindow(Handle, 1);
        Activate();
        FindWindows(true);
    }

    void Quit()
    {
        reallyQuit = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // La croix masque la barre (comme les organizers) ; "Quitter" arrete vraiment le programme.
        if (!reallyQuit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideBar();
            return;
        }
        SavePosition();
        base.OnFormClosing(e);
    }

    // ------------------------------------------------------------ raccourcis
    void UnregisterAll()
    {
        for (int i = 0; i < vks.Length; i++) UnregisterHotKey(Handle, i + 1);
    }

    void ApplyKeys()
    {
        UnregisterAll();
        failed.Clear();
        for (int i = 0; i < Program.Ids.Length; i++)
        {
            labels[i] = Program.Pretty[i] + " : " + Program.Display(keyTexts[i]);
            mods[i] = 0; vks[i] = 0;
            if (keyTexts[i].Length == 0) continue;
            uint m, v;
            if (!Program.ParseKey(keyTexts[i], out m, out v)) { failed.Add(labels[i] + " (non compris)"); continue; }
            mods[i] = m; vks[i] = v;
            if (!RegisterHotKey(Handle, i + 1, m | 0x4000u, v)) failed.Add(labels[i]);
        }
    }

    void WarnFailed()
    {
        if (failed.Count > 0)
            MessageBox.Show(this, "Ces raccourcis sont d\u00e9j\u00e0 pris par Windows ou un autre programme :\n" +
                string.Join("\n", failed.ToArray()) + "\n\nChoisis-en d'autres dans le menu \u2261 > Raccourcis\u2026", "Dofus Focus");
    }

    void EditKeys()
    {
        UnregisterAll();   // sinon les raccourcis actuels seraient captes pendant le reglage
        using (var dlg = new ShortcutDialog(keyTexts))
        {
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                keyTexts = dlg.Result;
                Program.SaveKeys(iniPath, keyTexts);
            }
        }
        ApplyKeys();
        FindWindows(true);
        WarnFailed();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyKeys();
        FindWindows(true);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312)
        {
            int id = m.WParam.ToInt32() - 1;
            if (id >= 0 && id < nPersos) FocusIndex(id);
            else if (id == nPersos) Step(1);
            else if (id == nPersos + 1) Step(-1);
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        tick.Stop();
        UnregisterAll();
        tray.Visible = false;
        tray.Dispose();
        base.OnFormClosed(e);
    }

    // ------------------------------------------------------------ fenetres Dofus
    static bool IsDofusProcess(uint pid)
    {
        try
        {
            var p = Process.GetProcessById((int)pid);
            return p.ProcessName.IndexOf("dofus", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch { return false; }
    }

    int OrderIndex(string name)
    {
        for (int i = 0; i < order.Count; i++)
            if (string.Equals(order[i], name, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    void FindWindows(bool force)
    {
        var found = new List<string[]>();
        var handles = new List<IntPtr>();
        EnumWindows((h, l) =>
        {
            if (!IsWindowVisible(h)) return true;
            var sb = new StringBuilder(512);
            GetWindowText(h, sb, 512);
            string t = sb.ToString();
            if (t.Length == 0) return true;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (!IsDofusProcess(pid)) return true;
            // Titre Dofus : "Pseudo - Classe - Version - Release" (ou "Dofus x.y - Release" avant connexion)
            string[] parts = t.Split(new string[] { " - " }, StringSplitOptions.None);
            string name = parts[0].Trim();
            string cls = parts.Length >= 4 ? parts[1].Trim() : "";
            if (name.StartsWith("Dofus", StringComparison.OrdinalIgnoreCase) && cls.Length == 0) name = Waiting;
            found.Add(new string[] { name, cls, t });
            handles.Add(h);
            return true;
        }, IntPtr.Zero);

        bool orderChanged = false;
        foreach (string[] f in found)
            if (f[0] != Waiting && OrderIndex(f[0]) < 0) { order.Add(f[0]); orderChanged = true; }
        if (orderChanged) SaveOrder();

        var idx = new List<int>();
        for (int i = 0; i < found.Count; i++) idx.Add(i);
        idx.Sort((a, b) =>
        {
            int ka = found[a][0] == Waiting ? 10000 + a : OrderIndex(found[a][0]);
            int kb = found[b][0] == Waiting ? 10000 + b : OrderIndex(found[b][0]);
            return ka.CompareTo(kb);
        });

        var sig = new StringBuilder();
        wins.Clear(); names.Clear(); classes.Clear(); titles.Clear();
        foreach (int i in idx)
        {
            wins.Add(handles[i]); names.Add(found[i][0]); classes.Add(found[i][1]); titles.Add(found[i][2]);
            sig.Append(handles[i].ToInt64()).Append('|').Append(found[i][2]).Append('\n');
        }
        if (force || sig.ToString() != signature)
        {
            signature = sig.ToString();
            Rebuild();
        }
    }

    // ------------------------------------------------------------ barre
    Button MakeButton(string text)
    {
        var b = new Button();
        b.Text = text;
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.MinimumSize = new Size(40, 36);
        b.Padding = new Padding(8, 2, 8, 2);
        b.Margin = new Padding(3);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = Btn;
        b.ForeColor = Txt;
        b.UseMnemonic = false;
        b.TabStop = false;
        return b;
    }

    void Rebuild()
    {
        SuspendLayout();
        var old = new List<Control>();
        foreach (Control c in bar.Controls) old.Add(c);
        bar.Controls.Clear();
        foreach (Control c in old) c.Dispose();
        buttons.Clear();

        if (wins.Count == 0)
        {
            var none = MakeButton("Aucun Dofus ouvert");
            none.Enabled = false;
            bar.Controls.Add(none);
        }

        for (int i = 0; i < wins.Count; i++)
        {
            int k = i;
            string label = (k + 1) + ". " + names[k];
            if (classes[k].Length > 0) label += "\n" + classes[k];
            var b = MakeButton(label);
            b.MinimumSize = new Size(120, 44);
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Click += (s, e) => FocusIndex(k);

            var cm = new ContextMenuStrip();
            var up = new ToolStripMenuItem(vertical ? "\u25b2 Monter" : "\u25c0 D\u00e9placer \u00e0 gauche");
            up.Enabled = k > 0 && names[k] != Waiting && names[k - 1] != Waiting;
            up.Click += (s, e) => MoveChar(k, -1);
            var down = new ToolStripMenuItem(vertical ? "\u25bc Descendre" : "D\u00e9placer \u00e0 droite \u25b6");
            down.Enabled = k < wins.Count - 1 && names[k] != Waiting && names[k + 1] != Waiting;
            down.Click += (s, e) => MoveChar(k, 1);
            cm.Items.Add(up);
            cm.Items.Add(down);
            b.ContextMenuStrip = cm;

            string key = k < nPersos ? Program.Display(keyTexts[k]) : "(aucun)";
            tip.SetToolTip(b, titles[k] + "\nRaccourci : " + key + "\nClic droit : changer l'ordre");
            bar.Controls.Add(b);
            buttons.Add(b);
        }

        var more = MakeButton("\u2261");
        more.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
        more.Click += (s, e) => menu.Show(more, new Point(0, more.Height));
        tip.SetToolTip(more, "Menu : raccourcis, barre verticale\u2026");
        bar.Controls.Add(more);

        ResumeLayout(true);
        lastFg = IntPtr.Zero;
        Highlight();
    }

    void Highlight()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == lastFg) return;
        lastFg = fg;
        for (int i = 0; i < buttons.Count && i < wins.Count; i++)
        {
            bool on = wins[i] == fg;
            if (on) current = i;
            buttons[i].BackColor = on ? Act : Btn;
            buttons[i].ForeColor = on ? Dark : Txt;
        }
    }

    void OnTick()
    {
        tickCount++;
        if (tickCount % 7 == 0) FindWindows(false);   // environ toutes les 2 s
        Highlight();
    }

    void MoveChar(int i, int dir)
    {
        int j = i + dir;
        if (j < 0 || j >= names.Count) return;
        int a = OrderIndex(names[i]);
        int b = OrderIndex(names[j]);
        if (a < 0 || b < 0) return;
        string t = order[a]; order[a] = order[b]; order[b] = t;
        SaveOrder();
        FindWindows(true);
    }

    // ------------------------------------------------------------ focus
    void FocusIndex(int i)
    {
        if (i >= 0 && i < wins.Count && !IsWindow(wins[i])) FindWindows(false);
        if (i < 0 || i >= wins.Count) return;
        IntPtr h = wins[i];
        if (IsIconic(h)) ShowWindow(h, 9);
        SetForegroundWindow(h);
        current = i;
        lastFg = IntPtr.Zero;
        Highlight();
    }

    void Step(int dir)
    {
        if (wins.Count == 0) FindWindows(false);
        if (wins.Count == 0) return;
        int k = wins.IndexOf(GetForegroundWindow());
        if (k < 0) k = current;
        int next = k < 0 ? 0 : ((k + dir) % wins.Count + wins.Count) % wins.Count;
        FocusIndex(next);
    }
}
