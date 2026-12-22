// Only linked into the isolated guest tests.
using System.Diagnostics;

namespace OptimizerS.Windows;

internal sealed class WindowCloser(Process child, string nonce) : SingleWindowPort(child)
{
    protected override string? Identify(Process process, nint hwnd) =>
        Guid.TryParseExact(nonce, "N", out _) && process.MainWindowTitle == nonce &&
        string.Equals(process.MainModule?.FileName,
            Path.Combine(AppContext.BaseDirectory, "fixture", "OptimizerS.WindowFixture.exe"),
            StringComparison.OrdinalIgnoreCase) ? "Optimizer S test" : null;
}
