using HelpDesk.Api.DTOs.Tickets;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Models.Enums;
using HelpDesk.Api.Services;
using HelpDesk.Api.Tests.Helpers;
using Xunit;

namespace HelpDesk.Api.Tests;

public class TicketServiceTests
{
    private static (TicketService Service, HelpDesk.Api.Data.HelpDeskDbContext Db) CreateService(
        HelpDesk.Api.Data.HelpDeskDbContext db)
        => (new TicketService(db, new UserStatusGuard(db)), db);

    [Fact]
    public async Task Create_ValidaCamposObrigatoriosEPrioridade()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, _) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);
        var ctx = TestData.Context(owner);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(
            new TicketCreateRequest { Title = "  ", Description = "desc", Priority = TicketPriority.Low }, ctx));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(
            new TicketCreateRequest { Title = "T", Description = " ", Priority = TicketPriority.Low }, ctx));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(
            new TicketCreateRequest { Title = "T", Description = "D", Priority = (TicketPriority)99 }, ctx));
    }

    [Fact]
    public async Task Create_UsuarioComumSempreCriaParaSi_EAdminPodeEscolherDono()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, admin) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var own = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "T1", Description = "D1", Priority = TicketPriority.Low, UserId = other.Id
        }, TestData.Context(owner));
        Assert.Equal(owner.Id, own.UserId);
        Assert.False(own.IsHighPriority);

        var assigned = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "T2", Description = "D2", Priority = TicketPriority.High, UserId = owner.Id
        }, TestData.Context(admin));
        Assert.Equal(owner.Id, assigned.UserId);
        Assert.True(assigned.IsHighPriority);
    }

    [Fact]
    public async Task GetById_UsuarioComumNaoVêChamadoDeOutro()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, admin) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var ticket = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "Privado", Description = "D", Priority = TicketPriority.Medium
        }, TestData.Context(owner));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(ticket.Id, TestData.Context(other)));
        Assert.Equal(ticket.Id, (await service.GetByIdAsync(ticket.Id, TestData.Context(admin))).Id);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(Guid.NewGuid(), TestData.Context(admin)));
    }

    [Fact]
    public async Task GetAll_FiltraEOrdenaPrioridadeAltaPrimeiro()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, admin) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var low = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "Baixa", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));
        var high = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "Alta", Description = "D", Priority = TicketPriority.High
        }, TestData.Context(owner));
        await service.CreateAsync(new TicketCreateRequest
        {
            Title = "De outro", Description = "D", Priority = TicketPriority.High
        }, TestData.Context(other));

        var ownerTickets = await service.GetAllAsync(new TicketFilterQuery(), TestData.Context(owner));
        Assert.Equal(2, ownerTickets.Count);
        Assert.Equal(high.Id, ownerTickets[0].Id);
        Assert.Equal(low.Id, ownerTickets[1].Id);

        var filtered = await service.GetAllAsync(new TicketFilterQuery
        {
            Priority = TicketPriority.High, HighPriorityOnly = true, UserId = owner.Id
        }, TestData.Context(admin));
        Assert.Single(filtered);
        Assert.Equal(high.Id, filtered[0].Id);

        Assert.Equal(3, (await service.GetAllAsync(new TicketFilterQuery(), TestData.Context(admin))).Count);
    }

    [Fact]
    public async Task Update_EUpdateStatus_RespeitamPermissoes()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, admin) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var ticket = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "Original", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(ticket.Id,
            new TicketUpdateRequest { Title = "Hack", Description = "D", Priority = TicketPriority.High },
            TestData.Context(other)));

        var updated = await service.UpdateAsync(ticket.Id,
            new TicketUpdateRequest { Title = "Ajustado", Description = "D2", Priority = TicketPriority.High },
            TestData.Context(owner));
        Assert.Equal("Ajustado", updated.Title);
        Assert.True(updated.IsHighPriority);

        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateStatusAsync(ticket.Id,
            new TicketStatusUpdateRequest { Status = (TicketStatus)99 }, TestData.Context(admin)));

        var archived = await service.ArchiveAsync(ticket.Id, TestData.Context(admin));
        Assert.Equal(TicketStatus.Closed, archived.Status);
    }

    [Fact]
    public async Task Delete_SomenteAdmin()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, admin) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var ticket = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "Apagar", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(ticket.Id, TestData.Context(owner)));

        await service.DeleteAsync(ticket.Id, TestData.Context(admin));
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(ticket.Id, TestData.Context(admin)));
    }

    [Fact]
    public async Task GetOpenCount_ContaApenasStatusOpen_ERespeitaEscopo()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, other, admin) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var t1 = await service.CreateAsync(new TicketCreateRequest
        {
            Title = "1", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(owner));
        await service.CreateAsync(new TicketCreateRequest
        {
            Title = "2", Description = "D", Priority = TicketPriority.Low
        }, TestData.Context(other));
        await service.UpdateStatusAsync(t1.Id, new TicketStatusUpdateRequest { Status = TicketStatus.InProgress },
            TestData.Context(admin));

        Assert.Equal(0, await service.GetOpenCountAsync(TestData.Context(owner)));
        Assert.Equal(1, await service.GetOpenCountAsync(TestData.Context(admin)));
    }

    [Fact]
    public async Task UsuarioInativo_NaoAcessaChamados()
    {
        await using var db = TestData.CreateDbContext();
        var (owner, _, _) = await TestData.SeedUsersAsync(db);
        var (service, _) = CreateService(db);

        var ctx = TestData.Context(owner);
        owner.IsActive = false;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.GetAllAsync(new TicketFilterQuery(), ctx));
    }
}
