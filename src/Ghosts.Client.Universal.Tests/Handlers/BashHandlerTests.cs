// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Ghosts.Client.Universal.Handlers;
using Ghosts.Domain;
using Ghosts.Domain.Code;
using Newtonsoft.Json;
using NLog;
using NLog.Config;
using NLog.Targets;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

[Collection("TIMELINE log")]
public class BashHandlerTests
{
    [Fact]
    public void Run_ReportsTheEventTrackableId()
    {
        var target = new MemoryTarget("bash-trackable") { Layout = "${message}" };
        var config = LogManager.Configuration ?? new LoggingConfiguration();
        config.AddRuleForAllLevels(target, "TIMELINE");
        LogManager.Configuration = config;

        var trackable = Guid.NewGuid().ToString();
        var handler = new TimelineHandler
        {
            HandlerType = HandlerType.Bash,
            Loop = false,
            HandlerArgs = new Dictionary<string, object>(),
            TimeLineEvents = new List<TimelineEvent>
            {
                new() { Command = "echo hi", CommandArgs = new List<object>(), TrackableId = trackable }
            }
        };

        new Bash(new Timeline { Id = Guid.NewGuid(), Status = Timeline.TimelineStatus.Run }, handler, CancellationToken.None).Run();

        var line = target.Logs.Single(l => l.Contains(trackable));
        var record = JsonConvert.DeserializeObject<TimeLineRecord>(line.Split('|', 3)[2]);

        Assert.Equal(trackable, record.TrackableId);
        Assert.Equal("echo hi", record.Command);
    }
}
