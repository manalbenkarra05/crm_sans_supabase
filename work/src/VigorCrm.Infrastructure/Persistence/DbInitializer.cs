using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using VigorCrm.Domain.Entities;
using System;
using Microsoft.Extensions.Logging;
using BCrypt.Net;

namespace VigorCrm.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitializeAsync(CrmDbContext db)
    {
        try
        {
            await db.Database.MigrateAsync();
            await SeedDataAsync(db);
        }
        catch (Exception ex)
        {
            var loggerFactory = db.GetService<ILoggerFactory>();
            var logger = loggerFactory?.CreateLogger("DbInitializer");
            logger?.LogError(ex, "Database initialization failed. Continuing startup...");
        }
    }

    private static async Task SeedDataAsync(CrmDbContext db)
    {
        // ---- Seed Roles (admin, user, external) ----
        var roleNames = new[] { "admin", "user", "external" };
        var existingRoles = await db.AppRoles
            .AsNoTracking()
            .Where(r => roleNames.Contains(r.Name))
            .Select(r => r.Name)
            .ToListAsync();

        foreach (var rn in roleNames.Except(existingRoles, StringComparer.OrdinalIgnoreCase))
        {
            db.AppRoles.Add(new AppRole { Name = rn });
        }

        await db.SaveChangesAsync(); // Save roles first so we can reference them

        // ---- Seed Admin User ----
        var adminEmail = "admin@vigorcrm.test";
        var adminExists = await db.AppUsers.AnyAsync(u => u.Email == adminEmail);
        
        if (!adminExists)
        {
            var adminRole = await db.AppRoles.SingleAsync(r => r.Name == "admin");
            var adminUser = new AppUser
            {
                Email = adminEmail,
                FirstName = "Alice",
                LastName = "Admin",
                Phone = "+213123456789",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"), // Hash with BCrypt
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            db.AppUsers.Add(adminUser);
            await db.SaveChangesAsync(); // Save user to get the ID
            
            db.UserRoles.Add(new UserRole
            {
                User = adminUser,
                Role = adminRole
            });
        }
        else
        {
            // Update existing admin user's password hash if it's incorrect
            var adminUser = await db.AppUsers
                .Include(u => u.UserRoles)
                .SingleAsync(u => u.Email == adminEmail);
            
            // Verify if the current hash works, if not, update it
            try
            {
                if (string.IsNullOrWhiteSpace(adminUser.PasswordHash) || 
                    !BCrypt.Net.BCrypt.Verify("Admin123!", adminUser.PasswordHash.Trim()))
                {
                    adminUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!");
                    adminUser.UpdatedAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                }
            }
            catch
            {
                // If verification fails (invalid hash format), update it
                adminUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!");
                adminUser.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
        }

        // ---- Seed Test User ----
        var testEmail = "test@vigorcrm.test";
        var testExists = await db.AppUsers.AnyAsync(u => u.Email == testEmail);
        
        if (!testExists)
        {
            var userRole = await db.AppRoles.SingleAsync(r => r.Name == "user");
            var testUser = new AppUser
            {
                Email = testEmail,
                FirstName = "Karim",
                LastName = "Testeur",
                Phone = "+213555666777",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"), // Same password for testing
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            db.AppUsers.Add(testUser);
            await db.SaveChangesAsync(); // Save user to get the ID
            
            db.UserRoles.Add(new UserRole
            {
                User = testUser,
                Role = userRole
            });
        }

        // ---- Seed Interaction Types ----
        var typesToSeed = new (string Code, string Label)[]
        {
            ("call",    "Appel téléphonique"),
            ("email",   "Email"),
            ("meeting", "Réunion"),
            ("note",    "Note interne")
        };

        var existingTypes = await db.InteractionTypes
            .AsNoTracking()
            .Select(t => t.Code)
            .ToListAsync();

        foreach (var t in typesToSeed)
        {
            if (!existingTypes.Contains(t.Code))
            {
                db.InteractionTypes.Add(new InteractionType
                {
                    Code  = t.Code,
                    Label = t.Label
                });
            }
        }

        // ---- Seed Produits de base ----
        var productsToSeed = new (string Sku, string Name, decimal Price, string Currency)[]
        {
            ("SKU-001", "Abonnement Standard", 5000m,  "DZD"),
            ("SKU-002", "Abonnement Pro",     12000m,  "DZD")
        };

        var existingSkus = await db.Products
            .AsNoTracking()
            .Select(p => p.Sku)
            .ToListAsync();

        foreach (var p in productsToSeed)
        {
            if (!existingSkus.Contains(p.Sku))
            {
                db.Products.Add(new Product
                {
                    Sku       = p.Sku,
                    Name      = p.Name,
                    UnitPrice = p.Price,
                    Currency  = p.Currency,
                    IsActive  = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
