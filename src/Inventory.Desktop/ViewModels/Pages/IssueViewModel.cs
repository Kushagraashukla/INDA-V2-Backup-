using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inventory.Desktop.Api;
using Inventory.Desktop.Services;
using Inventory.Desktop.ViewModels.Infrastructure;

namespace Inventory.Desktop.ViewModels.Pages;

/// <summary>Stock available to issue from the chosen store: one serial, or an item/lot with its free quantity.</summary>
public sealed partial class AvailableStock(Guid itemTypeId, string item, string code, Guid? serializedItemId, string? serial, Guid? lotId, string? lot, int available) : ObservableObject
{
    public Guid ItemTypeId { get; } = itemTypeId;

    public string Item { get; } = item;

    public string Code { get; } = code;

    public Guid? SerializedItemId { get; } = serializedItemId;

    public string? Serial { get; } = serial;

    public Guid? LotId { get; } = lotId;

    public string? Lot { get; } = lot;

    public int Available { get; } = available;

    public bool IsSerialized => SerializedItemId is not null;

    public string Identity => Serial ?? (Lot is null ? "—" : Localization.Loc.Instance.Format("Receive.Review.Lot", Lot));

    /// <summary>Serialized: tick to issue.</summary>
    [ObservableProperty]
    public partial bool Selected { get; set; }

    /// <summary>Quantity items: how many to issue (blank = none).</summary>
    [ObservableProperty]
    public partial string? IssueQuantity { get; set; }

    public int? Chosen => IsSerialized ? (Selected ? 1 : null)
        : int.TryParse(IssueQuantity?.Trim(), out var q) && q > 0 ? q : null;
}

/// <summary>
/// Issue equipment to a person on an assignment (the API creates the assignment and its issue
/// document; this client then submits it). Only stock that is in the store and not already
/// assigned can be chosen. Team issues need a team list the API does not provide yet (gap G-04).
/// </summary>
public sealed partial class IssueViewModel(PageContext context) : WorkflowViewModel(context)
{
    private List<AvailableStock> _available = [];

    /// <summary>Soldiers are registered on the Personnel page; the shortcut is offered only to those allowed to register.</summary>
    public bool CanAddSoldier => Session.Can(Capability.PersonnelManage) && Session.Can(Capability.PersonnelView);

    [RelayCommand]
    private Task AddSoldierAsync() => NavigateAsync(PageKey.Personnel, "register");

    public override string TitleKey => "Nav.Issue";

    public override string GroupKey => "Nav.Group.Stock";

    public override string? SubtitleKey => "Issue.Subtitle";

    public IReadOnlyList<StoreListItem> Stores => Reference.Stores.Where(s => s.IsActive).ToList();

    public IReadOnlyList<PersonListItem> People => Reference.People.Where(p => p.StatusCode == "ACTIVE").ToList();

    public ObservableCollection<AvailableStock> Available { get; } = [];

    public bool CanPickPeople => Session.Can(Capability.PersonnelView);

    [ObservableProperty]
    public partial StoreListItem? FromStore { get; set; }

    [ObservableProperty]
    public partial PersonListItem? Person { get; set; }

    /// <summary>Issue to a team instead of one person (the API then requires a responsible person).</summary>
    [ObservableProperty]
    public partial bool IssueToTeam { get; set; }

    public ObservableCollection<TeamListItem> Teams { get; } = [];

    [ObservableProperty]
    public partial TeamListItem? Team { get; set; }

    [ObservableProperty]
    public partial PersonListItem? ResponsiblePerson { get; set; }

    private string HolderName => IssueToTeam ? Team?.Name ?? "—" : Person?.FullName ?? "—";

