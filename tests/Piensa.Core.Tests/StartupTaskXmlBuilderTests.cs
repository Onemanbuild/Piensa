using Piensa.Core.Services;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class StartupTaskXmlBuilderTests
{
    [Fact]
    public void BuildLogonTaskXml_ContainsHighestAvailableBatterySafeSettingsAndEscapesSpecialChars()
    {
        string xml = StartupTaskXmlBuilder.BuildLogonTaskXml(
            @"C:\Apps\Piensa & Tools\Piensa.exe",
            @"MYPC\User&Name");

        Assert.Contains("<RunLevel>HighestAvailable</RunLevel>", xml);
        Assert.Contains("<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>", xml);
        Assert.Contains("<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>", xml);
        Assert.Contains("<ExecutionTimeLimit>PT0S</ExecutionTimeLimit>", xml);
        Assert.Contains("<Arguments>--minimized</Arguments>", xml);
        Assert.Contains("Piensa &amp; Tools", xml);
        Assert.Contains("MYPC\\User&amp;Name", xml);
    }
}
