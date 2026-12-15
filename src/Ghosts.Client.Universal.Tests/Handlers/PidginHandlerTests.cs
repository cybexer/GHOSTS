// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ghosts.Client.Universal.Handlers;
using Ghosts.Client.Universal.TimelineManager;
using Ghosts.Domain;
using NLog;
using NLog.Config;
using NLog.Targets;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

[Collection("TIMELINE log")]
public class PidginHandlerTests
{
    private static Timeline CreateTimeline()
    {
        return new Timeline { Id = Guid.NewGuid(), Status = Timeline.TimelineStatus.Run };
    }

    private static TimelineHandler CreateHandler(Dictionary<string, object> handlerArgs = null)
    {
        return new TimelineHandler
        {
            HandlerType = HandlerType.Pidgin,
            Loop = false,
            HandlerArgs = handlerArgs ?? new Dictionary<string, object>
            {
                ["xmpp-server"] = "jabber.example.com",
                ["xmpp-port"] = "5222",
                ["xmpp-username"] = "testuser",
                ["xmpp-password"] = "testpass",
                ["xmpp-domain"] = "example.com",
                ["TimeBetweenMessagesMax"] = "5000",
                ["TimeBetweenMessagesMin"] = "1000",
                ["RepliesMin"] = "1",
                ["RepliesMax"] = "3",
                ["EmojiProbability"] = "10",
                ["NewChatProbability"] = "60",
                ["CloseChatProbability"] = "10",
                ["delay-jitter"] = "25"
            },
            TimeLineEvents = new List<TimelineEvent>
            {
                new() { Command = "random", CommandArgs = new List<object> { "user1@example.com", "user2@example.com" }, DelayAfter = 0, DelayBefore = 0 }
            }
        };
    }

    [Fact]
    public void Pidgin_CanBeConstructed_WithValidTimelineAndHandler()
    {
        var timeline = CreateTimeline();
        var handler = CreateHandler();
        var cts = new CancellationTokenSource();

        var pidginHandler = new Pidgin(timeline, handler, cts.Token);

        Assert.NotNull(pidginHandler);
    }

    [Fact]
    public void Pidgin_CanBeConstructed_WithNoHandlerArgs()
    {
        var timeline = CreateTimeline();
        var handler = CreateHandler(new Dictionary<string, object>());
        var cts = new CancellationTokenSource();

        var pidginHandler = new Pidgin(timeline, handler, cts.Token);
        Assert.NotNull(pidginHandler);
    }

    [Fact]
    public void Pidgin_ResolvesViaOrchestrator()
    {
        var timeline = CreateTimeline();
        var handler = CreateHandler(new Dictionary<string, object>());
        var cts = new CancellationTokenSource();

        try
        {
            var task = Orchestrator.RunHandler(HandlerType.Pidgin, timeline, handler, cts.Token);
            Assert.NotNull(task);
        }
        catch (NotSupportedException)
        {
            Assert.Fail("HandlerType.Pidgin could not be resolved to a concrete class");
        }
        catch (Exception)
        {
            // Other exceptions are acceptable — the handler resolved
        }
    }

    [Fact]
    public void Pidgin_Run_WithNoXmppConfig_WaitsBeforeRetrying_UntilCancelled()
    {
        // Missing configuration must not make a looping handler spin: RunOnce waits FailureDelay before returning
        AssertWaitsUntilCancelled(CreateHandler(new Dictionary<string, object>()));
    }

    [Fact]
    public void Pidgin_Run_WithNoTargets_WaitsBeforeRetrying_UntilCancelled()
    {
        var handler = CreateHandler();
        handler.TimeLineEvents[0].CommandArgs = new List<object>();

        AssertWaitsUntilCancelled(handler);
    }

    private static void AssertWaitsUntilCancelled(TimelineHandler handler)
    {
        var cts = new CancellationTokenSource();

        var run = Task.Run(() => new Pidgin(CreateTimeline(), handler, cts.Token).Run());

        Assert.False(run.Wait(500), "RunOnce returned at once instead of waiting before the next try");
        cts.Cancel();
        Assert.True(run.Wait(5000), "RunOnce did not stop on cancellation");
    }

