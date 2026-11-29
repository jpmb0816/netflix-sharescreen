using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Netflix Share Setup")]
[assembly: AssemblyProduct("Netflix Share")]
[assembly: AssemblyVersion("1.1.0.0")]

class Setup {
    const string Name = "Netflix Share";
    const string Version = "1.1.0";
    const string RegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NetflixShare";
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Dest = Path.Combine(Local, @"Programs\NetflixShare");
    static readonly string Profile = Path.Combine(Local, "NetflixShare");
    static readonly string[] Links = {
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk")
    };

    [STAThread]
    static int Main(string[] args) {
        bool uninstall = Array.Exists(args, a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
        bool quiet = Array.Exists(args, a => a.Equals("/quiet", StringComparison.OrdinalIgnoreCase));
        try {
            if (uninstall) Uninstall(quiet); else Install(quiet);
            return 0;
        } catch (Exception ex) {
            if (!quiet) MessageBox.Show(ex.Message, Name + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    static void Install(bool quiet) {
        if (!quiet && MessageBox.Show("Install " + Name + " " + Version + "?\n\nLocation: " + Dest,
                Name + " Setup", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;

        Directory.CreateDirectory(Dest);
        string app = Path.Combine(Dest, "NetflixShare.exe");
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
        using (var f = File.Create(app)) s.CopyTo(f);
        string uninst = Path.Combine(Dest, "Uninstall.exe");
        string self = Assembly.GetExecutingAssembly().Location;
        if (!self.Equals(uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(self, uninst, true);

        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        foreach (var l in Links) {
            dynamic lnk = sh.CreateShortcut(l);
            lnk.TargetPath = app;
            lnk.WorkingDirectory = Dest;
            lnk.IconLocation = app + ",0";
            lnk.Description = "Netflix in a screenshare-friendly window";
            lnk.Save();
        }

        using (var k = Registry.CurrentUser.CreateSubKey(RegKey)) {
            k.SetValue("DisplayName", Name);
            k.SetValue("DisplayVersion", Version);
            k.SetValue("Publisher", Name);
            k.SetValue("DisplayIcon", app);
            k.SetValue("InstallLocation", Dest);
            k.SetValue("UninstallString", "\"" + uninst + "\" /uninstall");
            k.SetValue("QuietUninstallString", "\"" + uninst + "\" /uninstall /quiet");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            k.SetValue("EstimatedSize", 50, RegistryValueKind.DWord);
        }

        if (!quiet && MessageBox.Show(Name + " installed.\n\nLaunch it now?", Name + " Setup",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            Process.Start(app);
    }

    static void Uninstall(bool quiet) {
        if (!quiet && MessageBox.Show("Uninstall " + Name + "?", Name + " Uninstall",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;

        bool wipeProfile = !quiet && Directory.Exists(Profile) &&
            MessageBox.Show("Also delete saved Netflix login and settings?", Name + " Uninstall",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        foreach (var l in Links) if (File.Exists(l)) File.Delete(l);
        Registry.CurrentUser.DeleteSubKeyTree(RegKey, false);
        string app = Path.Combine(Dest, "NetflixShare.exe");
        if (File.Exists(app)) File.Delete(app);
        if (wipeProfile) try { Directory.Delete(Profile, true); } catch {
            MessageBox.Show("Couldn't delete login data (close the Netflix window first).\nFolder: " + Profile, Name);
        }

        // Uninstall.exe can't delete itself while running; remove the folder after it exits.
        Process.Start(new ProcessStartInfo("cmd.exe",
            "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + Dest + "\"") {
            CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath()
        });

        if (!quiet) MessageBox.Show(Name + " was uninstalled.", Name + " Uninstall");
    }
}
