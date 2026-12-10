// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System.Net;
using System.Net.Http.Json;
using Ghosts.Api.Controllers.Api;
using Microsoft.AspNetCore.Mvc;

namespace Ghosts.Api.Tests.Controllers;

/// <summary>The handler docs, as ISA's anonymous calls get them: None mode, no credentials.</summary>
[Collection(GhostsApi.Collection)]
public class DocsControllerTests
{
    [Fact]
    public async Task Handlers_ListsEverySlug_SortedWithoutTheExtension()
    {
        using var api = new GhostsApi([]);

        var slugs = await api.Client().GetFromJsonAsync<string[]>("/api/docs/handlers");

        Assert.Equal(31, slugs!.Length);
        Assert.Equal(slugs.Order(StringComparer.Ordinal), slugs);
        Assert.Contains("outlook", slugs);
        Assert.DoesNotContain(slugs, s => s.EndsWith(".md"));
    }

    [Theory]
    [InlineData("outlook")]
    [InlineData("OUTLOOK")]
    public async Task Handler_ReturnsTheMarkdown(string slug)
    {
        using var api = new GhostsApi([]);

        var response = await api.Client().GetAsync($"/api/docs/handlers/{slug}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/markdown", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType.CharSet);
        Assert.Contains("# Outlook Configuration", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("nosuchhandler")]
    [InlineData("outlook.md")]
    [InlineData("..%2Fappsettings")]
    [InlineData("..%2F..%2Fappsettings.json")]
    [InlineData("../../appsettings.json")]
    public async Task Handler_IsNotFound_ForAnythingButAListedSlug(string slug)
    {
        using var api = new GhostsApi([]);

        var response = await api.Client().GetAsync($"/api/docs/handlers/{slug}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("ConnectionStrings", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public void Handler_IsNotFound_ForAnEmptySlug() =>
        Assert.IsType<NotFoundResult>(new DocsController().Handler(""));
}
