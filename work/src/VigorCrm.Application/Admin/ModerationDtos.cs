namespace VigorCrm.Application.Admin;

public record LockGroupRequest(string Reason);
public record LockInteractionRequest(string Reason);
public record CloseChatSessionRequest(string Reason);
