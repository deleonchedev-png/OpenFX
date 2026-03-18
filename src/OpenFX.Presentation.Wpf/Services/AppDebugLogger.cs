using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace OpenFX.Presentation.Wpf.Services;

public sealed class AppDebugLogger
{
    private readonly string _logFilePath;
    private readonly object _syncRoot = new();

    public AppDebugLogger(string logFilePath)
    {
        _logFilePath = logFilePath;
    }

    public void InitializeConsole()
    {
        try
        {
            if (!AttachConsole(ATTACH_PARENT_PROCESS))
            {
                AllocConsole();
            }
        }
        catch
        {
            // Best effort only.
        }
    }

    public void Info(string message) => Write("INFO", message);

    public void Error(string message, Exception? exception = null)
    {
        var fullMessage = exception is null
            ? message
            : $"{message}{Environment.NewLine}{exception}";

        Write("ERROR", fullMessage);
    }

    private void Write(string level, string message)
    {
        var line = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";

        lock (_syncRoot)
        {
            Debug.WriteLine(line);

            try
            {
                Console.WriteLine(line);
            }
            catch
            {
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logFilePath)!);
                File.AppendAllText(_logFilePath, line + Environment.NewLine);
            }
            catch
            {
            }
        }
    }

    private const int ATTACH_PARENT_PROCESS = -1;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();
}
