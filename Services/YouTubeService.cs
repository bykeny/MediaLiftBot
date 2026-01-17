using System.Diagnostics;
using System.Text.RegularExpressions;
using MediaLiftBot.Models;

namespace MediaLiftBot.Services;

public static partial class YouTubeService
{
    [GeneratedRegex(@"\[download\]\s+(\d+\.?\d*)%(?:\s+of\s+~?([\d.]+\w+))?(?:\s+at\s+([\d.]+\w+/s))?(?:\s+ETA\s+([\d:]+))?")]
    private static partial Regex ProgressRegex();

    public static async Task<string> DownloadMp3Async(
        string url,
        long chatId,
        IProgress<DownloadProgress>? progress,
        CancellationToken ct)
    {
        // Create user-specific download folder to support concurrent downloads
        var downloadFolder = Path.Combine("downloads", chatId.ToString());
        Directory.CreateDirectory(downloadFolder);

        var outputTemplate = $"{downloadFolder}/%(title)s.%(ext)s";

        var args =
            $"-x --audio-format mp3 " +
            $"--embed-metadata " +
            $"--embed-thumbnail " +
            $"--ffmpeg-location tools " +
            $"--no-playlist " +
            $"--newline " +  // Force progress on new lines for easier parsing
            $"\"{url}\" -o \"{outputTemplate}\"";

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "tools/yt-dlp.exe",
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        var lastReportedPercentage = -1;

        // Capture stdout for progress tracking
        process.OutputDataReceived += (sender, e) =>
        {
            if (string.IsNullOrEmpty(e.Data))
                return;

            try
            {
                var match = ProgressRegex().Match(e.Data);
                if (match.Success)
                {
                    var percentage = (int)Math.Floor(double.Parse(match.Groups[1].Value));
                    
                    // Only report if percentage changed by at least 3% or reached 100%
                    if (percentage == 100 || percentage - lastReportedPercentage >= 3)
                    {
                        lastReportedPercentage = percentage;
                        
                        var progressInfo = new DownloadProgress
                        {
                            Percentage = percentage,
                            FileSize = match.Groups[2].Success ? match.Groups[2].Value : null,
                            Speed = match.Groups[3].Success ? match.Groups[3].Value : null,
                            Eta = match.Groups[4].Success ? match.Groups[4].Value : null
                        };
                        
                        progress?.Report(progressInfo);
                    }
                }
            }
            catch
            {
                // Ignore parsing errors
            }
        };

        // Capture stderr for error reporting
        var errorOutput = new System.Text.StringBuilder();
        process.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
                errorOutput.AppendLine(e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(ct);

        if (process.ExitCode != 0)
        {
            var error = errorOutput.ToString();
            throw new Exception(string.IsNullOrEmpty(error) 
                ? "Download failed with unknown error." 
                : $"Download failed: {error.Trim()}");
        }

        var files = Directory
            .GetFiles(downloadFolder, "*.mp3")
            .OrderByDescending(File.GetCreationTimeUtc)
            .ToArray();

        if (files.Length == 0)
            throw new Exception("Audio extraction failed - no MP3 file found.");

        return files[0];
    }

    public static void CleanupUserFolder(long chatId)
    {
        var downloadFolder = Path.Combine("downloads", chatId.ToString());
        if (Directory.Exists(downloadFolder))
        {
            try
            {
                Directory.Delete(downloadFolder, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}