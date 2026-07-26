using CanDoItAll.Components.BaseLib;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Components;

public partial class MainLayout
{
    private const string MenuId = "semantic-completion-sandbox-navigation";
    private const string ClassifierRoute = "/";
    private const string BenchmarkRoute = "/benchmark";
    private const string ClassifierItemId = "classifier";
    private const string BenchmarkItemId = "benchmark";

    private static readonly IReadOnlyList<ISideMenuItem> NavigationItems =
    [
        new SideMenuItemDefinition
        {
            Id = ClassifierItemId,
            Text = "Classifier",
            Description = "Classify agent output and inspect the semantic decision.",
            Icon = "psychology",
            Payload = ClassifierRoute,
            OverflowBehavior = SideMenuOverflowBehavior.PreferVisible,
        },
        new SideMenuItemDefinition
        {
            Id = BenchmarkItemId,
            Text = "Benchmark",
            Description = "Run the prepared quality and hard-negative gate.",
            Icon = "fact_check",
            Payload = BenchmarkRoute,
            OverflowBehavior = SideMenuOverflowBehavior.PreferVisible,
        },
    ];

    private static readonly IReadOnlyDictionary<string, string> ItemIdsByRoute =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [ClassifierRoute] = ClassifierItemId,
            [BenchmarkRoute] = BenchmarkItemId,
        };

    private bool menuExpanded = true;
    private bool disposed;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private SideMenuService SideMenus { get; set; } = null!;

    protected override void OnInitialized()
    {
        Navigation.LocationChanged += HandleLocationChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await SynchronizeSelectionAsync();
        }
    }

    private Task NavigateAsync(SideMenuSelection selection)
    {
        if (selection.Item.Payload is string route
            && !string.Equals(GetCurrentRoute(), route, StringComparison.OrdinalIgnoreCase))
        {
            Navigation.NavigateTo(route);
        }

        return Task.CompletedTask;
    }

    private async Task SynchronizeSelectionAsync()
    {
        if (ItemIdsByRoute.TryGetValue(GetCurrentRoute(), out var itemId))
        {
            await SideMenus.SelectAsync(MenuId, itemId);
        }
    }

    private string GetCurrentRoute()
    {
        var relativePath = Navigation.ToBaseRelativePath(Navigation.Uri);
        var separatorIndex = relativePath.IndexOfAny(['?', '#']);
        if (separatorIndex >= 0)
        {
            relativePath = relativePath[..separatorIndex];
        }

        relativePath = relativePath.Trim('/');
        return relativePath.Length == 0 ? ClassifierRoute : $"/{relativePath}";
    }

    private async void HandleLocationChanged(object? sender, LocationChangedEventArgs args)
    {
        if (disposed)
        {
            return;
        }

        try
        {
            await InvokeAsync(SynchronizeSelectionAsync);
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        disposed = true;
        Navigation.LocationChanged -= HandleLocationChanged;
        return ValueTask.CompletedTask;
    }
}
