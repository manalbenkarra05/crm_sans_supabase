namespace VigorCrm.Application.Common;

public record LockRequest(string? Reason);
public record LockStateDto(bool IsLocked, Guid? LockedBy, DateTime? LockedAt, string? LockReason);
