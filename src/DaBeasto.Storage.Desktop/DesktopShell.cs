using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DaBeasto.Storage.Desktop;

internal sealed class DesktopShell
{
    private readonly Grid surface;
    private readonly Grid overlay;
    private readonly ListBox navigation;
    private readonly ContentControl moduleHost;
    private readonly ContentControl modalHost;
    private readonly IReadOnlyDictionary<ModuleId, FrameworkElement> workspaces;
    private readonly FrameworkElement comingSoonView;
    private ModuleDestination? currentDestination;
    private Action? cancelModal;

    internal DesktopShell(Window window, IReadOnlyDictionary<ModuleId, FrameworkElement> workspaces,
        ModuleId startDestination, FrameworkElement comingSoonView)
    {
        this.workspaces = workspaces;
        this.comingSoonView = comingSoonView;
        surface = (Grid)window.FindName("DesktopSurface");
        overlay = (Grid)window.FindName("ModalOverlay");
        navigation = (ListBox)window.FindName("ModuleNavigation");
        moduleHost = (ContentControl)window.FindName("ModuleHost");
        modalHost = (ContentControl)window.FindName("ModalHost");

        navigation.ItemsSource = ModuleCatalog.Destinations;
        navigation.SelectedValuePath = nameof(ModuleDestination.Id);
        navigation.SelectionChanged += (_, _) => Navigate();
        navigation.SelectedValue = startDestination;
        window.PreviewKeyDown += (_, key) =>
        {
            if (key.Key != Key.Escape || cancelModal is null)
                return;
            key.Handled = true;
            cancelModal();
        };
    }

    private void Navigate()
    {
        if (cancelModal is not null || navigation.SelectedItem is not ModuleDestination destination)
        {
            if (currentDestination is not null)
                navigation.SelectedItem = currentDestination;
            return;
        }

        currentDestination = destination;
        if (workspaces.TryGetValue(destination.Id, out var workspace))
        {
            moduleHost.Content = workspace;
            return;
        }

        comingSoonView.DataContext = destination;
        moduleHost.Content = comingSoonView;
    }

    internal void ShowModal(FrameworkElement content, FrameworkElement initialFocus, Action cancel)
    {
        cancelModal = cancel;
        modalHost.Content = content;
        overlay.Visibility = Visibility.Visible;
        surface.IsEnabled = false;
        overlay.UpdateLayout();
        FocusManager.SetFocusedElement(overlay, initialFocus);
        initialFocus.Focus();
    }

    internal void DismissModal(FrameworkElement content)
    {
        if (!ReferenceEquals(modalHost.Content, content))
            return;

        cancelModal = null;
        overlay.Visibility = Visibility.Collapsed;
        FocusManager.SetFocusedElement(overlay, null);
        modalHost.Content = null;
        surface.IsEnabled = true;
    }
}
