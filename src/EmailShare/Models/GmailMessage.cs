namespace EmailShare.Models;

public sealed class GmailMessage
{
    public required string ToAddress { get; init; }

    public required string ToName { get; init; }

    public required string Subject { get; init; }

    public required string Body { get; init; }

    public byte[]? AttachmentPng { get; init; }

    public string? AttachmentName { get; init; }
}
