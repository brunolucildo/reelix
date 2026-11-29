using Reelix.Application.Errors;

namespace Reelix.Application.Lists;

/// <summary>The title is not in the catalog (or not with the informed type).</summary>
public sealed class CatalogTitleNotFoundException()
    : NotFoundError("O título não está disponível no catálogo.", "Título não encontrado.");

/// <summary>The account has no such private list.</summary>
public sealed class CustomListNotFoundError()
    : NotFoundError("A lista não existe ou não está disponível para esta conta.", "Lista não encontrada.");

/// <summary>The titles of the list changed since the client read them.</summary>
public sealed class CustomListChangedError()
    : ConflictError(
        "Os títulos da lista mudaram desde a última consulta. Atualize os dados e tente novamente.",
        "A lista foi alterada.");
