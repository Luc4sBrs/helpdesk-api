using HelpDesk.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HelpDesk.Api.Tests.Helpers;

internal class TestApiFactory : WebApplicationFactory<Program>
{
    public string DatabaseName { get; } = $"helpdesk-it-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<HelpDeskDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<HelpDeskDbContext>();

            services.AddDbContext<HelpDeskDbContext>(options =>
                options.UseInMemoryDatabase(DatabaseName));
        });
    }
}
