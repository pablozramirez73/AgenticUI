using System.Text.Json;
using AgenticUI.AgentServer.Scenarios.PredictiveState;
using AGUI.Abstractions;
using AGUI.Server;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgenticUI.AgentServer.Tests.PredictiveState;

public sealed class DocumentStateAgentTests
{
    private const string OtherToolName = "other_tool";
    private const string AcceptedResult = "The user accepted the proposed document.";
    private const string RejectedResult = "The user rejected the proposed document.";

    private readonly PersistentProposalChatClient _chatClient = new();

    [Fact]
    public async Task InitialRequest_CanProposeDocument()
    {
        var response = await RunAsync(CreateRunOptions(UserMessage("Write a story.")));

        Assert.Contains(DocumentStateAgent.ProposeDocumentToolName, Assert.Single(_chatClient.ToolNamesByRequest));
        Assert.True(ProposesDocument(response));
    }

    [Theory]
    [InlineData(AcceptedResult)]
    [InlineData(RejectedResult)]
    public async Task ReviewContinuation_CannotProposeDocumentAgain(string reviewResult)
    {
        var response = await RunAsync(CreateRunOptions(ReviewedConversation(reviewResult)));

        Assert.Equal([OtherToolName], Assert.Single(_chatClient.ToolNamesByRequest));
        Assert.False(ProposesDocument(response));
        Assert.Equal("Acknowledged.", response.Text);
    }

    [Theory]
    [InlineData(AcceptedResult)]
    [InlineData(RejectedResult)]
    public async Task NewRequestAfterReview_CanProposeDocument(string reviewResult)
    {
        var response = await RunAsync(CreateRunOptions(
        [
            .. ReviewedConversation(reviewResult),
            new AGUIAssistantMessage { Id = "acknowledgement", Content = "Acknowledged." },
            UserMessage("Now make it shorter."),
        ]));

        Assert.Contains(DocumentStateAgent.ProposeDocumentToolName, Assert.Single(_chatClient.ToolNamesByRequest));
        Assert.True(ProposesDocument(response));
    }

    [Fact]
    public async Task OtherToolContinuation_CanProposeDocument()
    {
        await RunAsync(CreateRunOptions(
            UserMessage("Write a story."),
            ToolCallMessage(OtherToolName),
            ToolResultMessage("Done.")));

        Assert.Contains(DocumentStateAgent.ProposeDocumentToolName, Assert.Single(_chatClient.ToolNamesByRequest));
    }

    [Fact]
    public async Task ReviewContinuation_DoesNotModifyCallerOptions()
    {
        var request = CreateRunOptions(ReviewedConversation(RejectedResult));
        var originalTools = request.Options.ChatOptions!.Tools!;
        AITool[] expectedTools = [.. originalTools];

        await RunAsync(request);

        Assert.Same(originalTools, request.Options.ChatOptions.Tools);
        Assert.Equal(expectedTools, originalTools);
    }

    private Task<AgentResponse> RunAsync((IList<ChatMessage> Messages, ChatClientAgentRunOptions Options) request)
    {
        var agent = new DocumentStateAgent(new ChatClientAgent(_chatClient));

        return agent.RunAsync(
            request.Messages,
            options: request.Options,
            cancellationToken: TestContext.Current.CancellationToken);
    }

    // Uses the same conversion as MapAGUIServer, so the tools reach ChatOptions the way they do in the app.
    private static (IList<ChatMessage> Messages, ChatClientAgentRunOptions Options) CreateRunOptions(
        params AGUIMessage[] messages)
    {
        var input = new RunAgentInput
        {
            ThreadId = "thread",
            RunId = "run",
            Messages = messages,
            Tools = [ClientTool(DocumentStateAgent.ProposeDocumentToolName), ClientTool(OtherToolName)],
        };
        var context = input.ToChatRequestContext(JsonSerializerOptions.Web);

        return ([.. context.Messages], new ChatClientAgentRunOptions { ChatOptions = context.ChatOptions });
    }

    private static AGUIMessage[] ReviewedConversation(string reviewResult) =>
    [
        UserMessage("Write a story."),
        ToolCallMessage(DocumentStateAgent.ProposeDocumentToolName),
        ToolResultMessage(reviewResult),
    ];

    private static AGUIUserMessage UserMessage(string text) =>
        new() { Id = Guid.NewGuid().ToString("N"), Content = text };

    private static AGUIAssistantMessage ToolCallMessage(string toolName) => new()
    {
        Id = "tool-call-message",
        ToolCalls =
        [
            new AGUIToolCall
            {
                Id = "call",
                Function = new AGUIToolCallFunction { Name = toolName, Arguments = """{"document":"# Draft"}""" },
            },
        ],
    };

    private static AGUIToolMessage ToolResultMessage(string result) =>
        new() { Id = "tool-result-message", ToolCallId = "call", Content = result };

    private static AGUITool ClientTool(string name) => new()
    {
        Name = name,
        Description = name,
        Parameters = JsonElement.Parse("""{"type":"object","properties":{"document":{"type":"string"}}}"""),
    };

    // FunctionInvokingChatClient surfaces client tool calls as approval requests, which AG-UI later unwraps.
    private static bool ProposesDocument(AgentResponse response) =>
        response.Messages
            .SelectMany(message => message.Contents)
            .Select(content => content is ToolApprovalRequestContent request ? request.ToolCall : content)
            .OfType<FunctionCallContent>()
            .Any(call => call.Name == DocumentStateAgent.ProposeDocumentToolName);
}
