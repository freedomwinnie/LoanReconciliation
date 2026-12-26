using Microsoft.AspNetCore.Mvc;
using LoanReconciliation.Api.Dtos;
using LoanReconciliation.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace LoanReconciliation.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly LendFlowClient _lendFlowClient;

    public LoansController(LendFlowClient lendFlowClient)
    {
        _lendFlowClient = lendFlowClient;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LoanBalanceResponse>> GetLoanBalanceById(int id)
    {
        var result = await _lendFlowClient.GetLoanBalanceCentsAsync(id);

        if (result.Status == LoanBalanceStatus.NotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        else if (result.Status == LoanBalanceStatus.UpstreamError)
        {
            return StatusCode(502, result.ErrorMessage);
        }

        // Found
        long calculatedBalanceCents = (long)result.BalanceCents!;
        return Ok(new LoanBalanceResponse
        {
            LoanId = id,
            BalanceCents = calculatedBalanceCents
        });
    }
}