using System.Reflection;

[assembly: AssemblyProduct(AppInfo.Name)]
[assembly: AssemblyCompany("jpmb0816")]
[assembly: AssemblyCopyright("github.com/jpmb0816/netflix-sharescreen")]
[assembly: AssemblyVersion(AppInfo.Version + ".0")]
[assembly: AssemblyFileVersion(AppInfo.Version + ".0")]

// Update Version and Released for each release.
static class AppInfo {
    public const string Name = "Netflix Share";
    public const string Version = "1.5.0";
    public const string Released = "November 30, 2026";
    public const string GitHub = "https://github.com/jpmb0816/netflix-sharescreen";
    public static string GitHubShort { get { return GitHub.Replace("https://", ""); } }
}
