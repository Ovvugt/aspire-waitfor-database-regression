using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection was not set.");

Console.WriteLine($"[worker] starting at {DateTime.Now:HH:mm:ss.fff}");

var sw = Stopwatch.StartNew();
try
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();
    await using var cmd = connection.CreateCommand();
    cmd.CommandText = "SELECT 1";
    var result = await cmd.ExecuteScalarAsync();
    sw.Stop();
    Console.WriteLine($"[worker] ✓ SELECT 1 = {result} in {sw.ElapsedMilliseconds}ms");
}
catch (Exception ex)
{
    sw.Stop();
    Console.Error.WriteLine($"[worker] ✗ first connection failed after {sw.ElapsedMilliseconds}ms");
    Console.Error.WriteLine(ex);
    Environment.Exit(1);
}
