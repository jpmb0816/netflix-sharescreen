using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

class NetflixShare {
    [STAThread]
    static void Main() {
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] paths = {
            pf + @"\Google\Chrome\Application\chrome.exe",
            pf86 + @"\Google\Chrome\Application\chrome.exe",
            local + @"\Google\Chrome\Application\chrome.exe",
            pf86 + @"\Microsoft\Edge\Application\msedge.exe",
            pf + @"\Microsoft\Edge\Application\msedge.exe"
        };
        string b = null;
        foreach (var p in paths) if (File.Exists(p)) { b = p; break; }
        if (b == null) { MessageBox.Show("Chrome or Edge not found.", "Netflix Share"); return; }

        string args = "--user-data-dir=\"" + local + "\\NetflixShare\"" +
            " --disable-gpu --disable-gpu-compositing --disable-accelerated-video-decode" +
            " --app=https://www.netflix.com/browse --start-maximized" +
            " --no-first-run --no-default-browser-check --disable-background-timer-throttling";
        Process.Start(new ProcessStartInfo(b, args) { UseShellExecute = false });
    }
}
