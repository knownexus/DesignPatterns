// Middleware order in Program.cs matters!
app.UseExceptionHandler();
app.UseAuthentication();  // must be before UseAuthorization
app.UseAuthorization();