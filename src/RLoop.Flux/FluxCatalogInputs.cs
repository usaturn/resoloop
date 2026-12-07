using System.Security.Cryptography;
using System.Text.Json;

namespace RLoop.Flux;

internal static class FluxCatalogInputs
{
    public static string? TryGetKey(string version, string libraryPath, CancellationToken cancellationToken)
    {
        try
        {
            var directory = ResolveDirectory(libraryPath);
            var files = new List<DllInput>();
            foreach (var file in new DirectoryInfo(directory).EnumerateFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!file.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                var observed = file;
                if (file.ResolveLinkTarget(returnFinalTarget: true) is { } target)
                {
                    var parent = ResolveDirectory(Path.GetDirectoryName(target.FullName)!);
                    observed = new FileInfo(Path.Combine(parent, target.Name));
                }
                files.Add(new DllInput(file.Name, observed.FullName, observed.Length, observed.LastWriteTimeUtc));
            }
            if (files.Count == 0) return null;
            var inputs = JsonSerializer.SerializeToUtf8Bytes(new
            {
                version, libraryPath, directory, files = files.OrderBy(file => file.Name, StringComparer.Ordinal)
            });
            return Convert.ToHexString(SHA256.HashData(inputs));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string ResolveDirectory(string path, int linkDepth = 0)
    {
        if (linkDepth > 64) throw new IOException("Too many managed DLL directory links.");
        var directory = Path.GetPathRoot(path)!;
        foreach (var segment in path[directory.Length..].Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            var entry = new DirectoryInfo(Path.Combine(directory, segment));
            directory = entry.ResolveLinkTarget(returnFinalTarget: false) is { } target
                ? ResolveDirectory(target.FullName, linkDepth + 1)
                : entry.FullName;
        }
        return directory;
    }

    private sealed record DllInput(string Name, string Path, long Size, DateTime LastWriteTimeUtc);
}
