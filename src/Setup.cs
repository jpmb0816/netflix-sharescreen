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
        bool un = Array.Exists(args, a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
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
    static readonly string AboutLink = Path.Combine(Programs, "About " + AppInfo.Name + ".lnk");

    static void Report(Action<string, float> r, string msg, float v) { if (r != null) r(msg, v); }

    public static void Install(bool desktop, Action<string, float> r) {
        Report(r, "Copying files...", 0.25f);
        Directory.CreateDirectory(Dest);
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
        using (var f = File.Create(App)) s.CopyTo(f);
        string self = Assembly.GetExecutingAssembly().Location;
        if (!self.Equals(Uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(self, Uninst, true);

        Report(r, "Creating shortcuts...", 0.55f);
        Shortcut(StartLink, "", "Watch Netflix in a screenshare-friendly window");
        Shortcut(AboutLink, "/about", "Version and info");
        if (desktop) Shortcut(DesktopLink, "", "Watch Netflix in a screenshare-friendly window");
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
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            k.SetValue("EstimatedSize", 60, RegistryValueKind.DWord);
        }
        Report(r, "Finishing up...", 1f);
    }

    static void Shortcut(string path, string args, string desc) {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic l = sh.CreateShortcut(path);
        l.TargetPath = App; l.Arguments = args; l.WorkingDirectory = Dest;
        l.IconLocation = App + ",0"; l.Description = desc;
        l.Save();
    }

    // Returns a note if saved login couldn't be deleted.
    public static string Uninstall(bool wipeProfile, Action<string, float> r) {
        Report(r, "Removing shortcuts...", 0.3f);
        foreach (var l in new[] { DesktopLink, StartLink, AboutLink }) if (File.Exists(l)) File.Delete(l);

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
    readonly bool un;
    public bool Removed;
    int stage; // 0 = welcome, 1 = working, 2 = done
    bool opt;
    readonly Panel welcome, progress, done;
    readonly Toggle optToggle, launchToggle;
    readonly Label status, doneTitle, doneText;
    readonly Bar bar;
    readonly FlatButton primary, secondary;

    public SetupForm(bool uninstall) : base(AppInfo.Name + (uninstall ? " Uninstall" : " Setup"), 560, 400) {
        un = uninstall;
        Controls.Add(new LogoBox(64) { Location = new Point(32, 56) });
        Controls.Add(Lbl(AppInfo.Name, 20, Theme.Text, 110, 52, FontStyle.Bold));
        Controls.Add(Lbl("Version " + AppInfo.Version + "   •   Released " + AppInfo.Released, 9.5f, Theme.Muted, 113, 96));

        welcome = Page();
        if (!un) {
            welcome.Controls.Add(Lbl("Watch Netflix with friends on Discord, without the black screen.", 10.5f, Theme.Text, 32, 0, FontStyle.Regular, 496));
            welcome.Controls.Add(Lbl("INSTALL LOCATION", 8, Theme.Muted, 32, 42, FontStyle.Bold));
            welcome.Controls.Add(new Label {
                Text = Installer.Dest, Location = new Point(32, 62), Size = new Size(496, 34), BackColor = Theme.Surface,
                ForeColor = Theme.Text, Font = Theme.F(9.5f), TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0), AutoEllipsis = true
            });
            optToggle = new Toggle("Create desktop shortcut", true) { Location = new Point(32, 114) };
        } else {
            welcome.Controls.Add(Lbl("This will remove Netflix Share and its shortcuts from your PC.", 10.5f, Theme.Text, 32, 0, FontStyle.Regular, 496));
            optToggle = new Toggle("Also delete saved Netflix login", false) { Location = new Point(32, 46) };
        }
        welcome.Controls.Add(optToggle);

        progress = Page();
        status = Lbl("Preparing...", 10.5f, Theme.Text, 32, 24);
        bar = new Bar { Location = new Point(32, 60) };
        progress.Controls.Add(status); progress.Controls.Add(bar);

        done = Page();
        doneTitle = Lbl("", 15, Theme.Text, 32, 0, FontStyle.Bold);
        doneText = Lbl("", 10, Theme.Muted, 32, 40, FontStyle.Regular, 496);
        launchToggle = new Toggle("Launch Netflix Share now", true) { Location = new Point(32, 96), Visible = false };
        done.Controls.Add(doneTitle); done.Controls.Add(doneText); done.Controls.Add(launchToggle);

        Controls.Add(Link(AppInfo.GitHubShort, AppInfo.GitHub, 30, 355));
        secondary = new FlatButton("Cancel", false) { Location = new Point(300, 344) };
        primary = new FlatButton(un ? "Uninstall" : "Install", true) { Location = new Point(420, 344) };
        secondary.Click += (s, e) => Close();
        primary.Click += OnPrimary;
        Controls.Add(secondary); Controls.Add(primary);
        ShowPage(welcome);
    }

    Panel Page() {
        var p = new Panel { Location = new Point(0, 150), Size = new Size(560, 180), BackColor = Theme.Bg, Visible = false };
        Draggable(p); Controls.Add(p); return p;
    }

    void ShowPage(Panel p) { welcome.Visible = p == welcome; progress.Visible = p == progress; done.Visible = p == done; }

    protected override void OnFormClosing(FormClosingEventArgs e) { if (stage == 1) e.Cancel = true; base.OnFormClosing(e); }

    void OnPrimary(object sender, EventArgs e) {
        if (stage == 2) {
            if (launchToggle.Visible && launchToggle.Checked) try { Process.Start(Installer.App); } catch { }
            Close(); return;
        }
        if (stage != 0) return;
        stage = 1; opt = optToggle.Checked;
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
        } else if (un) {
            Removed = true;
            doneTitle.Text = "Uninstalled";
            doneText.Text = "Netflix Share has been removed from your PC." + (note != null ? "\n\n" + note : "");
        } else {
            doneTitle.Text = "You're all set";
            doneText.Text = "Netflix Share is installed. Open it any time from the Start Menu" + (opt ? " or your Desktop." : ".");
            launchToggle.Visible = true; primary.Text = "Finish";
        }
        ShowPage(done);
    }
}
