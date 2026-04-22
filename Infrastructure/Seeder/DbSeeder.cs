using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Application.Common;
using Domain.Entities;
using Infrastructure.Data;

namespace Infrastructure.Seeder;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Роллҳоро эҷод кунед
            string[] roles = { UserRoles.Admin, UserRoles.Instructor, UserRoles.Student };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                    logger.LogInformation("Role '{Role}' created", role);
                }
            }

            // Admin пешфарз
            const string adminEmail = "admin@courses.com";
            if (await userManager.FindByEmailAsync(adminEmail) is null)
            {
                var admin = new ApplicationUser
                {
                    UserName = "admin",
                    Email = adminEmail,
                    FullName = "Platform Admin",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, "Admin@123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, UserRoles.Admin);
                    logger.LogInformation("Default admin user created: {Email}", adminEmail);
                }
                else
                {
                    logger.LogError("Failed to create admin: {Errors}",
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }

            // Категорияҳои намунавӣ
            var db = services.GetRequiredService<AppDbContext>();
            if (!db.Categories.Any())
            {
                var categories = new[]
                {
                    new Category { Id = Guid.NewGuid(), Name = "Барномасозӣ", Description = "Дарсҳо оид ба барномасозӣ" },
                    new Category { Id = Guid.NewGuid(), Name = "Тарроҳӣ", Description = "UI/UX ва Graphic Design" },
                    new Category { Id = Guid.NewGuid(), Name = "Бизнес", Description = "Менеҷмент ва соҳибкорӣ" },
                    new Category { Id = Guid.NewGuid(), Name = "Маркетинг", Description = "Digital Marketing" },
                    new Category { Id = Guid.NewGuid(), Name = "Забонҳо", Description = "Омӯзиши забонҳои хориҷӣ" }
                };

                db.Categories.AddRange(categories);
                await db.SaveChangesAsync();
                logger.LogInformation("{Count} seed categories added", categories.Length);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during database seeding");
            throw;
        }
    }
}
