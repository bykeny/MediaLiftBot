using System.Diagnostics;

namespace MediaLiftBot.Services;

public static class YouTubeService
{
    public static async Task<string> DownloadMp3Async(
        string url,
        CancellationToken ct)
    {
        Directory.CreateDirectory("downloads");

        // Force deterministic output name
        var outputTemplate = "downloads/%(title)s.%(ext)s";

        var args =
            $"-x --audio-format mp3 " +
            $"--ffmpeg-location tools " +
            $"--no-playlist " +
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

        process.Start();
        await process.WaitForExitAsync(ct);

        var files = Directory
            .GetFiles("downloads", "*.mp3")
            .OrderByDescending(File.GetCreationTimeUtc)
            .ToArray();

        if (files.Length == 0)
            throw new Exception("Audio extraction failed.");

        return files[0];
    }
}