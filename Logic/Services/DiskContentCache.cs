using Logic.Interfaces;

namespace Logic.Services;

public sealed record DiskContentCacheEntry(string Path, string ContentType);

public sealed class DiskContentCache : IApplicationSingleton
{
    private readonly SemaphoreSlim _lock = new(1, 1);

    public DiskContentCacheEntry? TryOpen(
        string cacheDirectory,
        string key,
        IReadOnlyDictionary<string, string> extensions)
    {
        foreach (var (extension, contentType) in extensions)
        {
            var path = Path.Combine(cacheDirectory, $"{key}{extension}");
            if (File.Exists(path))
            {
                File.SetLastAccessTimeUtc(path, DateTime.UtcNow);
                return new DiskContentCacheEntry(path, contentType);
            }
        }
        return null;
    }

    public async Task<DiskContentCacheEntry> StoreAsync(
        string cacheDirectory,
        string key,
        string contentType,
        Stream content,
        IReadOnlyDictionary<string, string> extensions,
        int maximumEntries,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Directory.CreateDirectory(cacheDirectory);

        var extension = extensions
            .FirstOrDefault(pair =>
                string.Equals(pair.Value, contentType, StringComparison.OrdinalIgnoreCase))
            .Key;
        if (string.IsNullOrWhiteSpace(extension))
        {
            throw new InvalidDataException(
                $"No cache file extension is registered for content type '{contentType}'.");
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var existing = TryOpen(cacheDirectory, key, extensions);
            if (existing is not null)
            {
                return existing;
            }

            var path = Path.Combine(cacheDirectory, $"{key}{extension}");
            var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                await using (var target = File.Create(temporaryPath))
                {
                    await content.CopyToAsync(target, cancellationToken);
                }
                File.Move(temporaryPath, path);
                EnforceEntryLimit(cacheDirectory, extensions, maximumEntries);
                return new DiskContentCacheEntry(path, contentType);
            }
            catch
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
                throw;
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    private static void EnforceEntryLimit(
        string cacheDirectory,
        IReadOnlyDictionary<string, string> extensions,
        int maximumEntries)
    {
        var extensionSet = extensions.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = Directory.EnumerateFiles(cacheDirectory)
            .Where(path => extensionSet.Contains(Path.GetExtension(path)))
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastAccessTimeUtc)
            .ToArray();
        foreach (var file in files.Skip(maximumEntries))
        {
            file.Delete();
        }
    }
}
