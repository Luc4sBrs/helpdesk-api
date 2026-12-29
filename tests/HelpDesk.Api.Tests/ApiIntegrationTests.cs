using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs.Auth;
using HelpDesk.Api.DTOs.Comments;
using HelpDesk.Api.DTOs.Tickets;
using HelpDesk.Api.DTOs.Users;
using HelpDesk.Api.Models.Enums;
using HelpDesk.Api.Tests.Helpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HelpDesk.Api.Tests;

public class ApiIntegrationTests
{
    [Fact]
    public async Task SemToken_Retorna401EmFormatoProblemDetails()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/tickets");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(401, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task PayloadInvalido_Retorna400ProblemDetails()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();
        var token = await RegisterAndLoginAsync(factory, client, "valid@test.com");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.PostAsJsonAsync("/api/tickets", new TicketCreateRequest
        {
            Title = "   ", Description = "Desc", Priority = TicketPriority.Low
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UsuarioComum_NaoAcessaEndpointAdmin_Retorna403()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();
        var token = await RegisterAndLoginAsync(factory, client, "common@test.com");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(403, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task FluxoCompleto_CriarChamadoComentarEncerrarEBloquearNovoComentario()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();
        var token = await RegisterAndLoginAsync(factory, client, "fluxo@test.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var ticketResponse = await client.PostAsJsonAsync("/api/tickets", new TicketCreateRequest
        {
            Title = "Sem internet", Description = "Wi-Fi caiu", Priority = TicketPriority.High
        });
        Assert.Equal(HttpStatusCode.Created, ticketResponse.StatusCode);
        var ticket = await ticketResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(ticket);
        Assert.True(ticket!.IsHighPriority);

        var commentResponse = await client.PostAsJsonAsync($"/api/tickets/{ticket.Id}/comments",
            new CommentCreateRequest { Content = "Reiniciando o roteador" });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<CommentResponse>();
        Assert.NotNull(comment);
        Assert.Equal("Reiniciando o roteador", comment!.Content);

        // Promove a conta para Admin e obtém novo token
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HelpDeskDbContext>();
            var user = await db.Users.FindAsync(comment.UserId);
            user!.Role = UserRole.Admin;
            await db.SaveChangesAsync();
        }
        var adminToken = await LoginAsync(client, "fluxo@test.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var closeResponse = await client.PatchAsJsonAsync($"/api/tickets/{ticket.Id}/status",
            new TicketStatusUpdateRequest { Status = TicketStatus.Closed });
        Assert.Equal(HttpStatusCode.OK, closeResponse.StatusCode);

        var blocked = await client.PostAsJsonAsync($"/api/tickets/{ticket.Id}/comments",
            new CommentCreateRequest { Content = "Tarde demais" });
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        using var doc = JsonDocument.Parse(await blocked.Content.ReadAsStringAsync());
        Assert.Contains("encerrados", doc.RootElement.GetProperty("detail").GetString());
    }

    private static async Task<string> RegisterAndLoginAsync(WebApplicationFactory<Program> factory, HttpClient client, string email)
    {
        var register = await client.PostAsJsonAsync("/api/auth/register", new UserRegisterRequest
        {
            Name = "Usuário Teste", Email = email, Password = "senha123"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return await LoginAsync(client, email);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new UserLoginRequest
        {
            Email = email, Password = "senha123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var response = await login.Content.ReadFromJsonAsync<LoginResponse>();
        return response!.AccessToken;
    }
}
