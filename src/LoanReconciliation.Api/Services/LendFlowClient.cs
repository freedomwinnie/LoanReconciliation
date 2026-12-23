using System.Text.Json.Serialization;
using System.Text.Json;
using System.Net;
using LoanReconciliation.Api.Dtos;

namespace LoanReconciliation.Api.Services;

public class LendFlowClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public LendFlowClient(IHttpClientFactory httpClientFactory,
                         IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<LoanBalanceResult> GetLoanBalanceCentsAsync(int loanId)
    {
        var baseUrl = _configuration["LendFlow:BaseUrl"];
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);

        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync($"{baseUrl}/loans/{loanId}");
        }
        catch (HttpRequestException)
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "LendFlow is unreachable."
            });
        }
        catch (TaskCanceledException)
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "LendFlow request timed out."
            });
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.NotFound,
                ErrorMessage = "Loan not found."
            });
        }

        if (!response.IsSuccessStatusCode)
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "Lendflow request failed."
            });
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
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "LendFlow returned invalid data."
            });

        }

        if (loan is null)
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "Lendflow returned an empty response."
            });
        }

        var centsDecimal = loan.Balance * 100;

        // Check if there're more decimal places on loan.Balance
        if (centsDecimal != decimal.Truncate(centsDecimal))
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "Lendflow balance has sub-cent precision."
            });
        }
        var calculatedBalanceCents = (long)(loan.Balance * 100);

        if (calculatedBalanceCents < 0)
        {
            return (new LoanBalanceResult
            {
                Status = LoanBalanceStatus.UpstreamError,
                ErrorMessage = "Lendflow balance is negative"
            });
        }

        return (new LoanBalanceResult
        {
            BalanceCents = calculatedBalanceCents,
            Status = LoanBalanceStatus.Found
        });

    }

}