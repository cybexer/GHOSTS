// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using Ghosts.Client.Universal.Handlers;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class PrintHandlerTests
{
    [Fact]
    public void PrintStartInfo_UsesTheShellPrintVerb()
    {
        var info = Print.PrintStartInfo("C:\\Temp\\print_test.txt");

        Assert.True(info.UseShellExecute);
        Assert.Equal("print", info.Verb);
        Assert.Equal("C:\\Temp\\print_test.txt", info.FileName);
    }
}
