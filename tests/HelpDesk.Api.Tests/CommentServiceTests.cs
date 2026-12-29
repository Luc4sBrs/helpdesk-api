using HelpDesk.Api.DTOs.Comments;
using HelpDesk.Api.DTOs.Tickets;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Models.Enums;
using HelpDesk.Api.Services;
using HelpDesk.Api.Tests.Helpers;
using Xunit;

namespace HelpDesk.Api.Tests;

public class CommentServiceTests
{
    private static (CommentService Service, TicketService Tickets) CreateServices(
        HelpDesk.Api.Data.HelpDeskDbContext db)
    {
        var guard = new UserStatusGuard(db);
        return (new CommentService(db, guard), new TicketService(db, guard));
    }

    [Fact]
    public async Task Create_RegistraAutorDataEListaOrdenada()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, admin) = await TestData.SeedUsersAsync(db);
        var (comments, tickets) = CreateServices(db);

        var ticket = await tickets.CreateAsync(new TicketCreateRequest
        {
            Title = "Impressora", Description = "Não imprime", Priority = TicketPriority.Medium
        }, TestData.Context(owner));

        var c1 = await comments.CreateAsync(ticket.Id,
            new CommentCreateRequest { Content = "Primeiro" }, TestData.Context(owner));
        var c2 = await comments.CreateAsync(ticket.Id,
            new CommentCreateRequest { Content = "Segundo" }, TestData.Context(admin));

        Assert.Equal(owner.Id, c1.UserId);
        Assert.Equal("Owner", c1.UserName);
        Assert.True(c1.CreatedAt <= c2.CreatedAt);

        var list = await comments.GetByTicketAsync(ticket.Id, TestData.Context(owner));
        Assert.Equal(2, list.Count);
        Assert.Equal("Primeiro", list[0].Content);
        Assert.Equal(UserRole.Admin, list[1].UserRole);
    }

    [Fact]
    public async Task Create_ConteudoVazio_LancaValidation()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, _) = await TestData.SeedUsersAsync(db);
        var (comments, tickets) = CreateServices(db);

        var ticket = await tickets.CreateAsync(new TicketCreateRequest
        {
            Title = "T", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));

        await Assert.ThrowsAsync<ValidationException>(() => comments.CreateAsync(ticket.Id,
            new CommentCreateRequest { Content = "   " }, TestData.Context(owner)));
    }

    [Fact]
    public async Task ChamadoEncerrado_NaoAceitaComentario()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, admin) = await TestData.SeedUsersAsync(db);
        var (comments, tickets) = CreateServices(db);

        var ticket = await tickets.CreateAsync(new TicketCreateRequest
        {
            Title = "T", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));

        await comments.CreateAsync(ticket.Id, new CommentCreateRequest { Content = "Antes" }, TestData.Context(owner));
        await tickets.UpdateStatusAsync(ticket.Id, new TicketStatusUpdateRequest { Status = TicketStatus.Closed },
            TestData.Context(admin));

        await Assert.ThrowsAsync<ConflictException>(() => comments.CreateAsync(ticket.Id,
            new CommentCreateRequest { Content = "Depois" }, TestData.Context(owner)));
        Assert.Single(await comments.GetByTicketAsync(ticket.Id, TestData.Context(admin)));
    }

    [Fact]
    public async Task UsuarioComumNaoComentaNemListaChamadoDeOutro()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, _) = await TestData.SeedUsersAsync(db);
        var (comments, tickets) = CreateServices(db);

        var ticket = await tickets.CreateAsync(new TicketCreateRequest
        {
            Title = "T", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));

        await Assert.ThrowsAsync<ForbiddenException>(() => comments.GetByTicketAsync(ticket.Id, TestData.Context(other)));
        await Assert.ThrowsAsync<ForbiddenException>(() => comments.CreateAsync(ticket.Id,
            new CommentCreateRequest { Content = "Invasão" }, TestData.Context(other)));
    }

    [Fact]
    public async Task ChamadoInexistente_LancaNotFound()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, _) = await TestData.SeedUsersAsync(db);
        var (comments, _) = CreateServices(db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            comments.GetByTicketAsync(Guid.NewGuid(), TestData.Context(owner)));
    }
}
