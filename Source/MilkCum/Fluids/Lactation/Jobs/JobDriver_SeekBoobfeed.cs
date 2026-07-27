namespace MilkCum.Fluids.Lactation.Jobs;

/// <summary>
/// 找乳源 Job：复用 <see cref="JobDriver_ActiveSuckle"/> 结算（权限 / ChildcareHelper / NursingComfort 挂钩不变）。
/// 见 记忆库/design/SeekBoobfeed精简找奶.md
/// </summary>
public class JobDriver_SeekBoobfeed : JobDriver_ActiveSuckle
{
}
