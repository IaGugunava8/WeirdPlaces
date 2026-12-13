using Microsoft.Extensions.Configuration;

namespace WeirdPlaces.SharedKernel;

/// <summary>Turns object-storage keys stored in the database into public URLs.</summary>
public interface IMediaUrlBuilder
{
    string? Build(string? storageKey);
}

internal sealed class MediaUrlBuilder(IConfiguration configuration) : IMediaUrlBuilder
{
    private readonly string _baseUrl = (configuration["Media:BaseUrl"] ?? string.Empty).TrimEnd('/');

    public string? Build(string? storageKey) =>
        string.IsNullOrWhiteSpace(storageKey) ? null : $"{_baseUrl}/{storageKey.TrimStart('/')}";
}
