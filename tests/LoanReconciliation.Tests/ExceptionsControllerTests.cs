using LoanReconciliation.Core;
using LoanReconciliation.Api.Data;
using LoanReconciliation.Api.Controllers;
using LoanReconciliation.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace LoanReconciliation.Tests;

public class ExceptionsControllerTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public async Task GetAll_NoStatus_ReturnsAllExceptions()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.GetAll(null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var exceptions = Assert.IsAssignableFrom<IReadOnlyList<ReconciliationException>>(ok.Value);
        Assert.Equal(3, exceptions.Count);
    }

    [Fact]
    public async Task GetAll_Open_ReturnsOnlyOpenExceptions()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.GetAll(ExceptionStatus.Open);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var exceptions = Assert.IsAssignableFrom<IReadOnlyList<ReconciliationException>>(ok.Value);
        Assert.Equal(2, exceptions.Count);

    }

    [Fact]
    public async Task GetAll_Resolved_ReturnsOnlyResolvedException()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.GetAll(ExceptionStatus.Resolved);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var exceptions = Assert.IsAssignableFrom<IReadOnlyList<ReconciliationException>>(ok.Value);
        Assert.Single(exceptions);
    }

    [Fact]
    public async Task GetById_ExistingId_ReturnsException()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.GetById(2);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var exception = Assert.IsAssignableFrom<ReconciliationException>(ok.Value);
        Assert.Equal(-1000, exception.DifferenceCents);
    }
    [Fact]
    public async Task GetById_MissingId_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.GetById(999);
        Assert.IsType<NotFoundResult>(result.Result);

    }

    [Fact]
    public async Task Resolve_OpenException_ReturnsOkAndWritesAudit()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Resolve(1, new ResolveExceptionRequest { Note = "Verified with servicing team." });
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        var exception = Assert.IsAssignableFrom<ReconciliationException>(ok.Value);
        Assert.Equal(ExceptionStatus.Resolved, exception.Status);
        Assert.NotNull(exception.ResolvedAtUtc);
        Assert.Equal("Verified with servicing team.", exception.ResolutionNote);

        var audit = await context.AuditRecords.SingleAsync(a => a.ExceptionId == 1);
        Assert.Equal(AuditAction.Resolved, audit.Action);
        Assert.Equal("Verified with servicing team.", audit.Note);
    }

    [Fact]
    public async Task Reopen_ResolvedException_ReturnsOkAndWritesAudit()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Reopen(3, new ReopenExceptionRequest { Note = "Further investigation needed." });
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        var exception = Assert.IsAssignableFrom<ReconciliationException>(ok.Value);
        Assert.Equal(ExceptionStatus.Open, exception.Status);
        Assert.NotNull(exception.ReopenedAtUtc);
        Assert.Equal("Further investigation needed.", exception.ReopenedNote);
        // two fileds need to be null
        Assert.Null(exception.ResolutionNote);
        Assert.Null(exception.ResolvedAtUtc);

        var audit = await context.AuditRecords.SingleAsync(a => a.ExceptionId == 3 && a.Action == AuditAction.Reopened);
        Assert.Equal(AuditAction.Reopened, audit.Action);
        Assert.Equal("Further investigation needed.", audit.Note);
    }

    [Fact]
    public async Task Resolve_AlreadyResolved_ReturnsConflictAndDoesNotWriteAudit()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Resolve(3, new ResolveExceptionRequest { Note = "Verified with servicing team." });
        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);

        Assert.IsType<string>(conflict.Value);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Reopen_Open_ReturnsConflictAndDoesNotWriteAudit()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Reopen(1, new ReopenExceptionRequest { Note = "Further investigation needed." });
        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);

        Assert.IsType<string>(conflict.Value);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Resolve_MissingException_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Resolve(999, new ResolveExceptionRequest { Note = "Verified with servicing team." });
        Assert.IsType<NotFoundResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Reopen_MissingException_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Reopen(999, new ReopenExceptionRequest { Note = "Further investigation needed." });
        Assert.IsType<NotFoundResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Resolve_BlankNote_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Resolve(2, new ResolveExceptionRequest { Note = " " });
        Assert.IsType<BadRequestObjectResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Reopen_BlankNote_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = new ExceptionsController(context);

        var result = await controller.Reopen(2, new ReopenExceptionRequest { Note = " " });
        Assert.IsType<BadRequestObjectResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }
}
