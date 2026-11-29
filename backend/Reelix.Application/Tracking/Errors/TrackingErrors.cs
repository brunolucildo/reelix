using Reelix.Application.Errors;

namespace Reelix.Application.Tracking;

public sealed class TrackingContentNotFoundException()
    : NotFoundError("O conteúdo informado não foi encontrado no catálogo.");

public sealed class TrackingSeriesMismatchException()
    : ConflictError("O episódio não pertence à série informada.", "Episódio incompatível.");
