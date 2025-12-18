namespace VigorCrm.Application.Chat;

public record StartSessionRequest(string Channel); // "web" par défaut
public record ChatMessageRequest(string Text);
public record ChatSessionDto(Guid Id, string Channel, bool IsClosed, DateTime CreatedAt);
public record ChatMessageDto(Guid Id, string SenderType, string? SenderId, string Text, DateTime CreatedAt);
public record ChatTurnDto(ChatMessageDto UserMessage, ChatMessageDto BotMessage);
