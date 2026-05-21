using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<AquantaWeb.Services.EntropyAnalyzerService>();
builder.Services.AddSingleton<AquantaWeb.Services.WaterConsumptionGeneratorService>();
builder.Services.AddSingleton<AquantaWeb.Services.AnomalyDetectionService>();
builder.Services.AddHostedService<AquantaWeb.Services.AnalyticsDataHostedService>();
builder.Services.AddHttpClient<AquantaWeb.Services.OpenRouterChatService>();
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "keys")))
    .SetApplicationName("AquantaWeb");

// Firebase Admin SDK initialization
var path = Path.Combine(builder.Environment.ContentRootPath, "aquanta-88a8b-firebase-adminsdk-fbsvc-e810fb282d.json");
Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", path);
FirebaseAdmin.FirebaseApp.Create(new FirebaseAdmin.AppOptions()
{
    Credential = Google.Apis.Auth.OAuth2.GoogleCredential.GetApplicationDefault()
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
