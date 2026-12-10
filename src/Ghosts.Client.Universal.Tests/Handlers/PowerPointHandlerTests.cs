// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using Ghosts.Client.Universal.Handlers;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class PowerPointHandlerTests
{
    [Fact]
    public void PdfFormat_IsPpSaveAsPdf()
    {
        // Presentation.SaveAs takes a PpSaveAsFileType: ppSaveAsPDF = 32 (17 is ppSaveAsJPG)
        Assert.Equal(32, PowerPoint.PdfFormat);
    }
}
