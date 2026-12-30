using LoanReconciliation.Api.Data;
using LoanReconciliation.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LoanReconciliation.Api.Dtos;
using LoanReconciliation.Api.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace LoanReconciliation.Api.Controllers;

// Convention-based routing
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ExceptionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly LendFlowClient _lendFlowClient;

    public ExceptionsController(AppDbContext db, LendFlowClient lendFlowClient)
    {
        _db = db;
        _lendFlowClient = lendFlowClient;
    }

    private void AddAudit(int exceptionId, AuditAction action, string note, DateTime time, string author)
    {
        _db.AuditRecords.Add(new AuditRecord
        {
            ExceptionId = exceptionId,
            Action = action,
            Note = note,
            CreatedAtUtc = time,
            Actor = author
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

    private ExceptionNote AddNote(int exceptionId, string note, DateTime createdAtUtc, string author)
    {
        var exceptionNote = new ExceptionNote
        {
            ExceptionId = exceptionId,
            Note = note,
            CreatedAtUtc = createdAtUtc,
            Author = author,
        };
        _db.ExceptionNotes.Add(exceptionNote);
        return exceptionNote;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<ReconciliationException>>> GetAll(
        [FromQuery] ExceptionStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10) //optional status, add pagination data
    {
        // Verify page and pageSize first
        if (page < 1)
        {
            return BadRequest("Page is less than 1.");
        }

        if (pageSize > 100 || pageSize < 1)
        {
            return BadRequest("Page size is wrong.");
        }
        // no change tracking as there will be no updates
        var query = _db.Exceptions.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(e => e.Status == status);
        }
        var totalCount = await query.CountAsync();
        var items = await query.OrderByDescending(e => e.Id).
                                Skip((page - 1) * pageSize).
                                Take(pageSize).
                                ToListAsync();
        // return all paged Exceptions if status is null
        return Ok(new PagedResponse<ReconciliationException>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });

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
        exception.Version++;

        var actor = User.Identity?.Name ?? "unknown";
        //use AddAudit
        AddAudit(exception.Id, AuditAction.Resolved, note, now, actor);
        try
        {
            _db.Entry(exception).Property(e => e.Version).OriginalValue = request.Version;
            await _db.SaveChangesAsync();

        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }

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
        exception.Version++;

        var actor = User.Identity?.Name ?? "unknown";

        AddAudit(exception.Id, AuditAction.Reopened, note, now, actor);
        try
        {
            _db.Entry(exception).Property(e => e.Version).OriginalValue = request.Version;
            await _db.SaveChangesAsync();

        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }

        return Ok(exception);
    }

    // New endpoint for Audit records checking
    [HttpGet("{exceptionId}/audit")]
    public async Task<ActionResult<IReadOnlyList<AuditRecord>>> CheckAuditByExceptionId(int exceptionId)
    {
        //Check if the exception exists first
        var exception = await _db.Exceptions.FirstOrDefaultAsync(e => e.Id == exceptionId);
        if (exception is null)
        {
            return NotFound("Exception not found.");
        }
        // Check Audit
        var query = _db.AuditRecords.AsNoTracking();

        return Ok(await query.Where(a => a.ExceptionId == exceptionId).OrderByDescending(a => a.CreatedAtUtc).ToListAsync());

    }

    // Connect API from Lendflow, check if there's difference, pass loan_id and reportedBalancedCents
    // get the loan's data from GET /loans/{loanId}
    // If there's difference between the reported balance and the actual loan's balance, create a exception
    // Error handling - 404 for no loan found, 502 for no connection
    [HttpPost("check")]
    public async Task<ActionResult<CheckLoanResponse>> CheckLoan([FromBody] CheckLoanRequest request)
    {
        var result = await _lendFlowClient.GetLoanBalanceCentsAsync(request.LoanId);

        // only continue when status is Found. Otherwise return the error code
        if (result.Status == LoanBalanceStatus.NotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        else if (result.Status == LoanBalanceStatus.UpstreamError)
        {
            return StatusCode(502, result.ErrorMessage);
        }


        long calculatedBalanceCents = (long)result.BalanceCents!;

        long reportedBalanceCents = request.ReportedBalanceCents;

        if (reportedBalanceCents == calculatedBalanceCents)
        {
            //no exception
            return Ok(new CheckLoanResponse { Created = false });
        }

        //Add an exception if there's diff
        var now = DateTime.UtcNow;
        var reconExp = AddException(request.LoanId, calculatedBalanceCents, reportedBalanceCents,
                    ExceptionStatus.Open, now);

        await _db.SaveChangesAsync();

        return StatusCode(201, new CheckLoanResponse { Created = true, ReconciliationException = reconExp });
    }

    // Get Exeception Note
    [HttpGet("{exceptionId}/notes")]
    public async Task<ActionResult<IReadOnlyList<ExceptionNote>>> GetNote(int exceptionId)
    {
        var exception = await _db.Exceptions.FirstOrDefaultAsync(e => e.Id == exceptionId);
        if (exception is null)
        {
            return NotFound("Exception not found.");
        }

        var query = _db.ExceptionNotes.AsNoTracking();
        return Ok(await query.Where(e => e.ExceptionId == exceptionId).
                OrderByDescending(e => e.CreatedAtUtc).
                ToListAsync());
    }

    // Post Note
    [HttpPost("{exceptionId}/notes")]
    public async Task<ActionResult<PostNoteResponse>> PostNote(int exceptionId, [FromBody] PostNoteRequest request)
    {
        var note = request.Note.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            return BadRequest("Note text is required.");
        }

        var exception = await _db.Exceptions.FirstOrDefaultAsync(e => e.Id == exceptionId);
        if (exception is null)
        {
            return NotFound("Exception not found.");
        }
        var author = User.Identity?.Name ?? "unknown";
        var now = DateTime.UtcNow;

        var exceptionNote = AddNote(exceptionId, note, now, author);

        await _db.SaveChangesAsync();

        return StatusCode(201, new PostNoteResponse { Created = true, ExceptionNote = exceptionNote });
    }

    // Delete note
    [Authorize(Roles = "Admin")]
    [HttpDelete("{exceptionId}/notes/{noteId}")]
    public async Task<ActionResult> DeleteNote(int exceptionId, int noteId)
    {
        var note = await _db.ExceptionNotes.FirstOrDefaultAsync(e => e.Id == noteId);

        if (note is null)
        {
            return NotFound("Note not found.");
        }
        if (note.ExceptionId != exceptionId)
        {
            return NotFound("Exception does not contain this note.");
        }

        _db.ExceptionNotes.Remove(note);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Patch note
    [HttpPatch("{exceptionId}/notes/{noteId}")]
    public async Task<ActionResult> PatchNote(int exceptionId, int noteId, [FromBody] PatchNoteRequest request)
    {
        var note = request.Note.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            return BadRequest("Note is required.");
        }

        var exceptionNote = await _db.ExceptionNotes.FirstOrDefaultAsync(e => e.Id == noteId);
        if (exceptionNote is null)
        {
            return NotFound("Note is not found.");
        }

        if (exceptionId != exceptionNote.ExceptionId)
        {
            return NotFound();
        }
        var actor = User.Identity?.Name ?? "unknown";


        if ((actor != exceptionNote.Author) && !User.IsInRole("Admin"))
        {
            return Forbid();
        }
        // Only update LastModifiedBy
        exceptionNote.LastModifiedBy = actor;

        // Update the note and actor and Updated time
        exceptionNote.Note = note;

        var now = DateTime.UtcNow;
        exceptionNote.LastModifiedAtUtc = now;

        await _db.SaveChangesAsync();

        return NoContent();
    }

}