# aspire-waitfor-database-regression

Minimal reproduction of an Aspire **13.2 / 13.3** regression: `WaitFor` no longer
waits for an upstream resource's Healthy state when the dependent project
attaches an `OnBeforeResourceStarted` hook that mutates the resource's state via
`ResourceNotificationService.PublishUpdateAsync`. The worker fires the moment
the upstream resource reaches `Running` and any startup-time connection to it
hits the engine's warmup window.

Full bug report: [`ASPIRE_ISSUE.md`](ASPIRE_ISSUE.md).

## Repro

```
git clone https://github.com/Ovvugt/aspire-waitfor-database-regression
cd aspire-waitfor-database-regression
dotnet run --project AppHost
```

Requires Docker (for the SQL Server container).

## Three bisect modes

`AppHost/Program.cs` has a `Mode` constant that toggles between:

| Mode | Hook | 13.3.0 result |
|---|---|---|
| 0 | no hook | ✅ wait gates Healthy correctly |
| 1 (default) | publishes a custom `ResourceStateSnapshot` | ❌ Healthy gate skipped; worker hits pre-login error |
| 2 | publishes identity (`s => s`) | ✅ no state change, no regression |

The trigger is any *state mutation* from the hook. Identity transforms (Mode 2)
and not attaching the hook at all (Mode 0) both produce the correct behaviour.

On **Aspire 13.1.0** all three modes pass.

## Switching Aspire versions

Two places: `Directory.Packages.props` (the `Aspire.Hosting.*` package versions)
and `AppHost/AppHost.csproj` (the `Aspire.AppHost.Sdk/x.y.z` SDK reference).

## Expected output on 13.1.0 (any mode) / 13.3.0 (modes 0, 2)

```
Waiting for resource 'sql' to enter the 'Running' state.
Waiting for resource 'db' to enter the 'Running' state.
Waiting for resource 'sql' to become healthy.
Waiting for resource 'db' to become healthy.
Waiting for resource ready to execute for 'sql'.
Waiting for resource ready to execute for 'db'.
Finished waiting for resource 'sql'.
Finished waiting for resource 'db'.
[worker] ✓ SELECT 1 = 1 in 312ms
```

## Actual output on 13.3.0, mode 1

```
Waiting for resource 'sql' to enter the 'Running' state.
Waiting for resource 'db' to enter the 'Running' state.
[worker] ✗ first connection failed after 1132ms
Microsoft.Data.SqlClient.SqlException: A connection was successfully established
with the server, but then an error occurred during the pre-login handshake.
```

The `to become healthy` / `ready to execute` / `Finished waiting` stages never fire.
