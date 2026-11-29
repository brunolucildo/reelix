using Reelix.Application.Errors;

namespace Reelix.Application.Ratings;

/// <summary>The rated or commented target is not in the catalog (404 "Conteúdo não encontrado.").</summary>
public sealed class CatalogTargetNotFoundException()
    : NotFoundError("O conteúdo não está disponível no catálogo.");

/// <summary>
/// The spoiler classifier could not answer: the provider was unreachable or refused the call
/// (<see cref="ExternalDependencyFailure.Unavailable"/>), answered something invalid
/// (<see cref="ExternalDependencyFailure.BadResponse"/>) or took too long
/// (<see cref="ExternalDependencyFailure.Timeout"/>). The moderation worker records a new attempt.
/// </summary>
public sealed class CommentClassificationFailedException(
    ExternalDependencyFailure kind,
    Exception innerException)
    : ExternalDependencyError(
        kind switch
        {
            ExternalDependencyFailure.Timeout => "comment_classifier_timeout",
            ExternalDependencyFailure.BadResponse => "comment_classifier_bad_response",
            _ => "comment_classifier_unavailable",
        },
        "A análise de spoiler não pôde ser concluída.",
        kind,
        null,
        innerException);
