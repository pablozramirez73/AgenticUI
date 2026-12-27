using Microsoft.Extensions.Configuration;

namespace AgenticUI.AgentServer.Tests;

public class FoundryTests
{
    [Fact]
    public void ReadOptions_UsesDefaultModels()
    {
        var options = Read(("Foundry:Endpoint", "https://section.example"));

        Assert.Equal("https://section.example", options.Endpoint);
        Assert.Equal(FoundryOptions.DefaultModel, options.Model);
        Assert.Equal(FoundryOptions.DefaultReasoningModel, options.ReasoningModel);
    }

    [Fact]
    public void ReadOptions_BindsFoundrySection()
    {
        var options = Read(
            ("Foundry:Endpoint", "https://section.example"),
            ("Foundry:Model", "section-model"),
            ("Foundry:ReasoningModel", "section-reasoning"));

        Assert.Equal("section-model", options.Model);
        Assert.Equal("section-reasoning", options.ReasoningModel);
    }

    [Fact]
    public void ReadOptions_PrefersAspireVariablesOverSection()
    {
        var options = Read(
            ("Foundry:Endpoint", "https://section.example"),
            ("Foundry:Model", "section-model"),
            ("Foundry:ReasoningModel", "section-reasoning"),
            ("FOUNDRY_URI", "https://aspire.example"),
            ("FOUNDRY_MODEL", "aspire-model"),
            ("FOUNDRY_REASONING_MODEL", "aspire-reasoning"));

        Assert.Equal("https://aspire.example", options.Endpoint);
        Assert.Equal("aspire-model", options.Model);
        Assert.Equal("aspire-reasoning", options.ReasoningModel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReadOptions_WithoutEndpoint_Throws(string? endpoint)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Read(("Foundry:Endpoint", endpoint)));

        Assert.Contains("Foundry:Endpoint", exception.Message);
    }

    private static FoundryOptions Read(params (string Key, string? Value)[] settings) =>
        Foundry.ReadOptions(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => setting.Value))
            .Build());
}
