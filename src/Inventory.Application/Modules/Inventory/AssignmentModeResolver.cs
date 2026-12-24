using Inventory.Domain.Modules.Inventory;

namespace Inventory.Application.Modules.Inventory;

/// <summary>Finds out whether an item may be issued to a person, a team or either: the nearest category (itself, then its parents) that is not EITHER decides.</summary>
public static class AssignmentModeResolver
{
    public static async Task<string> ResolveAsync(IInventoryData data, Guid categoryId, CancellationToken cancellationToken)
    {
        var category = await data.FindCategoryAsync(categoryId, cancellationToken).ConfigureAwait(false);
        if (category is null)
        {
            return AssignmentModes.Either;
        }

        if (category.AssignmentModeCode != AssignmentModes.Either)
        {
            return category.AssignmentModeCode;
        }

        foreach (var ancestorId in await data.GetCategoryAncestorIdsAsync(categoryId, cancellationToken).ConfigureAwait(false))
        {
            var ancestor = await data.FindCategoryAsync(ancestorId, cancellationToken).ConfigureAwait(false);
            if (ancestor is not null && ancestor.AssignmentModeCode != AssignmentModes.Either)
            {
                return ancestor.AssignmentModeCode;
            }
        }

        return AssignmentModes.Either;
    }
}
