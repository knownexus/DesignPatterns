using DesignPatterns.Web.Services;

namespace DesignPatterns.Web.Endpoints;

public static class PlaygroundEndpoints
{
    public static WebApplication MapPlaygroundEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/playground");

        // POST /api/playground/run
        // Body: { "code": "Console.WriteLine(\"Hello\");" }
        // Returns: CompileResult JSON
        api.MapPost("/run", async (
            RunRequest     request,
            CodeCompilerService compiler,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Code))
                return Results.BadRequest(new { error = "No code provided." });

            var result = await compiler.RunAsync(request.Code, ct);
            return Results.Ok(result);
        })
        .WithName("RunCode")
        .WithDescription("Compiles and executes a C# snippet. Returns stdout, errors, or runtime exceptions.")
        .Produces<CompileResult>();

        return app;
    }

    private sealed record RunRequest(string Code);
}
