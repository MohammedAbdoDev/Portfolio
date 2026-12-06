
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Portfolio.Infrastructure.Identity;

public static class IdentitySeeder
{
    public const string AdminRole = "Admin";

    public static async Task SeedAdminAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var email = configuration["AdminSeed:Email"]?.Trim();
        var password = configuration["AdminSeed:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "AdminSeed:Email and AdminSeed:Password must be configured.");
        }

        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        // Create Admin role if it doesn't exist.
        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole<Guid>(AdminRole));

            EnsureSucceeded(roleResult);
        }

        // Find existing admin.
        var admin = await userManager.FindByEmailAsync(email);

        // Create the account only if it doesn't exist.
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var userResult = await userManager.CreateAsync(
                admin,
                password);

            EnsureSucceeded(userResult);
        }

        // Ensure the account has the Admin role.
        if (!await userManager.IsInRoleAsync(admin, AdminRole))
        {
            var result = await userManager.AddToRoleAsync(
                admin,
                AdminRole);

            EnsureSucceeded(result);
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join(
            "; ",
            result.Errors.Select(error =>
                $"{error.Code}: {error.Description}"));

        throw new InvalidOperationException(
            $"Identity seeding failed: {errors}");
    }
}
