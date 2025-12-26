using StudyHub.Web.Components;
using StudyHub.Services;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<FileRepository>();

builder.Services.AddScoped<TimerService>();
builder.Services.AddScoped(sp => new LibraryService(sp.GetRequiredService<FileRepository>(), "library.json"));
builder.Services.AddScoped(sp => new SessionService(sp.GetRequiredService<LibraryService>(), sp.GetRequiredService<FileRepository>(), "session.json"));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
