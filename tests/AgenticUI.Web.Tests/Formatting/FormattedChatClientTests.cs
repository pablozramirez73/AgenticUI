using AgenticUI.Web.Formatting;
using Microsoft.AspNetCore.Components.AI;
using Microsoft.Extensions.AI;

namespace AgenticUI.Web.Tests.Formatting;

public class FormattedChatClientTests
{
    [Fact]
    public async Task StreamedChunks_ProduceCumulativeSnapshots()
    {
        var updates = await RunAsync(Text("m1", "**bo"), Text("m1", "ld**"));

        Assert.Equal(["**bo", "**bold**"], updates.Select(update => RichText(update).Text));
        var paragraph = Assert.IsType<ParagraphNode>(Assert.Single(RichText(updates[1]).Nodes));
        Assert.IsType<StrongNode>(Assert.Single(paragraph.Children));
    }

    [Fact]
    public async Task InterleavedMessages_AreAccumulatedSeparately()
    {
        var updates = await RunAsync(Text("m1", "a"), Text("m2", "x"), Text("m1", "b"));

        Assert.Equal(["a", "x", "ab"], updates.Select(update => RichText(update).Text));
    }

    [Fact]
    public async Task RichText_IsInsertedBeforeFirstText_KeepingOriginalContents()
    {
        var call = new FunctionCallContent("c1", "tool");
        var first = new TextContent("a");
        var second = new TextContent("b");

        var update = Assert.Single(await RunAsync(
            new ChatResponseUpdate(ChatRole.Assistant, [call, first, second]) { MessageId = "m1" }));

        Assert.Equal(4, update.Contents.Count);
        Assert.Same(call, update.Contents[0]);
        Assert.Equal("ab", Assert.IsType<RichTextContent>(update.Contents[1]).Text);
        Assert.Same(first, update.Contents[2]);
        Assert.Same(second, update.Contents[3]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task UpdateWithoutMessageId_PassesThroughUnchanged(string? messageId)
    {
        var update = Assert.Single(await RunAsync(Text(messageId, "**a**")));

        Assert.IsType<TextContent>(Assert.Single(update.Contents));
    }

    [Fact]
    public async Task UpdateWithoutText_PassesThroughUnchanged()
    {
        var update = Assert.Single(await RunAsync(
            new ChatResponseUpdate(ChatRole.Assistant, [new FunctionCallContent("c1", "tool")]) { MessageId = "m1" }));

        Assert.IsType<FunctionCallContent>(Assert.Single(update.Contents));
    }

    private static ChatResponseUpdate Text(string? messageId, string text) =>
        new(ChatRole.Assistant, text) { MessageId = messageId };

    private static RichTextContent RichText(ChatResponseUpdate update) =>
        Assert.Single(update.Contents.OfType<RichTextContent>());

    private static async Task<List<ChatResponseUpdate>> RunAsync(params ChatResponseUpdate[] updates)
    {
        using var client = new FormattedChatClient(new StubChatClient(updates));
        var result = new List<ChatResponseUpdate>();
        await foreach (var update in client.GetStreamingResponseAsync([], cancellationToken: TestContext.Current.CancellationToken))
        {
            result.Add(update);
        }

        return result;
    }
}
