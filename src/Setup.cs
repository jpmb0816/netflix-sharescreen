using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Netflix Share Setup")]
[assembly: AssemblyDescription("Installs or uninstalls Netflix Share")]

static class Program {
    [STAThread]
    static int Main(string[] args) {
        // Uninstall.exe uninstalls (even when double-clicked) unless started with /modify from Settings.
        bool modify = Array.Exists(args, a => a.Equals("/modify", StringComparison.OrdinalIgnoreCase));
        bool un = !modify && (Array.Exists(args, a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)) ||
            Path.GetFileName(Application.ExecutablePath).Equals("Uninstall.exe", StringComparison.OrdinalIgnoreCase));
        bool quiet = Array.Exists(args, a => a.Equals("/quiet", StringComparison.OrdinalIgnoreCase));
        if (quiet) {
            try { if (un) Installer.Uninstall(false, null); else Installer.Install(true, null); }
            catch { return 1; }
            if (un) Installer.RemoveFolderLater();
            return 0;
        }
        ModernForm.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var f = new SetupForm(un);
        Application.Run(f);
        if (f.Removed) Installer.RemoveFolderLater();
        return 0;
    }
}

static class Installer {
    const string RegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NetflixShare";
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    public static readonly string Dest = Path.Combine(Local, @"Programs\NetflixShare");
    public static readonly string App = Path.Combine(Dest, "NetflixShare.exe");
    static readonly string Uninst = Path.Combine(Dest, "Uninstall.exe");
    static readonly string Profile = Path.Combine(Local, "NetflixShare");
    static readonly string DesktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppInfo.Name + ".lnk");
    static readonly string StartLink = Path.Combine(Programs, AppInfo.Name + ".lnk");
    static readonly string OldAboutLink = Path.Combine(Programs, "About " + AppInfo.Name + ".lnk"); // from v1.2.0

    // Version currently installed, or null if not installed. Leftover files without a
    // Settings entry count as an old install, so the installer repairs and re-registers it.
    public static string InstalledVersion() {
        using (var k = Registry.CurrentUser.OpenSubKey(RegKey)) {
            string v = k != null ? k.GetValue("DisplayVersion") as string : null;
            if (v != null && File.Exists(App)) return v;
            return File.Exists(App) || File.Exists(DesktopLink) || File.Exists(StartLink) ? "0.0.0" : null;
        }
    }

    public static bool HasDesktopLink { get { return File.Exists(DesktopLink); } }

    public static int Compare(string a, string b) {
        try { return new Version(a).CompareTo(new Version(b)); } catch { return -1; }
    }

    static void Report(Action<string, float> r, string msg, float v) { if (r != null) r(msg, v); }

    // Close the launcher if it's open so its file can be replaced.
    static void StopRunningApp() {
        foreach (var p in Process.GetProcessesByName("NetflixShare")) {
            try { if (p.MainModule.FileName.Equals(App, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(3000); } }
            catch { }
        }
    }

    public static void Install(bool desktop, Action<string, float> r) {
        Report(r, "Copying files...", 0.25f);
        StopRunningApp();
        Directory.CreateDirectory(Dest);
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
        using (var f = File.Create(App)) s.CopyTo(f);
        string self = Assembly.GetExecutingAssembly().Location;
        if (!self.Equals(Uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(self, Uninst, true);

        Report(r, "Creating shortcuts...", 0.55f);
        if (File.Exists(OldAboutLink)) File.Delete(OldAboutLink);
        Shortcut(StartLink);
        if (desktop) Shortcut(DesktopLink);
        else if (File.Exists(DesktopLink)) File.Delete(DesktopLink);

        Report(r, "Registering app...", 0.85f);
        using (var k = Registry.CurrentUser.CreateSubKey(RegKey)) {
            k.SetValue("DisplayName", AppInfo.Name);
            k.SetValue("DisplayVersion", AppInfo.Version);
            k.SetValue("Publisher", "jpmb0816");
            k.SetValue("DisplayIcon", App);
            k.SetValue("InstallLocation", Dest);
            k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            k.SetValue("URLInfoAbout", AppInfo.GitHub);
            k.SetValue("HelpLink", AppInfo.GitHub);
            k.SetValue("UninstallString", "\"" + Uninst + "\" /uninstall");
            k.SetValue("QuietUninstallString", "\"" + Uninst + "\" /uninstall /quiet");
            k.SetValue("ModifyPath", "\"" + Uninst + "\" /modify");
            k.SetValue("NoModify", 0, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            k.SetValue("EstimatedSize", 60, RegistryValueKind.DWord);
        }
        Report(r, "Finishing up...", 1f);
    }

    static void Shortcut(string path) {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic l = sh.CreateShortcut(path);
        l.TargetPath = App; l.WorkingDirectory = Dest;
        l.IconLocation = App + ",0"; l.Description = "Watch Netflix in a screenshare-friendly window";
        l.Save();
    }

    // Returns a note if saved login couldn't be deleted.
    public static string Uninstall(bool wipeProfile, Action<string, float> r) {
        Report(r, "Removing shortcuts...", 0.3f);
        StopRunningApp();
        foreach (var l in new[] { DesktopLink, StartLink, OldAboutLink }) if (File.Exists(l)) File.Delete(l);

        Report(r, "Removing app...", 0.6f);
        Registry.CurrentUser.DeleteSubKeyTree(RegKey, false);
        if (File.Exists(App)) File.Delete(App);

        string note = null;
        if (wipeProfile && Directory.Exists(Profile)) {
            Report(r, "Deleting saved login...", 0.85f);
            try { Directory.Delete(Profile, true); }
            catch { note = "Saved login couldn't be deleted because Netflix is still open. Close it and delete:\n" + Profile; }
        }
        Report(r, "Finishing up...", 1f);
        return note;
    }

    // Uninstall.exe can't delete itself while running; remove the folder after this process exits.
    public static void RemoveFolderLater() {
        if (!Directory.Exists(Dest)) return;
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + Dest + "\"") {
            CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath()
        });
    }
}

class SetupForm : ModernForm {
    enum Mode { Install, Update, Installed, Downgrade, Uninstall }
    Mode mode;
    Mode? backMode; // set when Uninstall was chosen from the maintenance page
    OptionCard cardMain, cardRemove;
    readonly string installed;
    public bool Removed;
    int stage; // 0 = welcome, 1 = working, 2 = done
    bool opt;
    readonly Panel welcome, progress, done;
    Toggle optToggle;
    readonly Toggle launchToggle;
    readonly Label status, doneTitle, doneText;
    readonly Bar bar;
    readonly FlatButton primary, secondary;

    public SetupForm(bool uninstall) : base(AppInfo.Name + (uninstall ? " Uninstall" : " Setup"), 560, 400) {
        installed = Installer.InstalledVersion();
        if (uninstall) mode = Mode.Uninstall;
        else if (installed == null) mode = Mode.Install;
        else {
            int c = Installer.Compare(installed, AppInfo.Version);
            mode = c < 0 ? Mode.Update : c == 0 ? Mode.Installed : Mode.Downgrade;
        }

        Controls.Add(new LogoBox(64) { Location = new Point(32, 56) });
        Controls.Add(Lbl(AppInfo.Name, 20, Theme.Text, 110, 52, FontStyle.Bold));
        Controls.Add(Lbl("Version " + AppInfo.Version + "   •   Released " + AppInfo.Released, 9.5f, Theme.Muted, 113, 96));

        welcome = Page();
        progress = Page();
        status = Lbl("Preparing...", 10.5f, Theme.Text, 32, 24);
        bar = new Bar { Location = new Point(32, 60) };
        progress.Controls.Add(status); progress.Controls.Add(bar);

        done = Page();
        doneTitle = Lbl("", 15, Theme.Text, 32, 0, FontStyle.Bold);
        doneText = Lbl("", 10, Theme.Muted, 32, 40, FontStyle.Regular, 496);
        launchToggle = new Toggle("Open Netflix Share now", true) { Location = new Point(32, 96), Visible = false };
        done.Controls.Add(doneTitle); done.Controls.Add(doneText); done.Controls.Add(launchToggle);

        Controls.Add(Link(AppInfo.GitHubShort, AppInfo.GitHub, 30, 355));
        secondary = new FlatButton("Cancel", false) { Location = new Point(278, 344) };
        primary = new FlatButton("", true) { Location = new Point(398, 344), Size = new Size(132, 38) };
        secondary.Click += OnSecondary;
        primary.Click += OnPrimary;
        Controls.Add(secondary); Controls.Add(primary);
        BuildWelcome();
    }

    Panel Page() {
        var p = new Panel { Location = new Point(0, 150), Size = new Size(560, 180), BackColor = Theme.Bg, Visible = false };
        Draggable(p); Controls.Add(p); return p;
    }

    void ShowPage(Panel p) { welcome.Visible = p == welcome; progress.Visible = p == progress; done.Visible = p == done; }

    bool Maintenance { get { return mode == Mode.Update || mode == Mode.Installed || mode == Mode.Downgrade; } }

    // Shown when already installed: choose Repair / Update / Replace, or Uninstall.
    void BuildMaintenance() {
        string head = installed == "0.0.0" ? "A previous install was found. Choose an option:"
                    : AppInfo.Name + " " + installed + " is already installed. Choose an option:";
        welcome.Controls.Add(Lbl(head, 10.5f, Theme.Text, 32, 0));
        string t, d;
        if (mode == Mode.Installed) { t = "Repair"; d = "Reinstall the app and shortcuts. Your Netflix login is kept."; }
        else if (mode == Mode.Update) { t = "Update to " + AppInfo.Version; d = "Install the new version. Your Netflix login is kept."; }
        else { t = "Replace with " + AppInfo.Version; d = "Install this older version over " + installed + "."; }
        cardMain = new OptionCard(t, d) { Location = new Point(32, 40) };
        cardRemove = new OptionCard("Uninstall", "Remove Netflix Share and its shortcuts from this PC.") { Location = new Point(32, 106) };
        cardMain.Click += (s, e) => Choose(true);
        cardRemove.Click += (s, e) => Choose(false);
        welcome.Controls.Add(cardMain); welcome.Controls.Add(cardRemove);
        secondary.Text = "Cancel";
        Choose(true);
        ShowPage(welcome);
    }

    void Choose(bool main) {
        cardMain.Selected = main; cardRemove.Selected = !main;
        primary.Text = !main ? "Next" : mode == Mode.Installed ? "Repair" : mode == Mode.Update ? "Update" : "Replace";
    }

    void BuildWelcome() {
        welcome.Controls.Clear(); optToggle = null; cardMain = cardRemove = null;
        if (Maintenance) { BuildMaintenance(); return; }
        string msg, prim, sec = backMode.HasValue ? "Back" : "Cancel";
        if (mode == Mode.Install) { msg = "Watch Netflix with friends on Discord, without the black screen."; prim = "Install"; }
        else { msg = "This will remove Netflix Share and its shortcuts from your PC."; prim = "Uninstall"; }
        welcome.Controls.Add(Lbl(msg, 10.5f, Theme.Text, 32, 0, FontStyle.Regular, 496));
        if (mode == Mode.Uninstall) {
            optToggle = new Toggle("Also delete saved Netflix login", false) { Location = new Point(32, 56) };
        } else {
            welcome.Controls.Add(Lbl("INSTALL LOCATION", 8, Theme.Muted, 32, 56, FontStyle.Bold));
            welcome.Controls.Add(new Label {
                Text = Installer.Dest, Location = new Point(32, 76), Size = new Size(496, 34), BackColor = Theme.Surface,
                ForeColor = Theme.Text, Font = Theme.F(9.5f), TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0), AutoEllipsis = true
            });
            optToggle = new Toggle("Create desktop shortcut", installed == null || Installer.HasDesktopLink) { Location = new Point(32, 126) };
        }
        welcome.Controls.Add(optToggle);
        primary.Text = prim; secondary.Text = sec;
        ShowPage(welcome);
    }

    protected override void OnFormClosing(FormClosingEventArgs e) { if (stage == 1) e.Cancel = true; base.OnFormClosing(e); }

    void OnSecondary(object sender, EventArgs e) {
        if (stage == 0 && backMode.HasValue) { mode = backMode.Value; backMode = null; BuildWelcome(); return; }
        Close();
    }

    void OnPrimary(object sender, EventArgs e) {
        if (stage == 2) {
            if (launchToggle.Visible && launchToggle.Checked) try { Process.Start(Installer.App); } catch { }
            Close(); return;
        }
        if (stage != 0) return;
        if (cardRemove != null && cardRemove.Selected) { backMode = mode; mode = Mode.Uninstall; BuildWelcome(); return; }
        stage = 1; opt = optToggle != null ? optToggle.Checked : Installer.HasDesktopLink;
        bool un = mode == Mode.Uninstall;
        primary.Enabled = false; secondary.Visible = false; CloseBtn.Enabled = false;
        ShowPage(progress);
        var t = new Thread(() => {
            string err = null, note = null;
            Action<string, float> rep = (msg, v) => {
                BeginInvoke((Action)(() => { status.Text = msg; bar.Value = v; }));
                Thread.Sleep(280);
            };
            try { if (un) note = Installer.Uninstall(opt, rep); else Installer.Install(opt, rep); }
            catch (Exception ex) { err = ex.Message; }
            Thread.Sleep(250);
            BeginInvoke((Action)(() => Finish(err, note)));
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }

    void Finish(string err, string note) {
        stage = 2; primary.Enabled = true; CloseBtn.Enabled = true; primary.Text = "Close";
        if (err != null) {
            doneTitle.Text = "Something went wrong"; doneText.Text = err;
        } else if (mode == Mode.Uninstall) {
            Removed = true;
            doneTitle.Text = "Uninstalled";
            doneText.Text = "Netflix Share has been removed from your PC." + (note != null ? "\n\n" + note : "");
        } else {
            doneTitle.Text = mode == Mode.Update ? "Updated to " + AppInfo.Version
                           : mode == Mode.Installed ? "Repaired" : "You're all set";
            doneText.Text = "Open Netflix Share any time from the Start Menu" + (opt ? " or your Desktop." : ".");
            launchToggle.Visible = true; primary.Text = "Finish";
        }
        ShowPage(done);
    }
}
