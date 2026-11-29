using System.Text.Json.Serialization;

namespace Reelix.Infrastructure.Catalog;

internal sealed class OmdbResponse
{
    public string? Response { get; set; }

    public string? Error { get; set; }

    public string? TotalResults { get; set; }

    [JsonPropertyName("totalSeasons")]
    public string? TotalSeasons { get; set; }

    public List<OmdbSearchItem> Search { get; set; } = [];

    [JsonPropertyName("imdbID")]
    public string? ImdbId { get; set; }

    public string? Type { get; set; }

    public string? Title { get; set; }

    public string? Year { get; set; }

    public string? Released { get; set; }

    public string? Genre { get; set; }

    public string? Runtime { get; set; }

    public string? Poster { get; set; }

    public string? Plot { get; set; }

    public string? Season { get; set; }

    public List<OmdbEpisode> Episodes { get; set; } = [];
}

internal sealed class OmdbSearchItem
{
    [JsonPropertyName("imdbID")]
    public string? ImdbId { get; set; }

    public string? Type { get; set; }

    public string? Title { get; set; }

    public string? Year { get; set; }

    public string? Poster { get; set; }
}

internal sealed class OmdbEpisode
{
    [JsonPropertyName("imdbID")]
    public string? ImdbId { get; set; }

    public string? Title { get; set; }

    public string? Episode { get; set; }

    public string? Released { get; set; }
}
