using System.Globalization;
using Ecommerce.Data;
using Ecommerce.Patterns.Devise;
using Ecommerce.Services;
using Microsoft.EntityFrameworkCore;

// Même format des nombres (point décimal) sur toutes les machines
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// Connexion à SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("EcommerceDb")));

// Cache : Redis si une adresse est configurée, sinon mémoire de l'application
var redis = builder.Configuration.GetConnectionString("Redis");
if (string.IsNullOrWhiteSpace(redis))
{
    builder.Services.AddDistributedMemoryCache();
}
else
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redis;
        options.InstanceName = "Ecommerce:";
    });
}

// Sessions (stockées dans ce cache) : mémorisent le panier et le pays de chaque visiteur
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Injection de dépendances : interface -> classe concrète
// Scoped = une instance par requête ; Singleton = une seule pour toute l'application
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IProduitService, ProduitService>();
builder.Services.AddScoped<IPanierService, PanierService>();

// SMS : "Console" par défaut (simulation) ou "Twilio" (envoi réel), selon la configuration
builder.Services.Configure<SmsOptions>(builder.Configuration.GetSection(SmsOptions.Section));
if (builder.Configuration[$"{SmsOptions.Section}:Fournisseur"] == "Twilio")
{
    builder.Services.AddHttpClient<ISmsService, TwilioSmsService>(c => c.Timeout = TimeSpan.FromSeconds(5));
}
else
{
    builder.Services.AddScoped<ISmsService, SmsConsoleService>();
}
builder.Services.AddSingleton<DeviseFactory>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
