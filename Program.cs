using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TradeVerse.AI;
using TradeVerse.Authorization;
using TradeVerse.Data;
using TradeVerse.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// ==================================================
// ===          *** ?? ????? ??????? ??? ***         ===
// ==================================================

// ?? ??? ????? ?????? ?? ???
// builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true).AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ??? ?? ????? ?????? ??????? ???? ??? ?? ???? ?????? ??????
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI();

builder.Services.AddControllersWithViews();

// ????? ????? ???????? ??????
builder.Services.AddScoped<IAuthorizationHandler, ApprovedShipperHandler>();

// ????? ?????? ????????
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("IsAdmin", policy => policy.RequireClaim("UserType", "Admin"));
    options.AddPolicy("IsShipper", policy => policy.RequireClaim("UserType", "Shipper"));
    options.AddPolicy("IsExporter", policy => policy.RequireClaim("UserType", "Exporter"));
    options.AddPolicy("IsImporter", policy => policy.RequireClaim("UserType", "Importer"));

    // ??????? ??????? ?????? ??????? ????
    options.AddPolicy("IsApprovedShipper", policy =>
        policy.AddRequirements(new ApprovedShipperRequirement()));
});

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddSingleton<RecommendationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        await DbInitializer.Initialize(services);
        logger.LogInformation("Database seeding completed successfully.");

        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        if (dbContext.Products.Any())
        {
            var recommendationService = services.GetRequiredService<RecommendationService>();
            recommendationService.TrainModel();
            logger.LogInformation("Recommendation model training completed successfully.");
        }
        else
        {
            logger.LogInformation("Skipping recommendation model training as there are no products.");
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred during the seeding or model training process.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();
