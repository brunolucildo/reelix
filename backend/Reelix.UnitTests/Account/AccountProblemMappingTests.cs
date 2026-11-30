using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Reelix.Api.Errors;
using Reelix.Application.Errors;

namespace Reelix.UnitTests.Account;

/// <summary>The two typed errors of spec 0027 reach the app as problems with a stable <c>code</c> it can switch on.</summary>
public sealed class AccountProblemMappingTests
{
    private static ProblemHttpResult Map(Exception error) =>
        Assert.IsType<ProblemHttpResult>(
            ApplicationProblemMapper.Map(error, new ApplicationProblemOptions(), new DefaultHttpContext().Response));

    [Fact]
    public void RecentLoginRequired_Is401WithItsCode()
    {
        var problem = Map(new RecentLoginRequiredError());

        Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
        Assert.Equal("recent_login_required", problem.ProblemDetails.Extensions["code"]?.ToString());
        Assert.Equal("https://reelix.local/problems/recent_login_required", problem.ProblemDetails.Type);
        Assert.Equal("Confirme sua senha de novo para continuar.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public void AccountDeactivated_Is403WithItsCode()
    {
        var problem = Map(new AccountDeactivatedError());

        Assert.Equal(StatusCodes.Status403Forbidden, problem.StatusCode);
        Assert.Equal("account_pending_deletion", problem.ProblemDetails.Extensions["code"]?.ToString());
        Assert.Equal("Conta em exclusão", problem.ProblemDetails.Title);
    }

    [Fact]
    public void TheCodeSurvivesSerialization()
    {
        var problem = Map(new AccountDeactivatedError());

        var json = JsonSerializer.Serialize(problem.ProblemDetails);

        Assert.Contains("account_pending_deletion", json);
    }
}
