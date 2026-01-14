using MediaLiftBot.Models;

namespace MediaLiftBot.Services;

public static class UserSessionService
{
    private static readonly Dictionary<long, UserSession> Sessions = new();

    public static void Save(long chatId, string url)
    {
        Sessions[chatId] = new UserSession
        {
            ChatId = chatId,
            Url = url
        };
    }

    public static UserSession? Get(long chatId)
    {
        Sessions.TryGetValue(chatId, out var session);
        return session;
    }

    public static void Remove(long chatId)
    {
        Sessions.Remove(chatId);
    }
}