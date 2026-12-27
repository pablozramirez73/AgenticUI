using System.Runtime.CompilerServices;
using AgenticUI.AgentServer.Scenarios.PredictiveState;
using Microsoft.Extensions.AI;

namespace AgenticUI.AgentServer.Tests.PredictiveState;

/// <summary>
/// Simulates a model that ignores its instructions and proposes a document whenever the tool is available.
/// </summary>
internal sealed class PersistentProposalChatClient : IChatClient
{
    public List<string[]> ToolNamesByRequest { get; } = [];

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken)
            .ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        string[] toolNames = [.. (options?.Tools ?? []).Select(tool => tool.Name)];
        ToolNamesByRequest.Add(toolNames);

        AIContent content = toolNames.Contains(DocumentStateAgent.ProposeDocumentToolName)
            ? new FunctionCallContent(
                $"new-call-{ToolNamesByRequest.Count}",
                DocumentStateAgent.ProposeDocumentToolName,
                new Dictionary<string, object?> { ["document"] = "# Another draft" })
            : new TextContent("Acknowledged.");

        yield return new ChatResponseUpdate(ChatRole.Assistant, [content]);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }
}
