using Microsoft.AspNetCore.Components.AI;

namespace AgenticUI.Web.Components.Pages.Scenarios;

[ToolBlock("get_account_balance")]
public partial class AccountBalanceToolBlock : FunctionInvocationContentBlock
{
    [ToolResult]
    public string? Balance { get; set; }
}
