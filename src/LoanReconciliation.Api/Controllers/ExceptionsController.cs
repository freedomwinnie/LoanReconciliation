using LoanReconciliation.Api.Data;
using LoanReconciliation.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LoanReconciliation.Api.Dtos;

namespace LoanReconciliation.Api.Controllers;

// Convention-based routing
[ApiController]
[Route("api/[controller]")]
public class ExceptionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ExceptionsController(AppDbContext db)
    {
        _db = db;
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

    //Post ReOpen based on id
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
}