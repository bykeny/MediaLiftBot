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

        // Send initial progress message
        var progressMessage = await bot.SendMessage(
            message.Chat.Id,
            "Downloading... 0%",
            cancellationToken: ct
        );

        string? filePath = null;
        var lastUpdateTime = DateTime.UtcNow;

        try
        {
            // Create progress reporter with throttling
            var progressReporter = new Progress<MediaLiftBot.Models.DownloadProgress>(async progress =>
            {
                try
                {
                    var now = DateTime.UtcNow;
                    // Throttle updates: minimum 2 seconds between updates
                    if ((now - lastUpdateTime).TotalSeconds >= 2 || progress.Percentage == 100)
                    {
                        lastUpdateTime = now;
                        await bot.EditMessageText(
                            chatId: message.Chat.Id,
                            messageId: progressMessage.MessageId,
                            text: progress.ToString(),
                            cancellationToken: ct
                        );
                    }
                }
                catch (Exception ex)
                {
                    // Ignore Telegram API errors during progress updates
                    Console.WriteLine($"Progress update error: {ex.Message}");
                }
            });

            filePath = await YouTubeService.DownloadMp3Async(
                message.Text,
                message.Chat.Id,
                progressReporter,
                ct
            );

            var fileInfo = new FileInfo(filePath);

            if (fileInfo.Length > 50_000_000)
                throw new Exception("File too large for Telegram (max 50MB).");

            // Ensure final message shows completion
            try
            {
                await bot.EditMessageText(
                    chatId: message.Chat.Id,
                    messageId: progressMessage.MessageId,
                    text: "Download complete ✅\nSending file...",
                    cancellationToken: ct
                );
            }
            catch { /* Ignore */ }

            await using var stream = File.OpenRead(filePath);

            await bot.SendDocument(
                chatId: message.Chat.Id,
                document: InputFile.FromStream(stream, fileInfo.Name),
                cancellationToken: ct
            );

            // Delete the progress message after successful send
            try
            {
                await bot.DeleteMessage(
                    chatId: message.Chat.Id,
                    messageId: progressMessage.MessageId,
                    cancellationToken: ct
                );
            }
            catch { /* Ignore if deletion fails */ }
        }
        catch (Exception ex)
        {
            // Update progress message to show error
            try
            {
                await bot.EditMessageText(
                    chatId: message.Chat.Id,
                    messageId: progressMessage.MessageId,
                    text: $"❌ Error: {ex.Message}",
                    cancellationToken: ct
                );
            }
            catch
            {
                // If edit fails, send new error message
                await bot.SendMessage(
                    message.Chat.Id,
                    $"❌ Error: {ex.Message}",
                    cancellationToken: ct
                );
            }
        }
        finally
        {
            // Clean up downloaded file
            if (filePath != null && File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                }
                catch { /* Ignore cleanup errors */ }
            }

            // Clean up user's download folder
            YouTubeService.CleanupUserFolder(message.Chat.Id);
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
