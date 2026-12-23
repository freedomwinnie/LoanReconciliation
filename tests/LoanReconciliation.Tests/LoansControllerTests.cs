using LoanReconciliation.Api.Controllers;
using Microsoft.Extensions.Configuration;
using LoanReconciliation.Api.Services;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using LoanReconciliation.Api.Dtos;
namespace LoanReconciliation.Tests;

public class LoansControllerTests
{
    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["LendFlow:BaseUrl"] = "http://lendflow.test"
            }
        ).Build();
    private static LoansController CreateController(
        Func<HttpRequestMessage, HttpResponseMessage>? responder = null)
    {
        var handler = new FakeHttpMessageHandler(
            responder ?? (_ => new HttpResponseMessage(HttpStatusCode.OK))
        );
        var lendFlowClient = new LendFlowClient(
            new FakeHttpClientFactory(handler),
            CreateConfiguration()
        );
        return new LoansController(lendFlowClient);
    }

    [Fact]
    public async Task GetLoanBalanceById_ReturnBalance()
    {
        var controller = CreateController(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
            "{\"id\":1,\"balance\":\"12000.00\"}",
            System.Text.Encoding.UTF8,
            "application/json")
        });

        var result = await controller.GetLoanBalanceById(1);
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        var response = Assert.IsType<LoanBalanceResponse>(ok.Value);
        Assert.Equal(1200000, response.BalanceCents);
        Assert.Equal(1, response.LoanId);
    }

    [Fact]
    public async Task GetLoanBalanceById_Fail_ReturnErrorCode()
    {
        var controller = CreateController(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
            "{\"id\":100,\"balance\":\"12000.00\"}",
            System.Text.Encoding.UTF8,
            "application/json")
        });

        var result = await controller.GetLoanBalanceById(100);
        var error = Assert.IsType<NotFoundObjectResult>(result.Result);


    }
}