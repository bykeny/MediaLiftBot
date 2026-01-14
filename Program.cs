using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types.Enums;
using MediaLiftBot.Handlers;

class Program
{
    static async Task Main()
    {
        var token = Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN");

        if (string.IsNullOrEmpty(token))
        {
            throw new Exception("TELEGRAM_BOT_TOKEN is not set in environment variables.");
        }

        var bot = new TelegramBotClient(token);

        var me = await bot.GetMe(CancellationToken.None);
        Console.WriteLine($"MediaLiftBot started as @{me.Username}");

        using var cts = new CancellationTokenSource();

        bot.StartReceiving(
            updateHandler: new BotUpdateHandler(),
            receiverOptions: new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>()
            },
            cancellationToken: cts.Token
        );

        Console.WriteLine("Press ENTER to stop.");
        Console.ReadLine();
        cts.Cancel();
    }
}