using MilkCum.RJW;
using NUnit.Framework;

namespace MilkCum.Tests;

/// <summary>月经阶段进水 / rjw-genes 白名单纯函数（InternalsVisibleTo）。</summary>
[TestFixture]
public class RjwCouplingHeuristicsTests
{
	const float Eps = 1e-4f;

	[Test]
	public void StageInflowFactor_Ovulatory_IsBoosted()
	{
		float f = RjwCouplingInflowHeuristics.StageInflowFactor("Ovulatory", 0.06f);
		Assert.That(f, Is.EqualTo(1.06f).Within(Eps));
	}

	[Test]
	public void StageInflowFactor_Bleeding_IsReduced()
	{
		float f = RjwCouplingInflowHeuristics.StageInflowFactor("Bleeding", 0.06f);
		Assert.That(f, Is.EqualTo(1f - 0.03f).Within(Eps));
	}

	[Test]
	public void StageInflowFactor_Unknown_IsOne()
	{
		Assert.That(RjwCouplingInflowHeuristics.StageInflowFactor("Weird", 0.1f), Is.EqualTo(1f));
		Assert.That(RjwCouplingInflowHeuristics.StageInflowFactor(null, 0.1f), Is.EqualTo(1f));
	}

	[Test]
	public void RjwGeneWhitelist_MuchFluid_WeightOne()
	{
		Assert.That(RjwCouplingInflowHeuristics.TryGetRjwGeneInflowWeight("rjw_genes_much_fluid", out int w), Is.True);
		Assert.That(w, Is.EqualTo(1));
	}

	[Test]
	public void RjwGeneWhitelist_VeryMuchFluid_WeightTwo()
	{
		Assert.That(RjwCouplingInflowHeuristics.TryGetRjwGeneInflowWeight("rjw_genes_very_much_fluid", out int w), Is.True);
		Assert.That(w, Is.EqualTo(2));
	}

	[Test]
	public void RjwGeneDenylist_BigBreasts_Denied()
	{
		Assert.That(RjwCouplingInflowHeuristics.IsGeneKeywordDenied("rjw_genes_big_breasts"), Is.True);
		Assert.That(RjwCouplingInflowHeuristics.TryGetRjwGeneInflowWeight("rjw_genes_big_breasts", out _), Is.False);
	}
}
