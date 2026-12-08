using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace DaBeasto.Storage.Desktop;

public static class Program
{
    [STAThread]
    public static int Main(string[] args) => Run(
        ReadLayout,
        args.Length > 0 ? args[0] : null, args.Length > 1 ? args[1] : null);

    public static int Run(Func<string, string> readLayout, string? initialFolder, string? initialException)
    {
        var app = new Application();
        return app.Run(CreateWindow(readLayout, initialFolder, initialException));
    }

    public static Window CreateWindow(Func<string, string> readLayout, string? initialFolder, string? initialException)
    {
        var window = (Window)XamlReader.Parse(readLayout("DesktopShell.xaml"));
        var workspace = (FrameworkElement)XamlReader.Parse(readLayout("StorageWorkspace.xaml"));
        var comingSoon = (FrameworkElement)XamlReader.Parse(readLayout("ComingSoonView.xaml"));
        var confirmation = (FrameworkElement)XamlReader.Parse(readLayout("StorageConfirmation.xaml"));
        var workspaces = new Dictionary<ModuleId, FrameworkElement> { [ModuleId.StorageCleanup] = workspace };
        var shell = new DesktopShell(window, workspaces, ModuleId.StorageCleanup, comingSoon);
        _ = new StorageWorkspace(window, shell, workspace, confirmation, initialFolder, initialException);
        return window;
    }

    private static string ReadLayout(string name)
    {
        using var resource = typeof(Program).Assembly.GetManifestResourceStream($"DaBeasto.Storage.Desktop.{name}")
            ?? throw new InvalidOperationException($"Cannot find the embedded layout {name}.");
        using var reader = new StreamReader(resource);
        return reader.ReadToEnd();
    }
}