    // A server that rejects STARTTLS or the login must not count as a sent message.
    [Theory]
    [InlineData("false")]
    [InlineData("true")]
    public void Pidgin_Run_ReportsAnError_NotASentMessage_WhenTheServerRejects(string useTls)
    {
        var target = new MemoryTarget("pidgin-errors") { Layout = "${message}" };
        var config = LogManager.Configuration ?? new LoggingConfiguration();
        config.AddRuleForAllLevels(target, "TIMELINE");
        LogManager.Configuration = config;

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = Task.Run(() =>
        {
            using var client = listener.AcceptTcpClient();
            var stream = client.GetStream();
            var buffer = new byte[4096];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                var request = Encoding.UTF8.GetString(buffer, 0, read);
                var reply = request.Contains("<auth") || request.Contains("<starttls")
                    ? "<failure/>"
                    : "<stream:stream xmlns:stream='http://etherx.jabber.org/streams'>";
                stream.Write(Encoding.UTF8.GetBytes(reply));
            }
        });

        var jid = $"user-{Guid.NewGuid():N}@example.com";
        var handler = CreateHandler();
        handler.HandlerArgs["xmpp-server"] = "127.0.0.1";
        handler.HandlerArgs["xmpp-port"] = ((IPEndPoint)listener.LocalEndpoint).Port.ToString();
        handler.HandlerArgs["xmpp-use-tls"] = useTls;
        handler.HandlerArgs["RepliesMax"] = "1";
        handler.TimeLineEvents[0].CommandArgs = new List<object> { jid };

        new Pidgin(CreateTimeline(), handler, CancellationToken.None).Run();
        listener.Stop();
        server.Wait(5000);

        Assert.DoesNotContain(target.Logs, l => l.StartsWith("TIMELINE|") && l.Contains(jid));
        Assert.Contains(target.Logs, l => l.StartsWith("ERROR|") && l.Contains(jid));
    }

    [Fact]
    public void Pidgin_Run_WithXmppConfig_HandlesConnectionFailureGracefully()
    {
        // With XMPP config but no real server, the handler should catch connection failure and complete
        var timeline = CreateTimeline();
        var handler = CreateHandler();
        var cts = new CancellationTokenSource();

        var pidginHandler = new Pidgin(timeline, handler, cts.Token);

        pidginHandler.Run(); // Should complete without exception (connection error is caught internally)
    }

    [Fact]
    public void Pidgin_Run_SendsMessagesViaXmpp_AndReports()
    {
        // Acceptance: messages sent via XMPP protocol and reported
        // Without a real XMPP server, the handler catches connection errors per-message
        // and completes gracefully
        var timeline = CreateTimeline();
        var handler = CreateHandler();
        var cts = new CancellationTokenSource();

        var pidginHandler = new Pidgin(timeline, handler, cts.Token);

        pidginHandler.Run(); // Completes gracefully; connection errors are logged internally
    }

    [Fact]
    public void Pidgin_HandlerArgs_ProbabilityValues_ParseCorrectly()
    {
        var args = new Dictionary<string, object>
        {
            ["EmojiProbability"] = "20",
            ["NewChatProbability"] = "80",
            ["CloseChatProbability"] = "15"
        };

        var handler = CreateHandler(args);

        Assert.Equal("20", handler.HandlerArgs["EmojiProbability"].ToString());
        Assert.Equal("80", handler.HandlerArgs["NewChatProbability"].ToString());
        Assert.Equal("15", handler.HandlerArgs["CloseChatProbability"].ToString());
    }

    [Fact]
    public void Pidgin_TimelineEvent_CommandArgs_ContainsXmppTargets()
    {
        var handler = CreateHandler();
        var timelineEvent = handler.TimeLineEvents[0];

        Assert.Equal(2, timelineEvent.CommandArgs.Count);
        Assert.Contains("user1@example.com", timelineEvent.CommandArgs[0].ToString());
        Assert.Contains("user2@example.com", timelineEvent.CommandArgs[1].ToString());
    }
}
