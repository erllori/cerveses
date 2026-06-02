using AppCerveses.Web.Components;
using AppCerveses.Shared.Services;
using AppCerveses.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add device-specific services used by the AppCerveses.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

// Serveis compartits (Supabase, auth, repositori)
builder.Services.AddAppCervesesCore();

// Web: escaneig via navegador (BarcodeDetector, best-effort)
builder.Services.AddScoped<IBarcodeScanner, AppCerveses.Web.Services.WebBarcodeScanner>();

// Cau é local via localStorage del navegador
builder.Services.AddScoped<ILocalStore, AppCerveses.Web.Services.WebLocalStore>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(AppCerveses.Shared._Imports).Assembly);

app.Run();
