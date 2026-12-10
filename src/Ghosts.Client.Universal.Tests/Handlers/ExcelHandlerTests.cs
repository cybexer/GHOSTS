// Copyright 2017 Carnegie Mellon University. All Rights Reserved. See LICENSE.md file for terms.

using Ghosts.Client.Universal.Handlers;
using Xunit;

namespace Ghosts.Client.Universal.Tests.Handlers;

public class ExcelHandlerTests
{
    [Fact]
    public void PdfFormat_IsXlTypePdf()
    {
        // Workbook.ExportAsFixedFormat takes an XlFixedFormatType: xlTypePDF = 0, xlTypeXPS = 1
        Assert.Equal(0, Excel.PdfFormat);
    }
}
