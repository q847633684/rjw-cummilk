using System;
using BodyFluid.ACI.Patches.Harmony;
using BodyFluid.ACI.Systems.Ideology;
using BodyFluid.ACI.Systems.Relationships;
using BodyFluid.ACI.Systems.Reproduction;
using BodyFluid.Core;

namespace BodyFluid.ACI.Core.Mod;

/// <summary>
/// Built-in ACI facade (merged into BodyFluid.dll; settings stored in BodyFluidSettings).
/// </summary>
public static class ACIMod
{
    private static readonly Lazy<RelationshipValidator> LazyRelationshipValidator = new Lazy<RelationshipValidator>(() => new RelationshipValidator());
    private static readonly Lazy<RelationshipService> LazyRelationshipService = new Lazy<RelationshipService>(() => new RelationshipService());
    private static readonly Lazy<BirthManager> LazyBirthManager = new Lazy<BirthManager>(() => new BirthManager());
    private static readonly Lazy<PreceptHandler> LazyPreceptHandler = new Lazy<PreceptHandler>(() => new PreceptHandler());
    private static readonly Lazy<ModCompatibilityDetector> LazyCompatibilityDetector = new Lazy<ModCompatibilityDetector>(() => new ModCompatibilityDetector());

    public static ACIModSettings Settings => BodyFluidSettings.AciSettings;

    public static RelationshipValidator RelationshipValidator => LazyRelationshipValidator.Value;
    public static RelationshipService RelationshipService => LazyRelationshipService.Value;
    public static BirthManager BirthManager => LazyBirthManager.Value;
    public static PreceptHandler PreceptHandler => LazyPreceptHandler.Value;
    public static ModCompatibilityDetector CompatibilityDetector => LazyCompatibilityDetector.Value;
}
