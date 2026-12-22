using Microsoft.Win32;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public sealed record InstalledList(IReadOnlyList<InstalledApp> Items, int Skipped);

public static class AppInventory
{
    public static InstalledList Read(CancellationToken token)
    {
        const string branch = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        HashSet<InstalledApp> rows = [];
        int skipped = 0;
        static bool Access(Exception ex) => ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;
        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var root = baseKey.OpenSubKey(branch);
                if (root == null) continue;
                foreach (string id in root.GetSubKeyNames())
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        using var key = root.OpenSubKey(id);
                        if (key == null) { skipped++; continue; }
                        object? Read(string name) => key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                        var row = InstalledApp.From(Read("DisplayName") as string, Read("Publisher") as string,
                            Read("DisplayVersion") as string, Read("InstallDate") as string, Read("EstimatedSize") as int?,
                            Read("WindowsInstaller") is 1, Read("SystemComponent") is 1 || Read("ParentKeyName") != null,
                            Read("NoRemove") is 1);
                        if (row != null) rows.Add(row);
                    }
                    catch (Exception ex) when (Access(ex)) { skipped++; }
                }
            }
            catch (Exception ex) when (Access(ex)) { skipped++; }
        }
        return new(rows.OrderByDescending(r=>r.Bytes).ThenBy(r=>r.Name).ToArray(),skipped);
    }
}
