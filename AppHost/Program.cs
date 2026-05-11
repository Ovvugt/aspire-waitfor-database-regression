using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;

var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql").WithHostPort(10001);
var db = sql.AddDatabase("db");

var worker = builder.AddProject<Projects.Worker>("worker")
    .WithReference(db, "DefaultConnection")
    .WaitFor(db);

// Bisect modes. Default reproduces the bug on Aspire 13.3.0.
// On 13.1.0 all three modes work — the worker waits until SQL is Healthy.
//
//   0  no hook                           OK  WaitFor → Healthy gate holds
//   1  hook mutates state                BUG Healthy gate is skipped; worker
//                                            fires while SQL is still in
//                                            pre-login warmup
//   2  hook publishes identity (s => s)  OK  no state change, no regression
const int Mode = 1;

switch (Mode)
{
    case 1:
        worker.OnBeforeResourceStarted(async (resource, evt, ct) =>
        {
            var notifications = evt.Services.GetRequiredService<ResourceNotificationService>();
            await notifications.PublishUpdateAsync(resource,
                s => s with { State = new ResourceStateSnapshot("Waiting for databases...", KnownResourceStateStyles.Info) });
        });
        break;

    case 2:
        worker.OnBeforeResourceStarted(async (resource, evt, ct) =>
        {
            var notifications = evt.Services.GetRequiredService<ResourceNotificationService>();
            await notifications.PublishUpdateAsync(resource, s => s);
        });
        break;
}

builder.Build().Run();
