// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ghosts.Client.Universal.Handlers;
using Ghosts.Client.Universal.Infrastructure;
using Ghosts.Domain;
using Moq;
using Newtonsoft.Json;
using Renci.SshNet.Sftp;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class SftpHandlerTests
{
    private static Timeline CreateTimeline()
    {
        return new Timeline { Id = Guid.NewGuid(), Status = Timeline.TimelineStatus.Run };
    }

    private static TimelineHandler CreateHandler(Dictionary<string, object> handlerArgs = null)
    {
        return new TimelineHandler
        {
            HandlerType = HandlerType.Sftp,
            Loop = false,
            HandlerArgs = handlerArgs ?? new Dictionary<string, object>
            {
                ["Credentials"] = JsonConvert.SerializeObject(new { Credentials = new Dictionary<string, object> { ["test"] = new { Username = "user", Password = "pass" } } })
            },
            TimeLineEvents = new List<TimelineEvent>
            {
                new() { Command = "random", CommandArgs = new List<object> { "192.168.1.1|test|get file.txt" }, DelayAfter = 0, DelayBefore = 0 }
            }
        };
    }

    [Fact]
    public void Sftp_CanBeConstructed_WithValidTimelineAndHandler()
    {
        var timeline = CreateTimeline();
        var handler = CreateHandler();
        var cts = new CancellationTokenSource();

        var sftpHandler = new Sftp(timeline, handler, cts.Token);

        Assert.NotNull(sftpHandler);
    }

    [Fact]
    public void Sftp_CanBeConstructed_WithNoCredentials()
    {
        var timeline = CreateTimeline();
        var handler = CreateHandler(new Dictionary<string, object>());
        var cts = new CancellationTokenSource();

        var sftpHandler = new Sftp(timeline, handler, cts.Token);
        Assert.NotNull(sftpHandler);
    }

    [Fact]
    public void Sftp_Run_WithNoCredentials_WaitsBeforeRetrying_UntilCancelled()
    {
        // Missing credentials must not make a looping handler spin: RunOnce waits FailureDelay before returning
        var handler = CreateHandler(new Dictionary<string, object>());
        var cts = new CancellationTokenSource();

        var run = Task.Run(() => new Sftp(CreateTimeline(), handler, cts.Token).Run());

        Assert.False(run.Wait(500), "RunOnce returned at once instead of waiting before the next try");
        cts.Cancel();
        Assert.True(run.Wait(5000), "RunOnce did not stop on cancellation");
    }

    [Fact]
    public void Sftp_Run_WaitsDelayAfterOncePerEvent()
    {
        var handler = CreateHandler();
        handler.TimeLineEvents = new List<TimelineEvent> { new() { Command = "random", CommandArgs = new List<object> { "" }, DelayAfter = 1000, DelayBefore = 0 } };

        var watch = Stopwatch.StartNew();
        new Sftp(CreateTimeline(), handler, CancellationToken.None).Run();

        Assert.InRange(watch.ElapsedMilliseconds, 1000, 1900);
    }

    [Fact]
    public void Sftp_Run_WithCredentials_FailsOnConnection()
    {
        // When credentials are supplied but the host is unreachable,
        // the handler catches the connection exception and continues
        var timeline = CreateTimeline();
        var handler = CreateHandler();
        var cts = new CancellationTokenSource();

        var sftpHandler = new Sftp(timeline, handler, cts.Token);

        sftpHandler.Run();
    }

    [Fact]
    public void Sftp_RemoteDir_PicksOneOfTheDirectories()
    {
        var dir = new Mock<ISftpFile>();
        dir.Setup(f => f.IsDirectory).Returns(true);
        var files = Enumerable.Range(0, 5).Select(_ => new Mock<ISftpFile>()).ToList();
        files.ForEach(f => f.Setup(x => x.IsRegularFile).Returns(true));
        var listing = files.Select(f => f.Object).Append(dir.Object).ToList();

        for (var i = 0; i < 50; i++)
        {
            Assert.Same(dir.Object, SftpSupport.PickRemoteDir(listing));
        }
    }
}
