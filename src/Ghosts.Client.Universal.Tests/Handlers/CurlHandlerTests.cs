// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ghosts.Client.Universal.Handlers;
using Ghosts.Domain;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class CurlHandlerTests
{
    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    // Runs the real curl against a local site where every page links to a new page on the same site.
    [Fact]
    public async Task Run_Stickiness100_FollowsExactlyTheChosenNumberOfLinks()
    {
        var port = FreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var requests = 0;
        _ = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = await listener.GetContextAsync(); }
                catch { return; }
                var n = Interlocked.Increment(ref requests);
                var body = Encoding.UTF8.GetBytes($"<html><body><a href=\"/page{n}\">next</a></body></html>");
                ctx.Response.ContentType = "text/html";
                await ctx.Response.OutputStream.WriteAsync(body);
                ctx.Response.Close();
            }
        });

        var handler = new TimelineHandler
        {
            HandlerType = HandlerType.Curl,
            Loop = false,
            // depth min 2, max 3: Random.Next(2, 3) always follows 2 links.
            HandlerArgs = new Dictionary<string, object> { ["stickiness"] = "100", ["stickiness-depth-min"] = "2", ["stickiness-depth-max"] = "3" },
            TimeLineEvents = new List<TimelineEvent>
            {
                new() { Command = $"http://127.0.0.1:{port}/", CommandArgs = new List<object>(), DelayAfter = 0, DelayBefore = 0 }
            }
        };
        using var cts = new CancellationTokenSource();
        var curl = new Curl(new Timeline { Id = Guid.NewGuid(), Status = Timeline.TimelineStatus.Run }, handler, cts.Token);

        var run = Task.Run(curl.Run);
        await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(10)));
        cts.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        listener.Stop();

        // The start page plus the 2 followed links.
        Assert.Equal(3, requests);
    }
}
