using LoanReconciliation.Api.Data;
using LoanReconciliation.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LoanReconciliation.Api.Dtos;
using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net;
using Microsoft.Extensions.Configuration;

namespace LoanReconciliation.Api.Controllers;

// Convention-based routing
[ApiController]
[Route("api/[controller]")]
public class ExceptionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public ExceptionsController(AppDbContext db, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    private void AddAudit(int exceptionId, AuditAction action, string note, DateTime time)
    {
        _db.AuditRecords.Add(new AuditRecord
        {
            ExceptionId = exceptionId,
            Action = action,
            Note = note,
            CreatedAtUtc = time
        });

    }

    private ReconciliationException AddException(int loanId,
                                long calculatedBalanceCents,
                                long reportedBalanceCents,
                                ExceptionStatus status,
                                DateTime createdAtUtc)
    {
        var exception = new ReconciliationException
        {
            LoanId = loanId,
            CalculatedBalanceCents = calculatedBalanceCents,
            ReportedBalanceCents = reportedBalanceCents,
            Status = status,
            CreatedAtUtc = createdAtUtc
        };
        _db.Exceptions.Add(exception);
        return exception;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReconciliationException>>> GetAll(
        [FromQuery] ExceptionStatus? status) //optional status
    {
        // no change tracking as there will no updates
        var query = _db.Exceptions.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(e => e.Status == status);
        }
        // return all Exceptions without status
        return Ok(await query.OrderBy(e => e.Id).ToListAsync());

    }

    // return specific Exception based on id
    [HttpGet("{id}")]
    public async Task<ActionResult<ReconciliationException>> GetById(int id)
    {
        var exception = await _db.Exceptions.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

        if (exception is null)
        {
            return NotFound();
        }

        return Ok(exception);

    }
    // post resolve based on id
    [HttpPost("{id}/resolve")]
    public async Task<ActionResult<ReconciliationException>> Resolve(int id, [FromBody] ResolveExceptionRequest request)
    {
        var note = request.Note.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            return BadRequest("Resolution note is required.");
        }

        var exception = await _db.Exceptions.FirstOrDefaultAsync(e => e.Id == id);

        if (exception is null)
        {
            return NotFound();
        }

        if (exception.Status == ExceptionStatus.Resolved)
        {
            return Conflict("Exception is already resolved.");
        }

        var now = DateTime.UtcNow;

        exception.Status = ExceptionStatus.Resolved;
        exception.ResolvedAtUtc = now;
        exception.ResolutionNote = note;

        //use AddAudit
        AddAudit(exception.Id, AuditAction.Resolved, note, now);

        await _db.SaveChangesAsync();

        return Ok(exception);
    }

    //Post Reopen based on id
    [HttpPost("{id}/reopen")]
    public async Task<ActionResult<ReconciliationException>> Reopen(int id, [FromBody] ReopenExceptionRequest request)
    {
        var note = request.Note.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            return BadRequest("Reopen note is required.");
        }
        var exception = await _db.Exceptions.FirstOrDefaultAsync(e => e.Id == id);

        if (exception is null)
        {
            return NotFound();
        }

        if (exception.Status == ExceptionStatus.Open)
        {
            return Conflict("Cannot reopen an open exception.");
        }

        //Exception is resolved
        var now = DateTime.UtcNow;

        exception.Status = ExceptionStatus.Open;
        exception.ReopenedAtUtc = now;
        exception.ReopenedNote = note;
        //Clear previous Resolution Note and time
        exception.ResolutionNote = null;
        exception.ResolvedAtUtc = null;

        AddAudit(exception.Id, AuditAction.Reopened, note, now);
        await _db.SaveChangesAsync();

        return Ok(exception);
    }

    // Connect API from Lendflow, check if there's difference, pass loan_id and reportedBalancedCents
    // get the loan's data from GET /loans/{loanId}
    // If there's difference between the reported balance and the actual loan's balance, create a exception
    // Error handling - 404 for no loan found, 500 for no connection
    [HttpPost("check")]
    public async Task<ActionResult<CheckLoanResponse>> CheckLoan([FromBody] CheckLoanRequest request)
    {
        var baseUrl = _configuration["LendFlow:BaseUrl"];
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);

        int loanId = request.LoanId;
        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync($"{baseUrl}/loans/{loanId}");
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, "LendFlow is unreachable.");
        }
        catch (TaskCanceledException)
        {
            return StatusCode(502, "LendFlow request timed out.");
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound("Loan not found.");
        }

        if (!response.IsSuccessStatusCode)
        {
            return StatusCode(502, "Lendflow request failed.");
        }

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };
        LendFlowLoan? loan;
        try { loan = await response.Content.ReadFromJsonAsync<LendFlowLoan>(options); }
        catch (JsonException)
        {
            return StatusCode(502, "LendFlow returned invalid data.");
        }

        if (loan is null)
        {
            return StatusCode(502, "Lendflow returned an empty response.");
        }

        var centsDecimal = loan.Balance * 100;

        // Check if there're more decimal places on loan.Balance
        if (centsDecimal != decimal.Truncate(centsDecimal))
        {
            return StatusCode(502, "Lendflow balance has sub-cent precision.");
        }
        var calculatedBalanceCents = (long)(loan.Balance * 100);

        if (calculatedBalanceCents < 0)
        {
            return StatusCode(502, "Lendflow balance is negative");
        }

        long reportedBalanceCents = request.ReportedBalanceCents;

        if (reportedBalanceCents == calculatedBalanceCents)
        {
            //no exception
            return Ok(new CheckLoanResponse { Created = false });
        }

        //Add an exception if there's diff
        var now = DateTime.UtcNow;
        var reconExp = AddException(loanId, calculatedBalanceCents, reportedBalanceCents,
                    ExceptionStatus.Open, now);

        await _db.SaveChangesAsync();

        return StatusCode(201, new CheckLoanResponse { Created = true, ReconciliationException = reconExp });
    }
}