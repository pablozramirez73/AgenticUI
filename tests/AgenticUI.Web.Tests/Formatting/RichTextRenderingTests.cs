using AgenticUI.Web.Formatting;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.AI;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace AgenticUI.Web.Tests.Formatting;

/// <summary>Renders model Markdown through the real Blazor AI components, as the chat pages do.</summary>
public class RichTextRenderingTests
{
    [Theory]
    [InlineData("javascript:alert`1`")]
    [InlineData("JavaScript:alert`1`")]
    [InlineData(" javascript:alert`1`")]
    [InlineData("java\tscript:alert`1`")]
    [InlineData("\u0001javascript:alert`1`")]
    [InlineData("data:text/html,<script>alert`1`</script>")]
    [InlineData("vbscript:msgbox")]
    public async Task UnsafeDestination_IsNotRendered(string destination)
    {
        var html = await RenderAsync($"[label]({destination}) ![picture]({destination})");

        Assert.Contains("label", html);
        Assert.Contains("picture", html);
        Assert.DoesNotContain("href=", html);
        Assert.DoesNotContain("src=", html);
    }

    [Fact]
    public async Task SafeDestinations_AreRendered()
    {
        var html = await RenderAsync(
            "[docs](https://example.com/docs) [mail](mailto:a@example.com) ![picture](https://example.com/i.png)");

        Assert.Contains("href=\"https://example.com/docs\"", html);
        Assert.Contains("href=\"mailto:a@example.com\"", html);
        Assert.Contains("src=\"https://example.com/i.png\"", html);
    }

    private static async Task<string> RenderAsync(string markdown)
    {
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IJSRuntime, NoOpJSRuntime>()
            .BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        using var client = new FormattedChatClient(new StubChatClient(
            new ChatResponseUpdate(ChatRole.Assistant, markdown) { MessageId = "m1" }));
        using var agent = new UIAgent(client);

        AgentContext? context = null;
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<AgentBoundary>(ParameterView.FromDictionary(
                new Dictionary<string, object?>
                {
                    [nameof(AgentBoundary.Agent)] = agent,
                    [nameof(AgentBoundary.ChildContent)] = (RenderFragment)(builder =>
                    {
                        builder.OpenComponent<MessageList>(0);
                        builder.CloseComponent();
                        builder.OpenComponent<ContextProbe>(1);
                        builder.AddComponentParameter(2, nameof(ContextProbe.OnContext), (Action<AgentContext>)(value => context = value));
                        builder.CloseComponent();
                    })
                }));

            await context!.SendMessageAsync("hi", TestContext.Current.CancellationToken);
            return root.ToHtmlString();
        });
    }

    /// <summary>Exposes the context that <see cref="AgentBoundary"/> cascades, so the test can send a message.</summary>
    private sealed class ContextProbe : ComponentBase
    {
        [CascadingParameter]
        public AgentContext Context { get; set; } = default!;

        [Parameter]
        public Action<AgentContext> OnContext { get; set; } = default!;

        protected override void OnInitialized() => OnContext(Context);
    }

    private sealed class NoOpJSRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[]? args) => default;
    }
}
