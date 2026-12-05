using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Library.Api.Errors;

namespace Library.Api.Services;

public record OpenLibraryBook(
    string Title,
    int? NumberOfPages,
    string? PublishDate,
    IReadOnlyList<string> AuthorNames);

public class OpenLibraryClient(HttpClient http)
{
    private const string UnavailableMessage = "Open Library is unavailable";

    public async Task<OpenLibraryBook?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken)
    {
        var edition = await GetJsonAsync<EditionResponse>($"isbn/{isbn}.json", cancellationToken);
        if (edition is null)
        {
            return null;
        }

        var title = edition.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            throw new AppException(502, "Open Library returned a book without a title");
        }

        var names = edition.Authors?
            .Select(a => a.Name?.Trim())
            .OfType<string>()
            .Where(n => n.Length > 0)
            .ToList() ?? [];

        if (names.Count == 0)
        {
            var authorKeys = edition.Authors?
                .Select(a => a.Key)
                .OfType<string>()
                .ToList();

            if ((authorKeys is null || authorKeys.Count == 0) && edition.Works is { Count: > 0 } works
                && works[0].Key is { } workKey)
            {
                var work = await GetJsonAsync<WorkResponse>(
                    workKey.TrimStart('/') + ".json", cancellationToken);
                authorKeys = work?.Authors?
                    .Select(a => a.Author?.Key)
                    .OfType<string>()
                    .ToList();
            }

            if (authorKeys is { Count: > 0 })
            {
                foreach (var key in authorKeys)
                {
                    var author = await GetJsonAsync<AuthorResponse>(
                        key.TrimStart('/') + ".json", cancellationToken);
                    if (!string.IsNullOrWhiteSpace(author?.Name))
                    {
                        names.Add(author.Name.Trim());
                    }
                }
            }
        }

        return new OpenLibraryBook(
            title,
            edition.NumberOfPages,
            edition.PublishDate,
            names.Distinct().ToList());
    }

    private async Task<T?> GetJsonAsync<T>(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return default;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new AppException(503, UnavailableMessage);
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new AppException(503, UnavailableMessage);
        }
        catch (JsonException)
        {
            throw new AppException(503, UnavailableMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AppException(503, UnavailableMessage);
        }
    }

    private record EditionResponse(
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("number_of_pages")] int? NumberOfPages,
        [property: JsonPropertyName("publish_date")] string? PublishDate,
        [property: JsonPropertyName("authors")] List<EditionAuthor>? Authors,
        [property: JsonPropertyName("works")] List<WorkRef>? Works);

    private record EditionAuthor(
        [property: JsonPropertyName("key")] string? Key,
        [property: JsonPropertyName("name")] string? Name);

    private record WorkRef([property: JsonPropertyName("key")] string? Key);

    private record WorkResponse(
        [property: JsonPropertyName("authors")] List<WorkAuthorRef>? Authors);

    private record WorkAuthorRef(
        [property: JsonPropertyName("author")] AuthorKeyRef? Author);

    private record AuthorKeyRef([property: JsonPropertyName("key")] string? Key);

    private record AuthorResponse([property: JsonPropertyName("name")] string? Name);
}
