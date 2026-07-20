namespace ChatApp.WebApi.Realtime;

public static class ChatGroupNames
{
    public static string ForConversation(Guid conversationId)
    {
        return $"conversation:{conversationId:N}";
    }
}
