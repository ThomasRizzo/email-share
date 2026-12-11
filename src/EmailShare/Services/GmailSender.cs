using System.Net.Sockets;
using EmailShare.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EmailShare.Services;

public enum GmailFailureKind
{
    Authentication,
    Network,
    Other
}

public sealed class GmailSendException : Exception
{
    public GmailSendException(GmailFailureKind kind, string userMessage, Exception? inner = null)
        : base(userMessage, inner)
    {
        Kind = kind;
        UserMessage = userMessage;
    }

    public GmailFailureKind Kind { get; }

    public string UserMessage { get; }
}

public interface IGmailSender
{
    Task SendAsync(GmailMessage message, string fromAddress, string appPassword, CancellationToken cancellationToken);
}

public sealed class GmailSender : IGmailSender
{
    private readonly IAppLog _log;

    public GmailSender(IAppLog? log = null)
    {
        _log = log ?? NullAppLog.Instance;
    }

    public async Task SendAsync(
        GmailMessage message,
        string fromAddress,
        string appPassword,
        CancellationToken cancellationToken)
    {
        var password = SettingsStore.StripPassword(appPassword);
        var from = fromAddress.Trim();
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(WindowsUser.DisplayName(), from));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress.Trim()));
        mime.Subject = message.Subject;

        var builder = new BodyBuilder { TextBody = message.Body };
        if (message.AttachmentPng is { Length: > 0 })
        {
            builder.Attachments.Add(
                message.AttachmentName ?? "screen.png",
                message.AttachmentPng,
                new ContentType("image", "png"));
        }

        mime.Body = builder.ToMessageBody();

        using var client = new SmtpClient { Timeout = 30_000 };
        try
        {
            await client.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls, cancellationToken)
                .ConfigureAwait(false);
            await client.AuthenticateAsync(from, password, cancellationToken).ConfigureAwait(false);
            await client.SendAsync(new SmtpSendRequest(mime), cancellationToken).ConfigureAwait(false);
            await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsAuthentication(ex))
        {
            _log.Error("Gmail refused the password", ex, password);
            throw new GmailSendException(
                GmailFailureKind.Authentication,
                "Gmail refused the password. In Settings, create a new app password and paste it again.",
                ex);
        }
        catch (Exception ex) when (IsNetwork(ex))
        {
            _log.Error("Gmail send could not connect", ex, password);
            throw new GmailSendException(
                GmailFailureKind.Network,
                "No internet connection. Try again in a moment.",
                ex);
        }
        catch (Exception ex)
        {
            _log.Error("Gmail send failed", ex, password);
            throw new GmailSendException(
                GmailFailureKind.Other,
                "The email did not send. Ask a family member to open Settings and send a test email.",
                ex);
        }
    }

    private static bool IsAuthentication(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is AuthenticationException)
                return true;

            if (current is SmtpCommandException smtp)
            {
                if (smtp.StatusCode is SmtpStatusCode.AuthenticationInvalidCredentials
                    or SmtpStatusCode.AuthenticationRequired
                    or SmtpStatusCode.AuthenticationMechanismTooWeak
                    or SmtpStatusCode.EncryptionRequiredForAuthenticationMechanism)
                    return true;
            }
        }

        return false;
    }

    private static bool IsNetwork(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SocketException or TimeoutException or SmtpProtocolException or IOException)
                return true;
        }

        return false;
    }
}
