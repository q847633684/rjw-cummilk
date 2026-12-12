using System;
using MilkCum.ACI.Patches.Harmony;
using MilkCum.ACI.Systems.Ideology;
using MilkCum.ACI.Systems.Relationships;
using MilkCum.ACI.Systems.Reproduction;
using MilkCum.Core;

namespace MilkCum.ACI.Core.Mod;

/// <summary>
/// Built-in ACI facade (merged into MilkCum.dll; settings stored in EqualMilkingSettings).
/// </summary>
public static class ACIMod
{
    private static readonly Lazy<RelationshipValidator> LazyRelationshipValidator = new Lazy<RelationshipValidator>(() => new RelationshipValidator());
    private static readonly Lazy<RelationshipService> LazyRelationshipService = new Lazy<RelationshipService>(() => new RelationshipService());
    private static readonly Lazy<BirthManager> LazyBirthManager = new Lazy<BirthManager>(() => new BirthManager());
    private static readonly Lazy<PreceptHandler> LazyPreceptHandler = new Lazy<PreceptHandler>(() => new PreceptHandler());
    private static readonly Lazy<ModCompatibilityDetector> LazyCompatibilityDetector = new Lazy<ModCompatibilityDetector>(() => new ModCompatibilityDetector());

    public static ACIModSettings Settings => EqualMilkingSettings.AciSettings;

    public static RelationshipValidator RelationshipValidator => LazyRelationshipValidator.Value;
    public static RelationshipService RelationshipService => LazyRelationshipService.Value;
    public static BirthManager BirthManager => LazyBirthManager.Value;
    public static PreceptHandler PreceptHandler => LazyPreceptHandler.Value;
    public static ModCompatibilityDetector CompatibilityDetector => LazyCompatibilityDetector.Value;
}
