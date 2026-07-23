using RimWorld;
using Verse;

namespace MilkCum.Integration;

/// <summary>
/// 联动是否生效以「对应 mod 已在当前 mod 列表中激活」为准，不再叠加单独的启用勾选项。
/// 检测时机与调试工具页的「可选模组」列表一致；业务与 UI 应优先读本类，避免各处自扫 ModLister。
/// 乳房虚拟乳池与 RJW 胸形经济：<see cref="RjwModActive"/> 为 false 时相关系统明确不运行（与 About 中 RJW 依赖一致）。
/// </summary>
[StaticConstructorOnStartup]
internal static class ModIntegrationGates
{
	public const string PackageIdRjw = "rim.job.world";
	public const string PackageIdRjwMenstruation = "rjw.menstruation";
	public const string PackageIdRjwGenes = "vegapnk.rjw.genes";
	public const string PackageIdBallzGonads = "TeheeItsMe525.RJWGenderOrgansMod";
	public const string PackageIdDubsHygiene = "Dubwise.DubsBadHygiene";
	public const string PackageIdDubsHygieneLite = "Dubwise.DubsBadHygiene.Lite";
	public const string PackageIdOnaholeExt = "rim.job.world.onahole.ext";
	public const string PackageIdVnpe = "VanillaExpanded.VNutrientE";
	public const string PackageIdVefCore = "OskarPotocki.VanillaFactionsExpanded.Core";
	public const string PackageIdUnleashedGastronomy = "rjw.unleashed.gastronomy";

	public static readonly bool RjwModActive;
	/// <summary>列表中存在 RJW Menstruation（rjw.menstruation）时 true；用于启发式周期类 Hediff 联动，不保证 API 稳定。</summary>
	public static readonly bool RjwMenstruationPackActive;
	public static readonly bool RjwGenesActive;
	public static readonly bool RjwBallsOvariesActive;
	public static readonly bool DubsBadHygieneActive;
	/// <summary>Onahole Extension 正式 packageId；Harmony 补丁入口用此闸。</summary>
	public static readonly bool OnaholeActive;
	public static readonly bool VnpeActive;
	public static readonly bool PipeSystemActive;
	/// <summary>RJW Unleashed Gastronomy；人奶分类/粉末炼乳由 XML LoadFolders 联动，无专用 C# Harmony。</summary>
	public static readonly bool UnleashedGastronomyActive;

	static ModIntegrationGates()
	{
		RjwModActive = IsActive(PackageIdRjw);
		RjwMenstruationPackActive = IsActive(PackageIdRjwMenstruation);
		RjwGenesActive = IsActive(PackageIdRjwGenes);
		RjwBallsOvariesActive = IsActive(PackageIdBallzGonads);
		DubsBadHygieneActive = IsActive(PackageIdDubsHygiene) || IsActive(PackageIdDubsHygieneLite);
		OnaholeActive = IsActive(PackageIdOnaholeExt);
		VnpeActive = IsActive(PackageIdVnpe) || IsActive("vanillaexpanded.vnutriente");
		PipeSystemActive = IsActive(PackageIdVefCore) || IsActive("oskarpotocki.vanillafactionsexpanded.core");
		UnleashedGastronomyActive = IsActive(PackageIdUnleashedGastronomy);
	}

	/// <summary>ModLister 对 packageId 大小写不敏感；统一经此入口便于审计。</summary>
	public static bool IsActive(string packageId) =>
		!string.IsNullOrEmpty(packageId) && ModLister.GetModWithIdentifier(packageId) != null;
}
