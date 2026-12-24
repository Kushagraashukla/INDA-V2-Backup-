using Inventory.Desktop.Api;

namespace Inventory.Desktop.Services;

/// <summary>Who an item may be issued to, from its category: the nearest category (itself, then its parents) that is not EITHER decides.</summary>
public static class CategoryModes
{
    public static string Resolve(IReadOnlyList<CategoryListItem> categories, Guid? categoryId)
    {
        var byId = categories.ToDictionary(c => c.Id);
        while (categoryId is { } id && byId.TryGetValue(id, out var category))
        {
            if (category.AssignmentModeCode is "INDIVIDUAL" or "TEAM")
            {
                return category.AssignmentModeCode;
            }

            categoryId = category.ParentCategoryId;
        }

        return "EITHER";
    }
}
