using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using MediaLiftBot.Services;

namespace MediaLiftBot.Handlers;

public sealed class BotUpdateHandler : IUpdateHandler
{
    public async Task HandleUpdateAsync(
        ITelegramBotClient bot,
        Update update,
        CancellationToken ct)
    {
        if (update.Type != UpdateType.Message)
            return;

        var message = update.Message;
        if (message?.Text == null)
            return;

        if (message.Text == "/start")
        {
            await bot.SendMessage(
                chatId: message.Chat.Id,
                text:
@"Send me a YouTube link.
I will extract the audio and return an MP3 file.

⚠️ Personal use only.",
                cancellationToken: ct
            );
            return;
        }

        if (!message.Text.StartsWith("http"))
            return;

        await bot.SendMessage(
            message.Chat.Id,
            "Downloading audio… please wait.",
            cancellationToken: ct
        );

        string? filePath = null;

        try
        {
            filePath = await YouTubeService.DownloadMp3Async(
                message.Text,
                ct
            );

            var fileInfo = new FileInfo(filePath);

            if (fileInfo.Length > 50_000_000)
                throw new Exception("File too large for Telegram.");

            await using var stream = File.OpenRead(filePath);

            await bot.SendDocument(
                chatId: message.Chat.Id,
                document: InputFile.FromStream(stream, fileInfo.Name),
                cancellationToken: ct
            );
        }
        catch (Exception ex)
        {
            await bot.SendMessage(
                message.Chat.Id,
                $"Error: {ex.Message}",
                cancellationToken: ct
            );
        }
        finally
        {
            if (filePath != null && File.Exists(filePath))
                File.Delete(filePath);
        }
    }

    public Task HandleErrorAsync(
        ITelegramBotClient bot,
        Exception exception,
        HandleErrorSource source,
        CancellationToken ct)
    {
        Console.WriteLine($"Telegram error ({source}): {exception}");
        return Task.CompletedTask;
    }
}
