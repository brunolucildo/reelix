using System.Text.Json.Serialization;

namespace Reelix.Infrastructure.Catalog;

internal sealed class TmdbPageResponse
{
    public int Page { get; set; }

    public List<TmdbTitleResponse> Results { get; set; } = [];

    [JsonPropertyName("total_pages")]
    public int TotalPages { get; set; }

    [JsonPropertyName("total_results")]
    public int TotalResults { get; set; }
}

internal sealed class TmdbTitleResponse
{
    public int Id { get; set; }

    [JsonPropertyName("media_type")]
    public string? MediaType { get; set; }

    public string? Title { get; set; }

    public string? Name { get; set; }

    [JsonPropertyName("original_title")]
    public string? OriginalTitle { get; set; }

    [JsonPropertyName("original_name")]
    public string? OriginalName { get; set; }

    public string? Overview { get; set; }

    [JsonPropertyName("genre_ids")]
    public List<int> GenreIds { get; set; } = [];

    public List<TmdbGenre> Genres { get; set; } = [];

    public List<TmdbSeriesSeasonResponse> Seasons { get; set; } = [];

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; set; }

    [JsonPropertyName("first_air_date")]
    public string? FirstAirDate { get; set; }

    [JsonPropertyName("original_language")]
    public string? OriginalLanguage { get; set; }

    public int? Runtime { get; set; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; set; }

    [JsonPropertyName("backdrop_path")]
    public string? BackdropPath { get; set; }
}

internal sealed class TmdbSeriesSeasonResponse
{
    public string? Name { get; set; }

    [JsonPropertyName("season_number")]
    public int SeasonNumber { get; set; }

    [JsonPropertyName("air_date")]
    public string? AirDate { get; set; }
}

internal sealed class TmdbGenre
{
    public int Id { get; set; }

    public string? Name { get; set; }
}

internal sealed class TmdbGenreListResponse
{
    public List<TmdbGenre> Genres { get; set; } = [];
}

internal sealed class TmdbSeasonResponse
{
    public string? Name { get; set; }

    [JsonPropertyName("season_number")]
    public int SeasonNumber { get; set; }

    [JsonPropertyName("air_date")]
    public string? AirDate { get; set; }

    public List<TmdbEpisodeResponse> Episodes { get; set; } = [];
}

internal sealed class TmdbEpisodeResponse
{
    public int Id { get; set; }

    [JsonPropertyName("episode_number")]
    public int? EpisodeNumber { get; set; }

    public string? Name { get; set; }

    public string? Overview { get; set; }

    [JsonPropertyName("air_date")]
    public string? AirDate { get; set; }

    public int? Runtime { get; set; }

    [JsonPropertyName("still_path")]
    public string? StillPath { get; set; }
}
