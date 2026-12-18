using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class FluidRecipeMathTests
{
    [Fact]
    public void SimpleMealNutrition_ConvertsByCeil()
    {
        float need = FluidRecipeMath.RequiredNutrition(0.5f, nutritionRecipe: true);
        Assert.Equal(10, FluidRecipeMath.UnitsNeeded(need, 0.05f));
        Assert.Equal(1, FluidRecipeMath.UnitsNeeded(need, 0.85f));
        Assert.Equal(25, FluidRecipeMath.UnitsNeeded(need, 0.02f));
    }

    [Fact]
    public void UnitMilkSlot_UsesMilkNutrition()
    {
        float need = FluidRecipeMath.RequiredNutrition(10f, nutritionRecipe: false);
        Assert.Equal(0.5f, need, precision: 5);
        Assert.Equal(1, FluidRecipeMath.UnitsNeeded(need, 0.85f));
        Assert.Equal(25, FluidRecipeMath.UnitsNeeded(need, 0.02f));
    }

    [Fact]
    public void PositiveNeed_NeverReturnsZeroUnits()
    {
        Assert.Equal(1, FluidRecipeMath.UnitsNeeded(0.01f, 0.85f));
        Assert.Equal(0, FluidRecipeMath.UnitsNeeded(0f, 0.85f));
        Assert.Equal(0, FluidRecipeMath.UnitsNeeded(0.5f, 0f));
    }
}
