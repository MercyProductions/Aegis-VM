using System.Diagnostics;

namespace AegisVMCore.Controller;

public static class DriverServiceController
{
    public static async Task<IReadOnlyList<DriverCommandResult>> LoadUnloadAsync(
        DriverLoadUnloadOptions options,
        CancellationToken cancellationToken = default)
    {
        Validate(options);

        var results = new List<DriverCommandResult>();
        var fullPath = Path.GetFullPath(options.DriverPath);

        for (var i = 0; i < options.Repeat; i++)
        {
            if (options.ReplaceExistingService)
            {
                results.Add(await RunScAsync(["stop", options.ServiceName], cancellationToken, allowFailure: true));
                results.Add(await RunScAsync(["delete", options.ServiceName], cancellationToken, allowFailure: true));
            }

            results.Add(await RunScAsync(["create", options.ServiceName, "type=", "kernel", "binPath=", fullPath, "start=", "demand"], cancellationToken));
            results.Add(await RunScAsync(["start", options.ServiceName], cancellationToken));
            results.Add(await RunScAsync(["query", options.ServiceName], cancellationToken));
            results.Add(await RunScAsync(["stop", options.ServiceName], cancellationToken, allowFailure: true));
            results.Add(await RunScAsync(["delete", options.ServiceName], cancellationToken, allowFailure: true));
        }

        return results;
    }

    private static void Validate(DriverLoadUnloadOptions options)
    {
        if (!options.ConfirmKernelCode || !options.ConfirmDedicatedTestMachine)
        {
            throw new InvalidOperationException("Driver load/unload requires both explicit kernel-code safety confirmations.");
        }

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Driver load/unload is Windows-only.");
        }

        if (options.Repeat < 1 || options.Repeat > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(options.Repeat), "Repeat must be between 1 and 100.");
        }

        if (string.IsNullOrWhiteSpace(options.ServiceName) || options.ServiceName.Any(ch => !char.IsLetterOrDigit(ch) && ch != '_' && ch != '-'))
        {
            throw new ArgumentException("Service name must be alphanumeric with optional dash or underscore.", nameof(options.ServiceName));
        }

        if (!File.Exists(options.DriverPath))
        {
            throw new FileNotFoundException("Signed test driver was not found.", options.DriverPath);
        }
    }

    private static async Task<DriverCommandResult> RunScAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken,
        bool allowFailure = false)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "sc.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            psi.ArgumentList.Add(argument);
        }

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Unable to start sc.exe.");
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        var result = new DriverCommandResult(
            process.ExitCode == 0 || allowFailure,
            process.ExitCode,
            await outputTask,
            await errorTask);

        if (!result.Success)
        {
            throw new InvalidOperationException($"sc.exe {string.Join(' ', arguments)} failed with exit code {process.ExitCode}.");
        }

        return result;
    }
}

