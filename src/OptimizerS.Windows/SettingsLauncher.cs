using System.Diagnostics;

namespace OptimizerS.Windows;

public enum SettingsPage { Storage, Startup, Installed, Game, Recycle }
public static class SettingsLauncher
{
    public static bool Open(SettingsPage page)
    {
        string? uri = page switch
        {
            SettingsPage.Storage => "ms-settings:storagesense",
            SettingsPage.Startup => "ms-settings:startupapps",
            SettingsPage.Installed => "ms-settings:appsfeatures",
            SettingsPage.Recycle => "shell:RecycleBinFolder",
            SettingsPage.Game => "ms-settings:gaming-gamemode",
            _ => null
        };
        if (uri == null) return false;
        try
        {
            using var process = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            return true;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        { return false; }
    }
}
