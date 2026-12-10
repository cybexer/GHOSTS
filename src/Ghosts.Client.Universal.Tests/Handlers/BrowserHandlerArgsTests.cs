// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ghosts.Client.Universal.Handlers;
using Ghosts.Domain;
using Ghosts.Domain.Code;
using Ghosts.Domain.Code.Helpers;
using Moq;
using OpenQA.Selenium;
using OpenQA.Selenium.Chromium;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class BrowserHandlerArgsTests
{
    private sealed class TestBrowser(Timeline timeline, TimelineHandler handler, CancellationToken token)
        : BaseBrowserHandler(timeline, handler, token)
    {
        protected override Task RunOnce() => Task.CompletedTask;
    }

    private static TimelineHandler CreateHandler(Dictionary<string, object> handlerArgs, string command = "browse")
    {
        return new TimelineHandler
        {
            HandlerType = HandlerType.BrowserChrome,
            HandlerArgs = handlerArgs,
            TimeLineEvents = new List<TimelineEvent>
            {
                new() { Command = command, CommandArgs = new List<object> { "http://example.com" }, DelayAfter = 0, DelayBefore = 0 }
            }
        };
    }

    private static Dictionary<string, object> ChromiumCapability(ChromiumOptions options, string name)
    {
        return (Dictionary<string, object>)options.ToCapabilities().GetCapability(name);
    }

    [Fact]
    public void ContainsKeyWithOption_MatchesJsonBooleanAndAnyCase()
    {
        Assert.True(new Dictionary<string, object> { ["isheadless"] = true }.ContainsKeyWithOption("isheadless", "true"));
        Assert.True(new Dictionary<string, object> { ["isheadless"] = "True" }.ContainsKeyWithOption("isheadless", "true"));
        Assert.False(new Dictionary<string, object> { ["isheadless"] = false }.ContainsKeyWithOption("isheadless", "true"));
        Assert.False(new Dictionary<string, object> { ["isheadless"] = null }.ContainsKeyWithOption("isheadless", "true"));
    }

    [Fact]
    public void ChromeGetOptions_JsonBooleanIsHeadless_AddsHeadless()
    {
        var options = BrowserChrome.GetOptions(CreateHandler(new Dictionary<string, object> { ["isheadless"] = true }));

        Assert.Contains("headless", options.Arguments);
    }

    [Fact]
    public void ChromeAndEdgeGetOptions_BlockScriptsAndImages_BlockThemInProfilePrefs()
    {
        var args = new Dictionary<string, object> { ["blockscripts"] = "true", ["blockimages"] = "true" };

        foreach (var (options, name) in new (ChromiumOptions, string)[]
                 {
                     (BrowserChrome.GetOptions(CreateHandler(args)), "goog:chromeOptions"),
                     (BrowserEdge.GetOptions(CreateHandler(args)), "ms:edgeOptions")
                 })
        {
            var prefs = (Dictionary<string, object>)ChromiumCapability(options, name)["prefs"];
            Assert.Equal(2, prefs["profile.managed_default_content_settings.javascript"]);
            Assert.Equal(2, prefs["profile.managed_default_content_settings.images"]);
        }
    }

    [Fact]
    public void ChromeAndEdgeGetOptions_UaString_SetsUserAgentArgument()
    {
        var args = new Dictionary<string, object> { ["ua-string"] = "Test/1.0" };

        Assert.Contains("--user-agent=Test/1.0", BrowserChrome.GetOptions(CreateHandler(args)).Arguments);
        Assert.Contains("--user-agent=Test/1.0", BrowserEdge.GetOptions(CreateHandler(args)).Arguments);
    }

    [Fact]
    public void ChromeGetOptions_StrictUaString_UsesAChromeUserAgent()
    {
        var options = BrowserChrome.GetOptions(CreateHandler(new Dictionary<string, object> { ["ua-string"] = "strict" }));

        Assert.Contains(options.Arguments, a => a.StartsWith("--user-agent="));
    }

    [Fact]
    public void UserAgentManager_GetBrowserSpecific_ReadsTheBrowsersFile()
    {
        foreach (var type in new[] { "chrome", "edge", "firefox" })
            Assert.NotNull(UserAgentManager.GetBrowserSpecific(type));
    }

    [Fact]
    public void ExecuteEvents_Random_RestartsAfterActionsBeforeRestartAndResetsTheCount()
    {
        var handler = CreateHandler(new Dictionary<string, object> { ["actions-before-restart"] = "2" }, "random");
        var navigation = new Mock<INavigation>();
        var driver = new Mock<IWebDriver>();
        driver.Setup(d => d.CurrentWindowHandle).Returns("window");
        driver.Setup(d => d.Navigate()).Returns(navigation.Object);
        var sut = new TestBrowser(new Timeline { Id = Guid.NewGuid() }, handler, CancellationToken.None) { Driver = driver.Object };

        Assert.Throws<Exception>(() => sut.ExecuteEvents(handler));
        Assert.Equal(3, navigation.Invocations.Count);

        Assert.Throws<Exception>(() => sut.ExecuteEvents(handler));
        Assert.Equal(6, navigation.Invocations.Count);
    }
}
