using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace OrderScheduler.Web.Pages;

public sealed class IndexModel(DemoScheduler scheduler) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Dataset { get; set; } = "dynamic";
    [BindProperty(SupportsGet = true)] public string Strategy { get; set; } = "priority";
    [BindProperty(SupportsGet = true)] public string Method { get; set; } = "heap";
    public DemoRun Run { get; private set; } = null!;
    public string? Error { get; private set; }
    public void OnGet()
    {
        try { Run = scheduler.Run(Dataset, Strategy, Method); }
        catch (ArgumentException ex)
        {
            Error = ex.Message;
            Response.StatusCode = 400;
            ModelState.Clear();
            Dataset = "dynamic"; Strategy = "priority"; Method = "heap";
            Run = scheduler.Run(Dataset, Strategy, Method);
        }
    }
}
