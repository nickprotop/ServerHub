// Copyright (c) Nikolaos Protopapas. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using ServerHub.Models;
using SharpConsoleUI.Controls;

namespace ServerHub.Services;

/// <summary>
/// Gathers what the command palette lists: the dashboard's commands, the widgets to jump to, and the widgets' actions
/// </summary>
public class CommandPaletteService
{
    private const int NavigationPriority = 50;
    private const int ActionPriority = 40;

    private readonly List<PaletteItem> _systemCommands = new();
    private readonly Action<string> _focusWidget;
    private readonly Action<string, WidgetAction> _runAction;

    /// <param name="focusWidget">Focuses a widget by its id</param>
    /// <param name="runAction">Runs an action of a widget, by the widget's id</param>
    public CommandPaletteService(Action<string> focusWidget, Action<string, WidgetAction> runAction)
    {
        _focusWidget = focusWidget;
        _runAction = runAction;
    }

    /// <summary>
    /// Register a command of the dashboard
    /// </summary>
    public void RegisterSystemCommand(PaletteItem command) => _systemCommands.Add(command);

    /// <summary>
    /// Get all commands there are now
    /// </summary>
    public IEnumerable<PaletteItem> GetAllCommands(IReadOnlyDictionary<string, WidgetData> widgetData)
    {
        var widgets = widgetData
            .Where(entry => entry.Value != null)
            .Select(entry => (Id: entry.Key, Data: entry.Value, Title: string.IsNullOrEmpty(entry.Value.Title) ? entry.Key : entry.Value.Title))
            .ToList();

        return _systemCommands
            .Concat(widgets.Select(w => JumpTo(w.Id, w.Title)))
            .Concat(widgets.SelectMany(w => (w.Data.Actions ?? new())
                .Where(action => action != null)
                .Select(action => ForAction(w.Id, w.Title, action))))
            .ToList();
    }

    private PaletteItem JumpTo(string widgetId, string title) => new($"Jump to {title}", () => _focusWidget(widgetId))
    {
        Id = $"nav-{widgetId}",
        Category = "Widget",
        Icon = "→",
        Priority = NavigationPriority
    };

    private PaletteItem ForAction(string widgetId, string title, WidgetAction action)
    {
        var label = string.IsNullOrEmpty(action.Label) ? "Unknown" : action.Label;
        var flags = new List<string>();
        if (action.RequiresSudo) flags.Add("sudo");
        if (action.IsDanger) flags.Add("may be destructive");

        return new PaletteItem($"{title} › {label}", () => _runAction(widgetId, action))
        {
            Id = $"action-{widgetId}-{label}",
            Category = "Action",
            Icon = action.IsDanger ? "⚠" : "»",
            Description = flags.Count > 0 ? string.Join(", ", flags) : null,
            Keywords = action.Command,
            Priority = ActionPriority
        };
    }
}
