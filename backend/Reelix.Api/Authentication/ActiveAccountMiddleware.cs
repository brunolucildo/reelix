using Reelix.Api.Account;
using Reelix.Api.Errors;
using Reelix.Application.Authentication;

namespace Reelix.Api.Authentication;

/// <summary>
/// The one place that turns a deactivated account away (spec 0027, R5): after authentication, every
/// authenticated request except <c>GET /auth/me</c> and the account routes is answered with 403
/// <c>account_pending_deletion</c>. The check reads the account by its Supabase id and never writes.
/// </summary>
public sealed class ActiveAccountMiddleware(RequestDelegate next)
{
    private const string MePath = "/api/v1/auth/me";

    public async Task InvokeAsync(HttpContext context, GetAccountStatusUseCase useCase)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            context.User.ReadSubjectId(out var subjectId) &&
            !IsAllowedWhileDeactivated(context.Request.Path))
        {
            var status = await useCase.ExecuteAsync(new GetAccountStatusQuery(subjectId), context.RequestAborted);
            if (status.IsDeactivated)
            {
                var problem = ApplicationProblemMapper.CodedProblem(
                    StatusCodes.Status403Forbidden,
                    "Conta em exclusão",
                    "Sua conta está em exclusão. Cancele a exclusão para voltar a usar o Reelix.",
                    "account_pending_deletion");
                await problem.ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }

    private static bool IsAllowedWhileDeactivated(PathString path) =>
        path.Equals(MePath, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments(AccountEndpoints.PathPrefix, StringComparison.OrdinalIgnoreCase);
}
