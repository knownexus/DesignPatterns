// ====================================================
// FACTORY METHOD — Notification creation
// ====================================================
public interface INotification
{
    Task SendAsync(string to, string body, CancellationToken ct = default);
}

// Products
public sealed class EmailNotification : INotification
{
    private readonly ISmtpClient _smtp;
    public EmailNotification(ISmtpClient smtp) => _smtp = smtp;
    public Task SendAsync(string to, string body, CancellationToken ct)
        => _smtp.SendAsync(to, "Notification", body, ct);
}

public sealed class SmsNotification : INotification
{
    private readonly ISmsClient _sms;
    public SmsNotification(ISmsClient sms) => _sms = sms;
    public Task SendAsync(string to, string body, CancellationToken ct)
        => _sms.SendAsync(to, body, ct);
}

// ====================================================
// MODERN: Keyed DI services (.NET 8)
// ====================================================
services.AddKeyedTransient<INotification, EmailNotification>("email");
services.AddKeyedTransient<INotification, SmsNotification>("sms");
services.AddKeyedTransient<INotification, PushNotification>("push");

// Dispatcher resolves by channel at runtime
public sealed class NotificationDispatcher
{
    private readonly IServiceProvider _sp;
    public NotificationDispatcher(IServiceProvider sp) => _sp = sp;

    public async Task NotifyAsync(string channel, string to, string msg, CancellationToken ct)
    {
        var notification = _sp.GetRequiredKeyedService<INotification>(channel);
        await notification.SendAsync(to, msg, ct);
    }
}

// ====================================================
// STATIC FACTORY METHOD — Expressive named constructors
// ====================================================
public sealed class Email
{
    private readonly string _value;
    private Email(string value) => _value = value;

    // Named constructors are self-documenting
    public static Result<Email> Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))       return Result.Failure<Email>("Email is required");
        if (!raw.Contains('@'))                   return Result.Failure<Email>("Email is invalid");
        if (raw.Length > 320)                     return Result.Failure<Email>("Email is too long");
        return Result.Success(new Email(raw.ToLowerInvariant().Trim()));
    }

    public static Email Trusted(string raw) => new(raw); // Skip validation for known-good values

    public override string ToString() => _value;
    public string Value              => _value;
}