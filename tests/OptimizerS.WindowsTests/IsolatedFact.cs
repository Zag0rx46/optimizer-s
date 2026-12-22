using Microsoft.Win32;
using System.Security.Principal;

// Explicit opt-in is necessary but insufficient. Only run on a disposable
// Windows guest with a synthetic profile, networking off and no shared drives.
internal sealed class IsolatedFactAttribute : FactAttribute
{
    public IsolatedFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("OPTIMIZERS_TEST_VM") != "offline-disposable")
        {
            Skip = "Requires an isolated Windows guest.";
            return;
        }

        var model = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS",
            "SystemProductName", "") as string;
        using var user = WindowsIdentity.GetCurrent();
        if (model is not ("Virtual Machine" or "VirtualBox" or "VMware Virtual Platform") ||
            new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator) ||
            user.Groups == null || user.Groups.Contains(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)) ||
            System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable() ||
            DriveInfo.GetDrives().Any(d => d.DriveType == DriveType.Network))
            Skip = "Guest type, user privileges, network or mapped drives did not meet isolation requirements.";
    }
}
