using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Helpers;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/People");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Index";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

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

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Program");

    try
    {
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

        var adminUser = builder.Configuration["Admin:Username"];
        var adminPass = builder.Configuration["Admin:Password"];

        // Ensure stored emails/usernames are normalized (lower-case) so login comparisons match the DB.
        try
        {
            logger.LogInformation("Normalizing existing usernames and people emails to lower-case (development only)...");
            await db.Database.ExecuteSqlRawAsync("UPDATE [Users] SET [Username] = LOWER([Username]) WHERE [Username] IS NOT NULL AND [Username] <> LOWER([Username])");
            await db.Database.ExecuteSqlRawAsync("UPDATE [People] SET [Email] = LOWER([Email]) WHERE [Email] IS NOT NULL AND [Email] <> LOWER([Email])");
            logger.LogInformation("Normalization complete.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to normalize usernames/emails. Proceeding without normalization.");
        }

        if (!string.IsNullOrWhiteSpace(adminUser) && !string.IsNullOrWhiteSpace(adminPass))
        {
            PasswordHelper.CreatePasswordHash(adminPass, out var hash, out var salt);

            var existing = await db.Users.FirstOrDefaultAsync(u => u.Username == adminUser);
            if (existing == null)
            {
                db.Users.Add(new User
                {
                    Username = adminUser,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    Role = "Admin"
                });
                await db.SaveChangesAsync();
                logger.LogInformation("Seeded initial admin user '{UserName}'.", adminUser);
            }
            else
            {
                existing.PasswordHash = hash;
                existing.PasswordSalt = salt;
                existing.Role = "Admin";
                await db.SaveChangesAsync();
                logger.LogInformation("Updated password for admin user '{UserName}'.", adminUser);
            }
        }
        else
        {
            logger.LogInformation("No admin credentials found in configuration; leaving database-managed users unchanged.");
        }

        // Controlled reset: only run if explicitly enabled in configuration.
        var resetDefaultPasswords = builder.Configuration.GetValue<bool>("Development:ResetDefaultPasswords", false);
        if (resetDefaultPasswords)
        {
            // --- Reset specified users' passwords to default '123' (development convenience) ---
            var defaultPassword = "123";
            PasswordHelper.CreatePasswordHash(defaultPassword, out var defHash, out var defSalt);

            var usernamesToReset = new[]
            {
                "joshuacajimatvigilia@gmail.com",
                "vigilia@gmail.com",
                "d@gmail.com",
                "j@gmail.com",
                "g@mail.com"
            };

            var users = await db.Users.Where(u => usernamesToReset.Contains(u.Username)).ToListAsync();
            foreach (var u in users)
            {
                u.PasswordHash = defHash;
                u.PasswordSalt = defSalt;
                if (string.IsNullOrWhiteSpace(u.Role)) u.Role = "User";
            }

            var peopleEmails = await db.People
                .Where(p => !string.IsNullOrEmpty(p.Email))
                .Select(p => p.Email!.Trim())
                .ToListAsync();

            var existingUsernames = await db.Users.Select(u => u.Username).ToListAsync();
            var toCreate = peopleEmails.Except(existingUsernames, StringComparer.OrdinalIgnoreCase).ToList();

            foreach (var email in toCreate)
            {
                var newUser = new User
                {
                    Username = email,
                    PasswordHash = defHash,
                    PasswordSalt = defSalt,
                    Role = "User"
                };
                db.Users.Add(newUser);
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Reset default passwords for {Count} users and created {NewCount} missing users.", users.Count, toCreate.Count);
        }
        else
        {
            logger.LogInformation("Skipping development default password reset (Development:ResetDefaultPasswords=false).");
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while creating/migrating or seeding the database.");
        throw;
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
    context.Response.Headers["Pragma"] = "no-cache";
    context.Response.Headers["Expires"] = "0";

    await next();
});

app.MapRazorPages();

await app.RunAsync();