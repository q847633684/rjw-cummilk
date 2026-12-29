using RimWorld;

namespace BodyFluid.ACI.Core.Constants;

[DefOf]
public static class RelationshipDefOf
{
    public static PawnRelationDef? Parent;

    public static PawnRelationDef? Child;

    public static PawnRelationDef? Sibling;

    public static PawnRelationDef? HalfSibling;

    public static PawnRelationDef? ParentBirth;

    public static PawnRelationDef? Grandparent;

    public static PawnRelationDef? Grandchild;

    public static PawnRelationDef? GreatGrandparent;

    public static PawnRelationDef? GreatGrandchild;

    public static PawnRelationDef? UncleOrAunt;

    public static PawnRelationDef? NephewOrNiece;

    public static PawnRelationDef? GranduncleOrGrandaunt;

    public static PawnRelationDef? GrandnephewOrGrandniece;

    public static PawnRelationDef? Cousin;

    public static PawnRelationDef? SecondCousin;

    public static PawnRelationDef? Spouse;

    public static PawnRelationDef? Lover;

    static RelationshipDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(RelationshipDefOf));
    }
}