using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inventory.Desktop.Api;
using Inventory.Desktop.Localization;

namespace Inventory.Desktop.ViewModels.Infrastructure;

/// <summary>
/// The selected-soldier "record preview" used by every workflow that picks a soldier (lookup + quick view):
/// the chosen record stays stable while the rest of the form changes, and the permitted detail loads on demand from the API.
/// </summary>
public sealed partial class SoldierPreview(Func<Guid, CancellationToken, Task<SoldierSummary>> load, Action? cleared = null) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSoldier), nameof(Initials), nameof(Line))]
    public partial SoldierListItem? Soldier { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasItems), nameof(NothingOnCharge))]
    public partial SoldierSummary? Summary { get; private set; }

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string? Error { get; private set; }

    public bool HasSoldier => Soldier is not null;

    public bool HasItems => Summary?.ItemsOnCharge.Count > 0;

    public bool NothingOnCharge => Summary is { ItemsOnCharge.Count: 0 };

    public string Initials
    {
        get
        {
            var parts = (Soldier?.FullName ?? string.Empty).Split([' ', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? "?" : string.Concat(parts.Take(2).Select(p => char.ToUpperInvariant(p[0])));
        }
    }

    /// <summary>Identity line that tells two soldiers of the same name apart: number, rank and unit.</summary>
    public string Line => Soldier is null ? string.Empty : string.Join("  ·  ", new[] { Soldier.PersonnelNumber, Soldier.RankName, Soldier.UnitName }.Where(x => !string.IsNullOrWhiteSpace(x)));

    /// <summary>Shows a soldier (null hides the card). Details are closed until asked for.</summary>
    public void Select(SoldierListItem? soldier)
    {
        if (soldier?.PersonId == Soldier?.PersonId)
        {
            return;
        }

        Soldier = soldier;
        Summary = null;
        Error = null;
        IsOpen = false;
    }

    /// <summary>Shows the soldier and opens the details at once (the "Details" link beside a list row).</summary>
    public async Task ShowAsync(SoldierListItem soldier)
    {
        Select(soldier);
        await ToggleAsync(CancellationToken.None);
    }

    [RelayCommand]
    private async Task ToggleAsync(CancellationToken ct)
    {
        if (Soldier is not { } soldier)
        {
            return;
        }

        if (IsOpen && Summary is not null)
        {
            IsOpen = false;
            return;
        }

        IsOpen = true;
        IsLoading = true;
        Error = null;
        try
        {
            var summary = await load(soldier.PersonId, ct);
            if (Soldier?.PersonId == summary.PersonId)
            {
                Summary = summary;
            }
        }
        catch (ApiException)
        {
            Error = Loc.Instance["Soldier.Preview.Error"];
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void Clear()
    {
        Select(null);
        cleared?.Invoke();
    }
}
