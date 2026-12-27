using System.Text.Json;
using AgenticUI.AgentServer.Scenarios.SharedState;

namespace AgenticUI.AgentServer.Tests.Scenarios;

public class RecipeToolsTests
{
    [Fact]
    public void GenerateRecipe_WrapsRecipeWithStatePropertyNames()
    {
        var recipe = new Recipe
        {
            Title = "Focaccia",
            SkillLevel = "Beginner",
            CookingTime = "45 min",
            Ingredients = [new Ingredient { Name = "Flour", Amount = "3 cups" }]
        };

        var response = RecipeTools.GenerateRecipe(recipe);

        Assert.Same(recipe, response.Recipe);
        var json = JsonSerializer.SerializeToElement(response, AgentServerSerializerContext.Default.RecipeResponse)
            .GetProperty("recipe");
        Assert.Equal("Focaccia", json.GetProperty("title").GetString());
        Assert.Equal("Beginner", json.GetProperty("skill_level").GetString());
        Assert.Equal("45 min", json.GetProperty("cooking_time").GetString());
        Assert.Equal("Flour", json.GetProperty("ingredients")[0].GetProperty("name").GetString());
    }
}
