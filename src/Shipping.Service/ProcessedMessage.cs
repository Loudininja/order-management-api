namespace Shipping.Service;

public sealed record ProcessedMessage(Guid Id, DateTimeOffset ProcessedAt);
