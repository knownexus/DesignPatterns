// EF Core migration — add OutboxMessages table
public class AddOutboxMessages : Migration
{
    protected override void Up(MigrationBuilder mb)
    {
        mb.CreateTable("OutboxMessages", t => new
        {
            Id             = t.Column<Guid>(nullable: false),
            Type           = t.Column<string>(maxLength: 500),
            Content        = t.Column<string>(),
            CreatedAtUtc   = t.Column<DateTime>(),
            ProcessedAtUtc = t.Column<DateTime>(nullable: true),
            Error          = t.Column<string>(nullable: true),
            RetryCount     = t.Column<int>(defaultValue: 0)
        }, constraints: t => t.PrimaryKey("PK_OutboxMessages", x => x.Id));

        mb.CreateIndex("IX_OutboxMessages_ProcessedAt",
            "OutboxMessages", "ProcessedAtUtc");
    }
}