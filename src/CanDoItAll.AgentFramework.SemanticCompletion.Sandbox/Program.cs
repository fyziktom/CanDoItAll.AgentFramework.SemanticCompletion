using CanDoItAll.AgentFramework.SemanticCompletion.Sandbox;
using CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Components;
using CanDoItAll.AgentFramework.SemanticCompletion.Sandbox.Services;
using CanDoItAll.Components.BaseLib;

if (args.Length > 0 && SemanticCompletionSandboxCli.IsCliCommand(args[0]))
{
    return await SemanticCompletionSandboxCli.RunAsync(args);
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddCanDoItAllBaseLib();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<SemanticCompletionSandboxService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
return 0;

public partial class Program;
