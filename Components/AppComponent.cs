using Microsoft.AspNetCore.Components;

namespace ArmaFit.Web.Components;

/// <summary>Base for components that call the API: shows its errors and blocks double submits.</summary>
public abstract class AppComponent : ComponentBase
{
    [Inject] protected Api Api { get; set; } = default!;

    protected string? Error;
    protected bool Busy;

    protected async Task<bool> Run(Func<Task> action)
    {
        Error = null;
        Busy = true;
        try { await action(); return true; }
        catch (ApiException e) { Error = e.Message; return false; }
        finally { Busy = false; }
    }
}
