using System.Text.Json;
using AgenticUI.AgentServer.Scenarios.AgenticGenerativeUi;

namespace AgenticUI.AgentServer.Tests.Scenarios;

public class PlanningToolsTests
{
    [Fact]
    public void CreatePlan_CreatesPendingStepsInOrder()
    {
        var plan = AgenticPlanningTools.CreatePlan(["first", "second"]);

        Assert.Equal(["first", "second"], plan.Steps.Select(step => step.Description));
        Assert.All(plan.Steps, step => Assert.Equal(StepStatus.Pending, step.Status));
    }

    [Fact]
    public async Task UpdatePlanStep_WithDescriptionAndStatus_EmitsBothPatches()
    {
        var patches = await AgenticPlanningTools.UpdatePlanStepAsync(2, "renamed", StepStatus.Completed);

        // Serialized with the app's context because this JSON is what the client applies as a state delta.
        Assert.Equal(
            """[{"op":"replace","path":"/steps/2/description","value":"renamed"},{"op":"replace","path":"/steps/2/status","value":"completed"}]""",
            WithoutNulls(JsonSerializer.Serialize(
                patches,
                AgentServerSerializerContext.Default.ListJsonPatchOperation)));
    }

    [Fact]
    public async Task UpdatePlanStep_WithPendingStatus_EmitsLowercaseStatusOnly()
    {
        var patch = Assert.Single(await AgenticPlanningTools.UpdatePlanStepAsync(0, status: StepStatus.Pending));

        Assert.Equal("/steps/0/status", patch.Path);
        Assert.Equal("pending", patch.Value);
    }

    [Fact]
    public async Task UpdatePlanStep_WithoutChanges_EmitsNoPatches()
    {
        Assert.Empty(await AgenticPlanningTools.UpdatePlanStepAsync(0));
    }

    private static string WithoutNulls(string json) => json.Replace(",\"from\":null", string.Empty);
}
