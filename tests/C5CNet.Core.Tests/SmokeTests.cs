using C5CNet.Core;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public class SmokeTests
{
    [Fact]
    public void CoreAssemblyAndProtoStubsLoad()
    {
        Assert.Equal("C5CNet.Core", CoreModule.Name);
        Assert.NotNull(typeof(GameTelemetryService.GameTelemetryServiceClient));
        Assert.NotNull(typeof(GameTelemetryService.GameTelemetryServiceBase));
    }
}
