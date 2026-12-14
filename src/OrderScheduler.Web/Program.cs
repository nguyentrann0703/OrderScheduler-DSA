using OrderScheduler.Web;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<DemoScheduler>();
var app = builder.Build();
app.UseStaticFiles();
app.MapRazorPages();
app.MapGet("/api/schedule", (string? dataset, string? strategy, string? method, DemoScheduler scheduler) =>
{
    try { return Results.Ok(scheduler.Run(dataset ?? "dynamic", strategy ?? "priority", method ?? "heap")); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});
app.Run();
