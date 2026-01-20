using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Helpers;
using Microsoft.AspNetCore.Authentication.Cookies; // added

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    // Require authentication for all pages under /People
    options.Conventions.AuthorizeFolder("/People");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Index"; // redirect to index/login when not authenticated
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Register EF Core DbContext using connection string from appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions => sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null))
);

var app = builder.Build();

// Database initialization (development only)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Program");

    try
    {
        // If there are pending EF migrations, apply them.
        // If there are no migrations configured, fall back to EnsureCreated()
        var pending = await db.Database.GetPendingMigrationsAsync();
        if (pending != null && pending.Any())
        {
            logger.LogInformation("Applying {Count} pending migrations...", pending.Count());
            await db.Database.MigrateAsync();
            logger.LogInformation("Migrations applied.");
        }
        else
        {
            logger.LogInformation("No pending migrations. Ensuring database is created.");
            await db.Database.EnsureCreatedAsync();
            logger.LogInformation("Database ensured/created.");
        }

        // Read admin credentials from configuration (if provided)
        var adminUser = builder.Configuration["Admin:Username"];
        var adminPass = builder.Configuration["Admin:Password"];

        if (!string.IsNullOrWhiteSpace(adminUser) && !string.IsNullOrWhiteSpace(adminPass))
        {
            // Create hash/salt from configured password
            PasswordHelper.CreatePasswordHash(adminPass, out var hash, out var salt);

            // Find existing user; if missing, create; otherwise update password to configured value
            var existing = await db.Users.FirstOrDefaultAsync(u => u.Username == adminUser);
            if (existing == null)
            {
                db.Users.Add(new User
                {
                    Username = adminUser,
                    PasswordHash = hash,
                    PasswordSalt = salt
                });
                await db.SaveChangesAsync();
                logger.LogInformation("Seeded initial admin user '{UserName}'.", adminUser);
            }
            else
            {
                existing.PasswordHash = hash;
                existing.PasswordSalt = salt;
                await db.SaveChangesAsync();
                logger.LogInformation("Updated password for admin user '{UserName}'.", adminUser);
            }
        }
        else
        {
            logger.LogInformation("No admin credentials found in configuration; leaving database-managed users unchanged.");
        }
    }
    catch (Exception ex)
    {
        // Surface useful diagnostic information and continue startup (you may want to fail instead)
        logger.LogError(ex, "An error occurred while creating/migrating or seeding the database.");
        throw;
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication & Authorization middleware
app.UseAuthentication();
app.UseAuthorization();

// Prevent caching of authenticated / protected pages to avoid browser back-button showing sensitive pages after logout.
// This middleware sets no-store headers for responses to requests under /People or when user is authenticated.
app.Use(async (context, next) =>
{
    // Ensure we set headers before the response body is sent where possible
    context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
    context.Response.Headers["Pragma"] = "no-cache";
    context.Response.Headers["Expires"] = "0";

    await next();
});

app.MapRazorPages();

await app.RunAsync();