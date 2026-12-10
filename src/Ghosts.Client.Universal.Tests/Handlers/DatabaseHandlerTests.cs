// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ghosts.Client.Universal.Handlers;
using Ghosts.Domain;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class DatabaseHandlerTests
{
    // Valid targets with no events: RunOnce parses the HandlerArgs and opens no connection.
    private static Database CreateDatabase(Dictionary<string, object> handlerArgs, CancellationToken token = default)
    {
        var handler = new TimelineHandler
        {
            HandlerType = HandlerType.Database,
            Loop = false,
            HandlerArgs = handlerArgs,
            TimeLineEvents = new List<TimelineEvent>()
        };
        return new Database(new Timeline { Id = Guid.NewGuid(), Status = Timeline.TimelineStatus.Run }, handler, token);
    }

    private static Dictionary<string, object> WithTargets(Dictionary<string, object> args)
    {
        args["DatabaseTargets"] = "{\"Version\":\"1.0\",\"Data\":{}}";
        return args;
    }

    [Fact]
    public void Run_QueryProbability_UsesItsOwnValue()
    {
        var db = CreateDatabase(WithTargets(new Dictionary<string, object> { ["delete-probability"] = "10", ["query-probability"] = "40" }));

        db.Run();

        Assert.Equal(40, db._queryProbability);
        Assert.Equal(10, db._deleteProbability);
    }

    [Fact]
    public void Run_QueryProbability_WithoutDeleteProbability_UsesItsOwnValue()
    {
        var db = CreateDatabase(WithTargets(new Dictionary<string, object> { ["query-probability"] = "40" }));

        db.Run();

        Assert.Equal(40, db._queryProbability);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("101")]
    public void Run_OutOfRangeProbabilities_FallBackToTheirDefaults(string value)
    {
        var db = CreateDatabase(WithTargets(new Dictionary<string, object>
        {
            ["insert-probability"] = value, ["delete-probability"] = value, ["query-probability"] = value
        }));

        db.Run();

        Assert.Equal(30, db._insertProbability);
        Assert.Equal(20, db._deleteProbability);
        Assert.Equal(50, db._queryProbability);
    }

    [Fact]
    public async Task RunOnce_WithoutDatabaseTargets_WaitsUntilCancelled()
    {
        // Loop false: Run() is a single RunOnce(), which must not return at once, or a looping handler spins.
        using var cts = new CancellationTokenSource();
        var db = CreateDatabase(new Dictionary<string, object>(), token: cts.Token);
        var run = Task.Run(db.Run);

        var finished = await Task.WhenAny(run, Task.Delay(500));
        Assert.NotSame(run, finished);

        cts.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(5));
    }
}
