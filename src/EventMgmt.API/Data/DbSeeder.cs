using EventMgmt.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.API.Data
{
    public static class DbSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<AppDbContext>();

            string[] roles = { "SuperAdmin", "EventOrganiser", "Participant" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var adminEmail = "admin@xyzevents.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "XYZ Super Admin",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "SuperAdmin");
                }
            }

            if (!await context.Events.AnyAsync())
            {
                context.Events.AddRange(
                    new Event
                    {
                        Title = "Cloud & Azure DevOps Summit 2026",
                        Description = "Hands-on workshop covering Azure App Service, CI/CD pipelines, and cloud security.",
                        Category = "Workshop",
                        Venue = "Main Auditorium, Block A",
                        StartDate = DateTime.UtcNow.AddDays(5),
                        EndDate = DateTime.UtcNow.AddDays(5).AddHours(4),
                        TotalCapacity = 50,
                        AvailableSeats = 50,
                        Status = EventStatus.Published,
                        OrganiserId = adminUser.Id
                    },
                    new Event
                    {
                        Title = "Enterprise AI & .NET 10 Hackathon",
                        Description = "24-hour full-stack coding sprint building scalable enterprise solutions.",
                        Category = "Hackathon",
                        Venue = "Innovation Lab & MS Teams Live",
                        StartDate = DateTime.UtcNow.AddDays(10),
                        EndDate = DateTime.UtcNow.AddDays(11),
                        TotalCapacity = 2,
                        AvailableSeats = 2,
                        Status = EventStatus.Published,
                        OrganiserId = adminUser.Id
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
