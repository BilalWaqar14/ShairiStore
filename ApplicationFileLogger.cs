namespace ShairiStore;

public static class ApplicationFileLogger
{
    private static readonly object WriteLock = new();

    public static void Write(
        string configuredPath,
        string fallbackDirectory,
        string level,
        string message)
    {
        var logDirectory = string.IsNullOrWhiteSpace(configuredPath)
            ? fallbackDirectory
            : configuredPath;

        lock (WriteLock)
        {
            try
            {
                WriteToDirectory(logDirectory, level, message);
            }
            catch
            {
                if (!string.Equals(
                    logDirectory,
                    fallbackDirectory,
                    StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        WriteToDirectory(fallbackDirectory, level, message);
                    }
                    catch
                    {
                        // Logging must not prevent the application from serving requests.
                    }
                }
            }
        }
    }

    private static void WriteToDirectory(
        string logDirectory,
        string level,
        string message)
    {
        Directory.CreateDirectory(logDirectory);

        var logFile = Path.Combine(
            logDirectory,
            $"ShairiStore-{DateTime.UtcNow:yyyy-MM-dd}.log");

        var entry = $"{DateTime.UtcNow:O} [{level}] {message.Replace("\r", "\\r").Replace("\n", "\\n")}{Environment.NewLine}";
        File.AppendAllText(logFile, entry);
    }
}
