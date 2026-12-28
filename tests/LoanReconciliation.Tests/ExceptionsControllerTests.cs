using LoanReconciliation.Core;
using LoanReconciliation.Api.Data;
using LoanReconciliation.Api.Controllers;
using LoanReconciliation.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Microsoft.Extensions.Configuration;
using LoanReconciliation.Api.Services;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace LoanReconciliation.Tests;

public class ExceptionsControllerTests
{

    private static AppDbContext CreateContext()
    {
        // Create a temp. DB with seed data
        var options = new DbContextOptionsBuilder<AppDbContext>().
            UseInMemoryDatabase(Guid.NewGuid().ToString()).
            Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
    // Create config helper
    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["LendFlow:BaseUrl"] = "http://lendflow.test"
            }
        ).Build();

    // CreateController helper
    private static ExceptionsController CreateController(
        AppDbContext context,
        Func<HttpRequestMessage, HttpResponseMessage>? responder = null)
    {
        var handler = new FakeHttpMessageHandler(
            responder ?? (_ => new HttpResponseMessage(HttpStatusCode.OK))
        );
        var lendFlowClient = new LendFlowClient(
            new FakeHttpClientFactory(handler),
            CreateConfiguration()
        );

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "tester")],
            authenticationType: "Test"
        );
        var testUser = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext();
        httpContext.User = testUser;
        var controllerContext = new ControllerContext();
        controllerContext.HttpContext = httpContext;

        var controller = new ExceptionsController(context, lendFlowClient);
        controller.ControllerContext = controllerContext;

        return controller;
    }

    [Fact]
    public async Task GetAll_NoStatus_ReturnsAllExceptions()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        // Add page and pageSize
        var result = await controller.GetAll(null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PagedResponse<ReconciliationException>>(ok.Value);
        Assert.Equal(3, response.Items.Count);
        Assert.Equal(3, response.TotalCount);
    }

    [Fact]
    public async Task GetAll_Open_ReturnsOnlyOpenExceptions()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetAll(ExceptionStatus.Open);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PagedResponse<ReconciliationException>>(ok.Value);
        Assert.Equal(2, response.Items.Count);
        Assert.Equal(2, response.TotalCount);

    }

    [Fact]
    public async Task GetAll_Resolved_ReturnsOnlyResolvedException()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetAll(ExceptionStatus.Resolved);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PagedResponse<ReconciliationException>>(ok.Value);
        Assert.Single(response.Items);
        Assert.Equal(1, response.TotalCount);
    }

    // new tests for Paginated GetAll
    [Fact]
    public async Task GetAll_PageSize2_ReturnsFirstPageAndTotalCount()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetAll(null, 1, 2);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PagedResponse<ReconciliationException>>(ok.Value);
        Assert.Equal(new[] { 1, 2 }, response.Items.Select(e => e.Id));
        Assert.Equal(3, response.TotalCount);

    }

    [Fact]
    public async Task GetAll_Page2_ReturnsRemainingItems()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetAll(null, 2, 2);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PagedResponse<ReconciliationException>>(ok.Value);
        Assert.Equal(new[] { 3 }, response.Items.Select(e => e.Id));
        Assert.Equal(3, response.TotalCount);

    }

    [Fact]
    public async Task GetAll_PageSizeTooLarge_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetAll(null, 2, 1000);
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetById_ExistingId_ReturnsException()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetById(2);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var exception = Assert.IsAssignableFrom<ReconciliationException>(ok.Value);
        Assert.Equal(-1000, exception.DifferenceCents);
    }
    [Fact]
    public async Task GetById_MissingId_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.GetById(999);
        Assert.IsType<NotFoundResult>(result.Result);

    }

    [Fact]
    public async Task Resolve_OpenException_ReturnsOkAndWritesAudit()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Resolve(1, new ResolveExceptionRequest { Note = "Verified with servicing team.", Version = 0 });
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        var exception = Assert.IsAssignableFrom<ReconciliationException>(ok.Value);
        Assert.Equal(ExceptionStatus.Resolved, exception.Status);
        Assert.NotNull(exception.ResolvedAtUtc);
        Assert.Equal("Verified with servicing team.", exception.ResolutionNote);

        var audit = await context.AuditRecords.SingleAsync(a => a.ExceptionId == 1);
        Assert.Equal(AuditAction.Resolved, audit.Action);
        Assert.Equal("Verified with servicing team.", audit.Note);
        Assert.Equal("tester", audit.Actor);
    }

    [Fact]
    public async Task Reopen_ResolvedException_ReturnsOkAndWritesAudit()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Reopen(3, new ReopenExceptionRequest { Note = "Further investigation needed.", Version = 0 });
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        var exception = Assert.IsAssignableFrom<ReconciliationException>(ok.Value);
        Assert.Equal(ExceptionStatus.Open, exception.Status);
        Assert.NotNull(exception.ReopenedAtUtc);
        Assert.Equal("Further investigation needed.", exception.ReopenedNote);
        // two fileds need to be null after reopening
        Assert.Null(exception.ResolutionNote);
        Assert.Null(exception.ResolvedAtUtc);

        var audit = await context.AuditRecords.SingleAsync(a => a.ExceptionId == 3 && a.Action == AuditAction.Reopened);
        Assert.Equal(AuditAction.Reopened, audit.Action);
        Assert.Equal("Further investigation needed.", audit.Note);
        Assert.Equal("tester", audit.Actor);

    }

    [Fact]
    public async Task Resolve_AlreadyResolved_ReturnsConflictAndDoesNotWriteAudit()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Resolve(3, new ResolveExceptionRequest { Note = "Verified with servicing team.", Version = 0 });
        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);

        Assert.IsType<string>(conflict.Value);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Reopen_Open_ReturnsConflictAndDoesNotWriteAudit()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Reopen(1, new ReopenExceptionRequest { Note = "Further investigation needed.", Version = 0 });
        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);

        Assert.IsType<string>(conflict.Value);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Resolve_MissingException_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Resolve(999, new ResolveExceptionRequest { Note = "Verified with servicing team.", Version = 0 });
        Assert.IsType<NotFoundResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Reopen_MissingException_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Reopen(999, new ReopenExceptionRequest { Note = "Further investigation needed.", Version = 0 });
        Assert.IsType<NotFoundResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Resolve_BlankNote_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Resolve(2, new ResolveExceptionRequest { Note = " ", Version = 0 });
        Assert.IsType<BadRequestObjectResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }

    [Fact]
    public async Task Reopen_BlankNote_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = CreateController(context);

        var result = await controller.Reopen(2, new ReopenExceptionRequest { Note = " ", Version = 0 });
        Assert.IsType<BadRequestObjectResult>(result.Result);

        var number = await context.AuditRecords.CountAsync();
        Assert.Equal(1, number);
    }
    [Fact]
    public async Task Check_NonZeroDiff_Returns201AndCreateOneException()
    {
        using var context = CreateContext();
        var controller = CreateController(context, _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
            "{\"id\":1,\"balance\":\"12000.00\"}",
            System.Text.Encoding.UTF8,
            "application/json")
        });

        var result = await controller.CheckLoan(new CheckLoanRequest { LoanId = 1, ReportedBalanceCents = 1200100 });
        var ok = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(201, ok.StatusCode);

        var response = Assert.IsType<CheckLoanResponse>(ok.Value);
        Assert.True(response.Created);

        var created = await context.Exceptions.SingleAsync(e => e.LoanId == 1);
        Assert.Equal(1200000, created.CalculatedBalanceCents);
    }

    [Fact]
    public async Task Check_ZeroDiff_Returns200AndNotCreateException()
    {
        using var context = CreateContext();
        var controller = CreateController(context, _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
            "{\"id\":1,\"balance\":\"12000.00\"}",
            System.Text.Encoding.UTF8,
            "application/json")
        });

        var result = await controller.CheckLoan(new CheckLoanRequest { LoanId = 1, ReportedBalanceCents = 1200000 });
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<CheckLoanResponse>(ok.Value);
        Assert.False(response.Created);

        var created = await context.Exceptions.FirstOrDefaultAsync(e => e.LoanId == 1);
        Assert.Null(created);
    }

    [Fact]
    public async Task Check_Returns404AndNotCreateException()
    {
        using var context = CreateContext();
        var controller = CreateController(context, _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
            "{\"id\":1,\"balance\":\"12000.00\"}",
            System.Text.Encoding.UTF8,
            "application/json")
        });

        var result = await controller.CheckLoan(new CheckLoanRequest { LoanId = 1, ReportedBalanceCents = 1200000 });
        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);

        var created = await context.Exceptions.FirstOrDefaultAsync(e => e.LoanId == 1);
        Assert.Null(created);
    }

    [Fact]
    public async Task Check_Returns500AndNotCreateException()
    {
        using var context = CreateContext();
        var controller = CreateController(context, _ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(
            "{\"id\":1,\"balance\":\"12000.00\"}",
            System.Text.Encoding.UTF8,
            "application/json")
        });

        var result = await controller.CheckLoan(new CheckLoanRequest { LoanId = 1, ReportedBalanceCents = 1200000 });
        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(502, objectResult.StatusCode);
        var created = await context.Exceptions.FirstOrDefaultAsync(e => e.LoanId == 1);
        Assert.Null(created);
    }

    // tests for Audit Check
    [Fact]
    public async Task CheckAudit_ReturnsOneAuditRecord()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.CheckAuditByExceptionId(3);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var items = Assert.IsType<List<AuditRecord>>(ok.Value);
        Assert.Single(items);
    }

    [Fact]
    public async Task CheckAudit_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.CheckAuditByExceptionId(999);
        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
    }
    [Fact]
    public async Task CheckAudit_ReturnsEmpty()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.CheckAuditByExceptionId(1);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var items = Assert.IsType<List<AuditRecord>>(ok.Value);
        Assert.Empty(items);
    }

    [Fact]
    public async Task CheckNote_IncorrectExpId_ReturnsNoFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.GetNote(100);
        var ok = Assert.IsType<NotFoundObjectResult>(result.Result);

    }

    [Fact]
    public async Task CheckNote_ReturnsOneNote()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.GetNote(2);
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        var items = Assert.IsType<List<ExceptionNote>>(ok.Value);
        Assert.Single(items);
    }

    [Fact]
    public async Task PostNote_ReturnsOneNote()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.PostNote(2, new PostNoteRequest { Note = "Test" });
        var ok = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(201, ok.StatusCode);

        var items = Assert.IsType<PostNoteResponse>(ok.Value);
        Assert.True(items.Created);
        Assert.IsType<ExceptionNote>(items.ExceptionNote);
    }

    [Fact]
    public async Task PostNote_IncorrectExcId_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.PostNote(100, new PostNoteRequest { Note = "Test" });
        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task PostNote_NoNote_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.PostNote(2, new PostNoteRequest { Note = "" });
        var notFound = Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task DeleteNote_IncorrectNoteId_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        // Seed data is Exception Id = 2, Note Id =1
        var result = await controller.DeleteNote(1, 2);
        Assert.IsType<NotFoundObjectResult>(result);

    }

    [Fact]
    public async Task DeleteNote_IncorrectExcId_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.DeleteNote(1, 1);
        Assert.IsType<NotFoundObjectResult>(result);

    }

    [Fact]
    public async Task DeleteNote_ReturnsNoContent()
    {
        using var context = CreateContext();
        var controller = CreateController(context);
        var result = await controller.DeleteNote(2, 1);
        Assert.IsType<NoContentResult>(result);

        // Confirm the data has been deleted
        result = await controller.DeleteNote(2, 1);
        Assert.IsType<NotFoundObjectResult>(result);
    }

}
