using System.Collections.Concurrent;

namespace GameNight.Api.Data;

/// <summary>Reads the hand-written SQL from /database, which is embedded in the assembly at build time.</summary>
public static class SqlFiles
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();

    /// <param name="path">Path inside /database, for example "views/001_match_results.sql".</param>
    public static string Read(string path) => Cache.GetOrAdd(path, Load);

    private static string Load(string path)
    {
        var assembly = typeof(SqlFiles).Assembly;

        // MSBuild writes the folder part with "\" on Windows and "/" on Linux, so compare them normalised.
        var resource = assembly.GetManifestResourceNames()
            .SingleOrDefault(name => name.Replace('\\', '/') == $"database/{path}")
            ?? throw new FileNotFoundException($"SQL file 'database/{path}' is not embedded in the assembly.");

        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd();
    }
}
