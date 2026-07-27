using MilkCum.Fluids.Cum.Cumflation;
using Verse;

namespace MilkCum.Fluids.Cum;

/// <summary>
/// 与 RJW Menstruation Fluids 的 Def 级逻辑：判断是否跳过 TransferFluids 充盈、泄殖作业使用哪类充盈 Hediff。
/// 程序集级 API 通过 <see cref="MilkCum.Fluids.Cum.Common.MenstruationFluidsReflection"/> 运行时解析；无 MF 时肛门列表路径不生效。
/// </summary>
[StaticConstructorOnStartup]
public static class MenstruationFluidsCompat
{
	static HediffDef mfVaginal;
	static HediffDef mfAnal;

	static MenstruationFluidsCompat()
	{
		mfVaginal = DefDatabase<HediffDef>.GetNamedSilentFail("MenstruationFluids_Cumflation_Vaginal");
		mfAnal = DefDatabase<HediffDef>.GetNamedSilentFail("MenstruationFluids_Cumflation_Anal");
	}

	public static HediffDef MenstruationCumflationVaginal => mfVaginal;

	public static HediffDef MenstruationCumflationAnal => mfAnal;

	/// <summary>当前 Def 数据库中存在 MF 充盈 Hediff 定义。</summary>
	public static bool MenstruationFluidsCumflationDefsPresent => mfVaginal != null || mfAnal != null;

	public static bool PawnHasAnyDeflatableCumflation(Pawn p)
	{
		if (p?.health?.hediffSet == null)
			return false;
		if (p.health.hediffSet.HasHediff(DefOfs.Cumpilation_Cumflation))
			return true;
		if (mfVaginal != null && p.health.hediffSet.HasHediff(mfVaginal))
			return true;
		if (mfAnal != null && p.health.hediffSet.HasHediff(mfAnal))
			return true;
		return false;
	}

	/// <summary>
	/// 只读查询：自动泄殖/进度条等使用的当前充盈 Hediff。
	/// 优先 MF 阴道/肛门，其次旧档 Cumpilation_Cumflation；不会创建新 Hediff。
	/// </summary>
	public static Hediff TryGetActiveCumflationForJobs(Pawn pawn)
	{
		if (pawn?.health?.hediffSet == null)
			return null;

		Hediff vaginal = mfVaginal != null ? pawn.health.hediffSet.GetFirstHediffOfDef(mfVaginal) : null;
		Hediff anal = mfAnal != null ? pawn.health.hediffSet.GetFirstHediffOfDef(mfAnal) : null;
		Hediff highest = vaginal;
		if (anal != null && (highest == null || anal.Severity > highest.Severity))
			highest = anal;
		if (highest != null)
			return highest;

		Hediff legacy = pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_Cumflation);
		if (legacy != null)
			return legacy;

		return null;
	}

	/// <summary>
	/// 执行路径使用：获取当前充盈 Hediff；若不存在则按当前环境创建一个可用 Hediff。
	/// </summary>
	public static Hediff GetOrCreateActiveCumflationForJobs(Pawn pawn)
	{
		Hediff active = TryGetActiveCumflationForJobs(pawn);
		if (active != null)
			return active;
		if (pawn?.health?.hediffSet == null)
			return null;

		HediffDef def = mfVaginal ?? mfAnal;
		if (def == null)
			return CumflationUtility.GetOrCreateCumflationHediff(pawn);

		Hediff created = HediffMaker.MakeHediff(def, pawn);
		created.Severity = 0.01f;
		pawn.health.AddHediff(created);
		return created;
	}

	/// <summary>兼容旧调用：保留原方法名，语义等同执行路径的 GetOrCreate。</summary>
	public static Hediff GetActiveCumflationForJobs(Pawn pawn) => GetOrCreateActiveCumflationForJobs(pawn);
}
