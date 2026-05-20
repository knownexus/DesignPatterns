// ====================================================
// FLUENT BUILDER — EmailMessage
// ====================================================
public sealed class EmailMessage
{
    public string                 From        { get; init; } = string.Empty;
    public IReadOnlyList<string>  To          { get; init; } = [];
    public IReadOnlyList<string>  Cc          { get; init; } = [];
    public string                 Subject     { get; init; } = string.Empty;
    public string                 Body        { get; init; } = string.Empty;
    public bool                   IsHtml      { get; init; }
    public Priority               Priority    { get; init; } = Priority.Normal;

    private EmailMessage() { }
    public static Builder Create() => new();

    public sealed class Builder
    {
        private string        _from    = string.Empty;
        private List<string>  _to      = [];
        private List<string>  _cc      = [];
        private string        _subject = string.Empty;
        private string        _body    = string.Empty;
        private bool          _isHtml;
        private Priority      _priority = Priority.Normal;

        public Builder From(string email)               { _from = email; return this; }
        public Builder To(string email)                 { _to.Add(email); return this; }
        public Builder To(IEnumerable<string> emails)   { _to.AddRange(emails); return this; }
        public Builder Cc(string email)                 { _cc.Add(email); return this; }
        public Builder Subject(string subj)             { _subject = subj; return this; }
        public Builder Body(string body, bool html = false) { _body = body; _isHtml = html; return this; }
        public Builder WithPriority(Priority p)         { _priority = p; return this; }

        public EmailMessage Build()
        {
            if (string.IsNullOrWhiteSpace(_from))    throw new InvalidOperationException("From required");
            if (_to.Count == 0)                      throw new InvalidOperationException("At least one To required");
            if (string.IsNullOrWhiteSpace(_subject)) throw new InvalidOperationException("Subject required");

            return new EmailMessage
            {
                From     = _from,
                To       = _to.AsReadOnly(),
                Cc       = _cc.AsReadOnly(),
                Subject  = _subject,
                Body     = _body,
                IsHtml   = _isHtml,
                Priority = _priority
            };
        }

        // Allow implicit conversion — Build() on assignment
        public static implicit operator EmailMessage(Builder b) => b.Build();
    }
}

// ====================================================
// TEST DATA BUILDER — Domain objects with defaults
// ====================================================
public sealed class CustomerBuilder
{
    private CustomerId    _id    = CustomerId.New();
    private string        _name  = "Test Customer";
    private Email         _email = Email.Trusted("test@example.com");
    private CustomerTier  _tier  = CustomerTier.Standard;

    public CustomerBuilder WithId(CustomerId id)     { _id    = id;    return this; }
    public CustomerBuilder WithName(string name)     { _name  = name;  return this; }
    public CustomerBuilder AsPremium()               { _tier  = CustomerTier.Premium; return this; }
    public CustomerBuilder AsVip()                   { _tier  = CustomerTier.Vip;     return this; }

    public Customer Build() => Customer.Register(_id, _name, _email);
}

// In tests:
var vipCustomer = new CustomerBuilder().AsVip().WithName("Jane Doe").Build();