    [ObservableProperty]
    public partial DateTime? StartDate { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial DateTime? ExpectedEndDate { get; set; }

    [ObservableProperty]
    public partial string? AuthorizationReference { get; set; }

    [ObservableProperty]
    public partial string? StockSearch { get; set; }

    [ObservableProperty]
    public partial bool IsLoadingStock { get; set; }

    // ---- category cascade: Category > Sub-category > Item ----
    public ObservableCollection<CategoryListItem> RootCategories { get; } = [];

    public ObservableCollection<CategoryListItem> SubCategories { get; } = [];

    public ObservableCollection<ItemTypeListItem> ItemChoices { get; } = [];

    [ObservableProperty]
    public partial CategoryListItem? SelectedRoot { get; set; }

    [ObservableProperty]
    public partial CategoryListItem? SelectedSub { get; set; }

    [ObservableProperty]
    public partial ItemTypeListItem? SelectedItem { get; set; }

    public bool HasSubCategories => SubCategories.Count > 0;

    /// <summary>INDIVIDUAL / TEAM / EITHER for the category that is currently picked (nearest ancestor that is not EITHER).</summary>
    public string PickedMode => ModeOfCategory(SelectedItem?.CategoryId ?? SelectedSub?.Id ?? SelectedRoot?.Id);

    public bool HolderLocked => PickedMode != "EITHER";

    public bool HolderIsFree => !HolderLocked;

    public bool ShowTeamNote => PickedMode == "TEAM";

    public bool ShowIndividualNote => PickedMode == "INDIVIDUAL";

    public bool ShowNoTeams => ShowTeamNote && Teams.Count == 0;

    public bool ShowHolderSwitch => HolderIsFree && Teams.Count > 0;

    private Dictionary<Guid, CategoryListItem> CategoryById => Reference.Categories.ToDictionary(c => c.Id);

    private string ModeOfCategory(Guid? categoryId) => CategoryModes.Resolve(Reference.Categories, categoryId);

    private ItemTypeListItem? ItemOf(Guid itemTypeId) => Reference.ItemTypes.FirstOrDefault(i => i.Id == itemTypeId);

    private bool IsInBranch(Guid categoryId, Guid branchId)
    {
        var byId = CategoryById;
        Guid? current = categoryId;
        while (current is { } id)
        {
            if (id == branchId)
            {
                return true;
            }

            current = byId.TryGetValue(id, out var c) ? c.ParentCategoryId : null;
        }

        return false;
    }

    private void RebuildCategoryChoices()
    {
        var stocked = _available.Select(a => ItemOf(a.ItemTypeId)).Where(i => i is not null).Select(i => i!).DistinctBy(i => i.Id).ToList();
        var wanted = Reference.Categories.Where(c => c.IsActive && stocked.Any(i => IsInBranch(i.CategoryId, c.Id))).ToList();
        var roots = wanted.Where(c => c.ParentCategoryId is null || wanted.All(w => w.Id != c.ParentCategoryId)).OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToList();
        var keepRoot = SelectedRoot is { } r && roots.Any(x => x.Id == r.Id) ? r : null;
        RootCategories.Clear();
        foreach (var c in roots)
        {
            RootCategories.Add(c);
        }

        SelectedRoot = keepRoot is null ? null : RootCategories.First(x => x.Id == keepRoot.Id);
        RebuildSubAndItems();
    }

    private void RebuildSubAndItems()
    {
        var stocked = _available.Select(a => ItemOf(a.ItemTypeId)).Where(i => i is not null).Select(i => i!).DistinctBy(i => i.Id).ToList();
        SubCategories.Clear();
        if (SelectedRoot is { } root)
        {
            foreach (var c in Reference.Categories.Where(c => c.IsActive && c.ParentCategoryId == root.Id && stocked.Any(i => IsInBranch(i.CategoryId, c.Id)))
                         .OrderBy(c => c.SortOrder).ThenBy(c => c.Name))
            {
                SubCategories.Add(c);
            }
        }

        if (SelectedSub is { } sub && SubCategories.All(c => c.Id != sub.Id))
        {
            SelectedSub = null;
        }

        var branch = SelectedSub?.Id ?? SelectedRoot?.Id;
        ItemChoices.Clear();
        foreach (var i in stocked.Where(i => branch is null || IsInBranch(i.CategoryId, branch.Value)).OrderBy(i => i.Nomenclature, StringComparer.CurrentCultureIgnoreCase))
        {
            ItemChoices.Add(i);
        }

        if (SelectedItem is { } item && ItemChoices.All(i => i.Id != item.Id))
        {
            SelectedItem = null;
        }

        OnPropertyChanged(nameof(HasSubCategories));
        RefreshHolderMode();
    }

    private void RefreshHolderMode()
    {
        if (PickedMode == "TEAM")
        {
            IssueToTeam = true;
        }
        else if (PickedMode == "INDIVIDUAL")
        {
            IssueToTeam = false;
        }

        OnPropertyChanged(nameof(PickedMode));
        OnPropertyChanged(nameof(HolderLocked));
        OnPropertyChanged(nameof(HolderIsFree));
        OnPropertyChanged(nameof(ShowTeamNote));
        OnPropertyChanged(nameof(ShowIndividualNote));
        OnPropertyChanged(nameof(ShowHolderSwitch));
        OnPropertyChanged(nameof(ShowNoTeams));
    }

    partial void OnSelectedRootChanged(CategoryListItem? value)
    {
        SelectedSub = null;
        SelectedItem = null;
        RebuildSubAndItems();
        ApplyStockFilter();
    }

    partial void OnSelectedSubChanged(CategoryListItem? value)
    {
        SelectedItem = null;
        RebuildSubAndItems();
        ApplyStockFilter();
    }

    partial void OnSelectedItemChanged(ItemTypeListItem? value)
    {
        RefreshHolderMode();
        ApplyStockFilter();
    }

    [RelayCommand]
    private void ClearCategory()
    {
        SelectedRoot = null;
    }

    /// <summary>Pre-selects a person (e.g. "issue replacement" after a return).</summary>
    public override Task OnNavigatedToAsync(object? parameter, CancellationToken ct)
    {
        if (parameter is Guid personId)
        {
            Person = People.FirstOrDefault(p => p.Id == personId);
        }

        FromStore ??= Stores.Count == 1 ? Stores[0] : null;
        return LoadTeamsThenBaseAsync(parameter, ct);
    }

    private async Task LoadTeamsThenBaseAsync(object? parameter, CancellationToken ct)
    {
        Teams.Clear();
        if (CanPickPeople)
        {
            try
            {
                foreach (var team in (await Api.TeamsAsync(UnitId, ct)).Where(t => t.IsActive))
                {
                    Teams.Add(team);
                }
            }
            catch (ApiException ex) when (ex.Kind == ApiErrorKind.Forbidden)
            {
                // teams not readable: issue to persons only
            }
        }

        OnPropertyChanged(nameof(ShowHolderSwitch));
        OnPropertyChanged(nameof(ShowNoTeams));
        await base.OnNavigatedToAsync(parameter, ct);
    }

    partial void OnFromStoreChanged(StoreListItem? value) => _ = LoadStockAsync();

    partial void OnStockSearchChanged(string? value) => ApplyStockFilter();

    private async Task LoadStockAsync()
    {
        _available = [];
        Available.Clear();
        if (FromStore is null)
        {
            return;
        }

        IsLoadingStock = true;
        await RunActionAsync(async () =>
        {
            var holdings = await Api.StoreHoldingsAsync(FromStore.Id, CancellationToken.None);
            _available = holdings
                .Where(h => h.PresenceCode == "IN_STORE" && h.AssignedPersonId is null && h.AssignedTeamId is null && h.Quantity > 0)
                .GroupBy(h => (h.ItemTypeId, h.ItemCode, h.Nomenclature, h.SerializedItemId, h.SerialNumber, h.LotId, h.LotNumber))
                .Select(g => new AvailableStock(g.Key.ItemTypeId, g.Key.Nomenclature, g.Key.ItemCode, g.Key.SerializedItemId, g.Key.SerialNumber, g.Key.LotId, g.Key.LotNumber, g.Sum(h => h.Quantity)))
                .OrderBy(a => a.Item, StringComparer.CurrentCultureIgnoreCase).ThenBy(a => a.Serial ?? a.Lot, StringComparer.OrdinalIgnoreCase)
                .ToList();
        });
        IsLoadingStock = false;
        RebuildCategoryChoices();
        ApplyStockFilter();
    }

    private void ApplyStockFilter()
    {
        var term = StockSearch?.Trim();
        Available.Clear();
        var branch = SelectedSub?.Id ?? SelectedRoot?.Id;
        foreach (var a in _available.Where(a => (SelectedItem is null || a.ItemTypeId == SelectedItem.Id)
            && (branch is null || (ItemOf(a.ItemTypeId) is { } it && IsInBranch(it.CategoryId, branch.Value)))).Where(a => string.IsNullOrEmpty(term) || a.Item.Contains(term, StringComparison.OrdinalIgnoreCase)
            || a.Code.Contains(term, StringComparison.OrdinalIgnoreCase) || (a.Serial?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)))
        {
            Available.Add(a);
        }
    }

    private IEnumerable<AvailableStock> Chosen => _available.Where(a => a.Chosen is not null);

    protected override void Validate()
    {
        if (IssueToTeam)
        {
            if (Team is null)
            {
                Problems.Add(L["Issue.Problem.Team"]);
            }

            if (ResponsiblePerson is null)
            {
                Problems.Add(L["Issue.Problem.Responsible"]);
            }
        }
        else if (Person is null)
        {
            Problems.Add(L["Issue.Problem.Person"]);
        }

        if (FromStore is null)
        {
            Problems.Add(L["Issue.Problem.Store"]);
        }

        if (string.IsNullOrWhiteSpace(AuthorizationReference))
        {
            Problems.Add(L["Issue.Problem.Authority"]);
        }

        if (string.IsNullOrWhiteSpace(SourceReference))
        {
            Problems.Add(L["Issue.Problem.Source"]);
        }

        if (StartDate is null)
        {
            Problems.Add(L["Issue.Problem.Start"]);
        }
        else if (ExpectedEndDate is { } end && end.Date < StartDate.Value.Date)
        {
            Problems.Add(L["Issue.Problem.End"]);
        }

        EffectiveAtUtc();
        foreach (var a in _available.Where(a => !a.IsSerialized && !string.IsNullOrWhiteSpace(a.IssueQuantity)))
        {
            if (a.Chosen is not { } q)
            {
                Problems.Add(L.Format("Issue.Problem.Quantity", a.Item));
            }
            else if (q > a.Available)
            {
                Problems.Add(L.Format("Issue.Problem.TooMany", a.Item, a.Available));
            }
        }

        if (!Chosen.Any())
        {
            Problems.Add(L["Issue.Problem.Nothing"]);
        }

        foreach (var a in Chosen)
        {
            var mode = ModeOfCategory(ItemOf(a.ItemTypeId)?.CategoryId);
            if (mode == "INDIVIDUAL" && IssueToTeam)
            {
                Problems.Add(L.Format("Issue.Problem.ModeIndividual", a.Item));
            }
            else if (mode == "TEAM" && !IssueToTeam)
            {
                Problems.Add(L.Format("Issue.Problem.ModeTeam", a.Item));
            }
        }
    }

    protected override void BuildReview()
    {
        ReviewHeadline = L.Format("Issue.Review.Headline", Chosen.Sum(a => a.Chosen!.Value), HolderName);
        ReviewConsequence = L[IssueToTeam ? "Issue.Review.Consequence.Team" : "Issue.Review.Consequence"];
        if (IssueToTeam)
        {
            Fact("Issue.Field.Team", $"{Team!.Name} ({Team.TeamCode})");
            Fact("Issue.Field.Responsible", $"{ResponsiblePerson!.FullName} ({ResponsiblePerson.PersonnelNumber})");
        }
        else
        {
            Fact("Issue.Field.Person", $"{Person!.FullName} ({Person.PersonnelNumber})");
        }
        Fact("Issue.Field.Records", L.Format("Issue.Review.Separate", Chosen.Count()));
        Fact("Issue.Field.Store", FromStore!.Name);
        Fact("Issue.Field.Start", StartDate?.ToString("dd MMM yyyy", L.Culture));
        Fact("Issue.Field.End", ExpectedEndDate?.ToString("dd MMM yyyy", L.Culture) ?? L["Issue.NoEnd"]);
        Fact("Workflow.Field.When", EffectiveText);
        Fact("Issue.Field.Authorization", AuthorizationReference);
        foreach (var a in Chosen)
        {
            ReviewFacts.Add(new ReviewFact($"{a.Item} ({a.Code})", a.IsSerialized ? L.Format("Issue.Review.Serial", a.Serial) : L.Format("Receive.Review.Quantity", a.Chosen)));
        }
    }

    private readonly Dictionary<string, DocumentCreated> _issued = [];

    /// <summary>One item = one record: every chosen serial or quantity line becomes its own assignment and issue document.</summary>
    protected override async Task SubmitCoreAsync(CancellationToken ct)
    {
        var chosen = Chosen.ToList();
        DateOnly? end = ExpectedEndDate is { } e ? DateOnly.FromDateTime(e) : null;
        var done = new List<DocumentCreated>();
        var waiting = 0;
        for (var n = 0; n < chosen.Count; n++)
        {
            var a = chosen[n];
            var step = $"issue{n}";
            if (!_issued.TryGetValue(KeyFor(step), out var draft))
            {
                var line = new DocumentLineInput(a.ItemTypeId, a.Chosen!.Value, a.SerializedItemId, a.LotId);
                var created = await Api.IssueAsync(
                    new IssueOnAssignment(UnitId, FromStore!.Id, IssueToTeam ? null : Person!.Id, IssueToTeam ? Team!.Id : null, EffectiveAtUtc()!.Value, DateOnly.FromDateTime(StartDate!.Value), [line],
                        end, ResponsiblePersonId: IssueToTeam ? ResponsiblePerson!.Id : null, AuthorizationReference: Trim(AuthorizationReference),
                        SourceReference: Trim(SourceReference), Remarks: Trim(Remarks)),
                    ct,
                    KeyFor(step));
                await Api.AcknowledgePersonAsync(created.IssueDocumentId, null, ct, KeyFor($"{step}:ack"));
                var result = await Api.SubmitDocumentAsync(created.IssueDocumentId, ct, KeyFor($"{step}:submit"));
                draft = new DocumentCreated(created.IssueDocumentId, created.DocumentNumber);
                _issued[KeyFor(step)] = draft;
                if (result.StatusCode != "POSTED")
                {
                    waiting++;
                }
            }

            done.Add(draft);
        }

        ResultDocumentId = done[0].DocumentId;
        ResultNumber = done.Count == 1 ? done[0].DocumentNumber : L.Format("Issue.Done.Count", done.Count);
        ResultStatus = waiting == 0 ? "POSTED" : "SUBMITTED";
        ResultHeadline = done.Count == 1
            ? L.Format(waiting == 0 ? "Workflow.Done.Posted" : "Workflow.Done.Waiting", L["Kind.ISSUE"], done[0].DocumentNumber)
            : L.Format("Issue.Done.Many", done.Count);
        ResultDetail = done.Count == 1
            ? L[waiting == 0 ? "Workflow.Done.Posted.Detail" : "Workflow.Done.Waiting.Detail"]
            : L.Format("Issue.Done.Many.Detail", string.Join(", ", done.Select(d => d.DocumentNumber)));
    }

    protected override void ResetForm()
    {
        Person = null;
        Team = null;
        ResponsiblePerson = null;
        ExpectedEndDate = null;
        AuthorizationReference = SourceReference = Remarks = StockSearch = null;
        _issued.Clear();
        SelectedRoot = null;
        _ = LoadStockAsync();
    }

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
