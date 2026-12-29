using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.Models;
using HelpDesk.Api.Models.Enums;
using HelpDesk.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Tests.Helpers;

internal static class TestData
{
    public static HelpDeskDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<HelpDeskDbContext>()
            .UseInMemoryDatabase($"helpdesk-tests-{Guid.NewGuid()}")
            .Options;

        return new HelpDeskDbContext(options);
    }

    public static async Task<(User Owner, User Other, User Admin)> SeedUsersAsync(HelpDeskDbContext db)
    {
        var hasher = new PasswordHasher();
        var owner = new User
        {
            Id = Guid.NewGuid(), Name = "Owner", Email = "owner@test.com",
            PasswordHash = hasher.Hash("password123"), Role = UserRole.User
        };
        var other = new User
        {
            Id = Guid.NewGuid(), Name = "Other", Email = "other@test.com",
            PasswordHash = hasher.Hash("password123"), Role = UserRole.User
        };
        var admin = new User
        {
            Id = Guid.NewGuid(), Name = "Admin", Email = "admin@test.com",
            PasswordHash = hasher.Hash("password123"), Role = UserRole.Admin
        };

        db.Users.AddRange(owner, other, admin);
        await db.SaveChangesAsync();
        return (owner, other, admin);
    }

    public static UserContext Context(User user) => new(user.Id, user.Role);
}
