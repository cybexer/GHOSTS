// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using System.IO;
using System.Linq;
using Ghosts.Api.Infrastructure.Auth;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace Ghosts.Api.Controllers.Api
{
    /// <summary>The handler docs (docs/core/handlers), served from the build output so closed ranges can read them.</summary>
    [Route("api/[controller]")]
    [ResponseCache(Duration = 300)]
    public class DocsController : Controller
    {
        private static readonly string HandlersPath = Path.Combine(AppContext.BaseDirectory, "docs", "handlers");

        private static string[] Slugs() =>
            Directory.GetFiles(HandlersPath, "*.md").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Gets the handler doc slugs, sorted: each a doc's file name without .md
        /// </summary>
        /// <returns>The slugs</returns>
        [SwaggerOperation("DocsGetHandlers")]
        [Permission(Permission.ViewTimelines)]
        [HttpGet("handlers")]
        public string[] Handlers() => Slugs();

        /// <summary>
        /// Gets one handler doc as Markdown. Only a listed slug is read; anything else is not found
        /// </summary>
        /// <param name="slug">A slug from the list, in any case</param>
        /// <returns>The doc's Markdown</returns>
        [SwaggerOperation("DocsGetHandler")]
        [Permission(Permission.ViewTimelines)]
        [HttpGet("handlers/{slug}")]
        public IActionResult Handler([FromRoute] string slug)
        {
            var match = Slugs().FirstOrDefault(s => string.Equals(s, slug, StringComparison.OrdinalIgnoreCase));
            if (match == null)
                return NotFound();
            return Content(System.IO.File.ReadAllText(Path.Combine(HandlersPath, match + ".md")), "text/markdown; charset=utf-8");
        }
    }
}
