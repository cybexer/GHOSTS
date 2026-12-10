// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using System;
using Ghosts.Client.Universal.Handlers;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class PowerShellHandlerTests
{
    [Fact]
    public void CreateStartInfo_StartsPwshOnLinuxAndMacOs_PowerShellExeOnWindows()
    {
        var expected = OperatingSystem.IsLinux() || OperatingSystem.IsMacOS() ? "pwsh" : "powershell.exe";

        Assert.Equal(expected, PowerShell.CreateStartInfo().FileName);
    }
}
