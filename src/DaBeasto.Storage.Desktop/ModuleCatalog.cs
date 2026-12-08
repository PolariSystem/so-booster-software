using System;
using System.Collections.Generic;

namespace DaBeasto.Storage.Desktop;

internal enum ModuleId
{
    StorageCleanup,
    WorkMode,
    GameMode,
    AppLibrary,
    CatalogDownloads,
    Network,
    AdvancedTools,
}

internal sealed record ModuleDestination(
    ModuleId Id,
    string Title,
    string? PlannedSprints,
    IReadOnlyList<string> Capabilities)
{
    public string AvailabilityLabel => PlannedSprints is null ? "Available" : "Coming soon";
}

internal static class ModuleCatalog
{
    internal static IReadOnlyList<ModuleDestination> Destinations { get; } = Array.AsReadOnly<ModuleDestination>(
    [
        new(ModuleId.StorageCleanup, "Storage Cleanup", null, []),
        new(ModuleId.WorkMode, "Work Mode", "Sprints 0–1",
        [
            "Review system diagnostics before choosing a work profile.",
            "Preview changes, start a work session, and restore its settings when it ends.",
            "Recover settings after an interrupted session.",
        ]),
        new(ModuleId.GameMode, "Game Mode", "Sprint 2",
        [
            "Set up a profile per game and review which processes the session needs.",
            "Launch through the normal game client and preserve connectivity, audio, and peripherals.",
            "Restore temporary settings when a game session ends or is interrupted.",
        ]),
        new(ModuleId.AppLibrary, "App Library", "Sprints 3–4",
        [
            "Import games and work apps from folders you select and launch them with a profile.",
            "Review local use history and set inactivity thresholds and reminder times.",
            "Review the selected app before starting its uninstall.",
        ]),
        new(ModuleId.CatalogDownloads, "Catalog & Downloads", "Sprints 5–6",
        [
            "Find games and work apps from verified sources and open official purchase or download links.",
            "Queue supported downloads and pause or resume where available.",
            "Send eligible links to daBeasto from a browser extension.",
        ]),
        new(ModuleId.Network, "Network", "Sprints 9–10",
        [
            "Apply an optional per-app firewall during a Work Mode or Game Mode session.",
            "Review and remember app access decisions. Remove temporary rules when the session ends.",
            "Measure competing traffic and evaluate traffic prioritization.",
        ]),
        new(ModuleId.AdvancedTools, "Advanced Tools", "Sprints 7–8",
        [
            "Enable Dev Mode permissions explicitly in Danger Zone.",
            "Review advanced process actions and opt in to selecting storage risk items.",
            "Prepare a bootable recovery USB to restore supported settings changed by daBeasto.",
        ]),
    ]);
}
