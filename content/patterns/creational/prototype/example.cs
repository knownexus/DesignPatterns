// ====================================================
// MODERN: C# Records — built-in prototype
// 'with' creates a new record with specified changes
// ====================================================
public sealed record QueryOptions(
    int     PageNumber  = 1,
    int     PageSize    = 20,
    string? SortBy      = null,
    bool    Ascending   = true,
    string? SearchTerm  = null)
{
    public static readonly QueryOptions Default = new();
}

var defaults  = QueryOptions.Default;
var page2     = defaults  with { PageNumber = 2 };
var sorted    = defaults  with { SortBy = "Name", Ascending = false };
var searching = defaults  with { SearchTerm = "laptop", PageSize = 10 };

// ====================================================
// CLASSIC: Deep clone for mutable objects
// ====================================================
public sealed class ReportConfiguration : ICloneable
{
    public string                    Title    { get; set; } = string.Empty;
    public List<string>              Columns  { get; set; } = [];
    public Dictionary<string, string> Filters { get; set; } = [];
    public ReportFormat              Format   { get; set; } = ReportFormat.Pdf;

    public ReportConfiguration DeepClone() => new()
    {
        Title   = Title,
        Columns = new List<string>(Columns),
        Filters = new Dictionary<string, string>(Filters),
        Format  = Format
    };

    public object Clone() => DeepClone();
}

// Template pattern — start from a pre-configured clone
var monthlyTemplate = new ReportConfiguration
{
    Title   = "Monthly Report",
    Columns = ["Date", "Revenue", "Units"],
    Format  = ReportFormat.Pdf
};

var januaryReport   = monthlyTemplate.DeepClone();
januaryReport.Title = "January 2025 Sales";
januaryReport.Filters["Month"] = "2025-01";