namespace Inventory.Domain.Modules.Inventory;

/// <summary>Node of the configurable category tree (table <c>inv_item_category</c>, DATABASE_DESIGN T24).</summary>
public sealed class ItemCategory
{
    /// <summary>GUID v7 primary key.</summary>
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>Null for top-level categories.</summary>
    public Guid? ParentCategoryId { get; set; }

    public required string CategoryCode { get; set; }

    public required string Name { get; set; }

    public string? NameLocal { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Who this category may be issued to: INDIVIDUAL, TEAM or EITHER (inherited from the nearest ancestor that is not EITHER).</summary>
    public string AssignmentModeCode { get; set; } = AssignmentModes.Either;

    public bool IsActive { get; set; } = true;

    /// <summary>Optimistic-concurrency token, incremented on every update.</summary>
    public long RowVersion { get; set; } = 1;
}

/// <summary>Assignment modes of a category: guns go to a person, grenades to a team.</summary>
public static class AssignmentModes
{
    public const string Individual = "INDIVIDUAL";
    public const string Team = "TEAM";
    public const string Either = "EITHER";

    public static IReadOnlyList<string> All { get; } = [Individual, Team, Either];
}
