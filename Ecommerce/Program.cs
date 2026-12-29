using System.Globalization;
using Ecommerce.Data;
using Ecommerce.Patterns.Devise;
using Ecommerce.Patterns.Promotion;
using Ecommerce.Repositories;
using Ecommerce.Services;
using Microsoft.EntityFrameworkCore;

// Même format des nombres (point décimal) sur toutes les machines
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Active les Razor Pages (le dossier Pages)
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
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProduitService, ProduitService>();
builder.Services.AddScoped<ICartService, CartService>();

// Notifications : "Console" par défaut (simulation), "Twilio" (SMS) ou "Gmail" (e-mail)
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection(NotificationOptions.Section));
switch (builder.Configuration[$"{NotificationOptions.Section}:Fournisseur"])
{
    case "Twilio":
        builder.Services.AddHttpClient<INotificationService, TwilioSmsService>(c => c.Timeout = TimeSpan.FromSeconds(5));
        break;
    case "Gmail":
        builder.Services.AddScoped<INotificationService, GmailSmtpService>();
        break;
    default:
        builder.Services.AddScoped<INotificationService, NotificationConsoleService>();
        break;
}

builder.Services.AddSingleton<DeviseFactory>();
builder.Services.AddSingleton<PromotionFactory>();

var app = builder.Build();

// Pipeline HTTP : chaque requête traverse ces étapes dans l'ordre ci-dessous.
// En production : page d'erreur générique et HSTS (HTTPS obligatoire).
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Redirige http:// vers https://
app.UseHttpsRedirection();
// Associe l'adresse demandée à une page
app.UseRouting();
// Lit le cookie de session : doit venir AVANT les pages qui utilisent la session
app.UseSession();
app.UseAuthorization();
app.MapStaticAssets();
// Déclare les pages comme destinations des requêtes
app.MapRazorPages().WithStaticAssets();

app.Run();
