using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inventory.Desktop.Api;
using Inventory.Desktop.Localization;
using Inventory.Desktop.Services;
using Inventory.Desktop.ViewModels.Infrastructure;

namespace Inventory.Desktop.ViewModels.Pages;

/// <summary>Receipt code lists shared by the Workflow 5 pages.</summary>
internal static class ReceiptCodes
{
    public static readonly string[] Types = ["SUPPLY_ORDER", "TRANSFER", "WORKSHOP_RETURN"];

    public static readonly string[] Checks = ["DOCUMENTS", "CONSIGNOR_AUTHORITY", "PHYSICAL_ITEMS"];

    public static readonly string[] Stages = ["EXPECTED_RECEIPT", "BOARD_VERIFICATION", "DRAFT_VOUCHER", "QM_ACCEPTANCE", "KOTE_CUSTODY", "COMPLETED"];
}

/// <summary>A choice shown in a combo box: a code and its plain-language label.</summary>
public sealed record CodeChoice(string Code, string Label);

/// <summary>A receipt list row with the stage already in plain language.</summary>
public sealed record ReceiptRow(Guid Id, string ReceiptNumber, string Consignor, string AuthorityReference, DateOnly ExpectedOn, int ExpectedQuantity, string StageLabel, string? NextResponsible);

/// <summary>Workflow 5: every receipt of new arms and equipment for the working unit, with where each one stands.</summary>
public sealed partial class ReceiptsViewModel(PageContext context) : PageViewModel(context)
{
    public override string TitleKey => "Nav.Receipts";

    public override string GroupKey => "Nav.Group.Stock";

    public override string? SubtitleKey => "Receipts.Subtitle";

    public ObservableCollection<ReceiptRow> Rows { get; } = [];

    public IReadOnlyList<CodeChoice> Statuses { get; } =
    [
        new(string.Empty, Loc.Instance["Receipts.Status.All"]),
        new("EXPECTED", Loc.Instance["Receipts.Status.EXPECTED"]),
        new("CERTIFIED", Loc.Instance["Receipts.Status.CERTIFIED"]),
        new("DRAFTED", Loc.Instance["Receipts.Status.DRAFTED"]),
        new("CANCELLED", Loc.Instance["Receipts.Status.CANCELLED"]),
    ];

    private CodeChoice? _status;

    public CodeChoice? Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                _ = LoadSafelyAsync(CancellationToken.None);
            }
        }
    }

    [ObservableProperty]
    public partial string? Search { get; set; }

    [ObservableProperty]
    public partial string Count { get; set; } = string.Empty;

    public bool CanRegister => Session.Can(Capability.ReceiptRegister);

    internal static string NextLabel(string code) => L[$"Receipt.Next.{code}"];

    public override Task OnNavigatedToAsync(object? parameter, CancellationToken ct)
    {
        if (_status is null)
        {
            _status = Statuses[0];
            OnPropertyChanged(nameof(Status));
        }

        return base.OnNavigatedToAsync(parameter, ct);
    }

    protected override async Task<bool> LoadAsync(CancellationToken ct)
    {
        var rows = await Api.ReceiptsAsync(UnitId, string.IsNullOrEmpty(Status?.Code) ? null : Status.Code, null, Search, ct);
        Rows.Clear();
        foreach (var row in rows)
        {
            Rows.Add(new ReceiptRow(row.Id, row.ReceiptNumber, row.Consignor, row.AuthorityReference, row.ExpectedOn, row.ExpectedQuantity, L[$"Receipts.Stage.{row.Stage}"], row.NextResponsible is { } next ? NextLabel(next) : null));
        }

        Count = L.Format("Receipts.Count", rows.Count);
        return rows.Count > 0;
    }

    [RelayCommand]
    private Task SearchNowAsync() => LoadSafelyAsync(CancellationToken.None);

    [RelayCommand]
    private Task OpenAsync(ReceiptRow? row) => row is null ? Task.CompletedTask : NavigateAsync(PageKey.Receipt, row.Id);

    [RelayCommand]
    private Task NewAsync() => NavigateAsync(PageKey.ReceiptNew);
}

/// <summary>One expected line on the new-receipt form.</summary>
public sealed partial class NewReceiptLine : ObservableObject
{
    [ObservableProperty]
    public partial ItemTypeListItem? Item { get; set; }

    [ObservableProperty]
    public partial string Quantity { get; set; } = "1";

    [ObservableProperty]
    public partial string? Serials { get; set; }

    [ObservableProperty]
    public partial string? DocumentReference { get; set; }
}

/// <summary>Step 1: the Quartermaster registers what is expected, under whose authority, before anything arrives.</summary>
public sealed partial class NewReceiptViewModel(PageContext context) : PageViewModel(context)
{
    private string _key = Guid.NewGuid().ToString("N");

    public override string TitleKey => "Receipts.New.Title";

    public override string GroupKey => "Nav.Group.Stock";

    public override string? SubtitleKey => "Receipts.New.Subtitle";

    public IReadOnlyList<CodeChoice> Types { get; } = ReceiptCodes.Types.Select(t => new CodeChoice(t, Loc.Instance[$"Receipts.Type.{t}"])).ToList();

    public IReadOnlyList<StoreListItem> Stores => Reference.Stores.Where(s => s.IsActive).ToList();

    public IReadOnlyList<ItemTypeListItem> Items => Reference.ItemTypes.Where(i => i.IsActive).OrderBy(i => i.Nomenclature, StringComparer.CurrentCultureIgnoreCase).ToList();

    public ObservableCollection<NewReceiptLine> Lines { get; } = [];

    [ObservableProperty]
    public partial CodeChoice? Type { get; set; }

    [ObservableProperty]
    public partial StoreListItem? Store { get; set; }

    [ObservableProperty]
    public partial DateTime? ExpectedOn { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial string? Consignor { get; set; }

    [ObservableProperty]
    public partial string? AuthorityReference { get; set; }

    [ObservableProperty]
    public partial DateTime? AuthorityDate { get; set; }

    [ObservableProperty]
    public partial string? Remarks { get; set; }

    protected override Task<bool> LoadAsync(CancellationToken ct)
    {
        if (Lines.Count == 0)
        {
            Lines.Add(new NewReceiptLine());
        }

        Type ??= Types[0];
        Store ??= Stores.Count == 1 ? Stores[0] : null;
        return Task.FromResult(true);
    }

    [RelayCommand]
    private void AddLine() => Lines.Add(new NewReceiptLine());

    [RelayCommand]
    private void RemoveLine(NewReceiptLine? line)
    {
        if (line is not null && Lines.Count > 1)
        {
            Lines.Remove(line);
        }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct)
    {
        ActionMessage = null;
        if (Type is null || Store is null || ExpectedOn is null || AuthorityDate is null || string.IsNullOrWhiteSpace(AuthorityReference) || string.IsNullOrWhiteSpace(Consignor))
        {
            ActionMessage = UserMessage.Validation(L["Receipts.New.Missing"]);
            return;
        }

        var lines = new List<ExpectedReceiptLineInput>();
        foreach (var line in Lines)
        {
            if (line.Item is null || !int.TryParse(line.Quantity, out var qty) || qty < 1)
            {
                ActionMessage = UserMessage.Validation(L["Receipts.New.LineMissing"]);
                return;
            }

            lines.Add(new ExpectedReceiptLineInput(line.Item.Id, qty, string.IsNullOrWhiteSpace(line.Serials) ? null : line.Serials.Trim(), string.IsNullOrWhiteSpace(line.DocumentReference) ? null : line.DocumentReference.Trim()));
        }

        IdResponse? created = null;
        var command = new CreateExpectedReceipt(UnitId, Store.Id, Type.Code, DateOnly.FromDateTime(ExpectedOn.Value), null, Consignor.Trim(), AuthorityReference.Trim(),
            DateOnly.FromDateTime(AuthorityDate.Value), string.IsNullOrWhiteSpace(Remarks) ? null : Remarks.Trim(), lines);
        if (!await RunActionAsync(async () => created = await Api.CreateReceiptAsync(command, ct, _key)))
        {
            return;
        }

        _key = Guid.NewGuid().ToString("N");
        Announce(UserMessage.Success(L["Receipts.Created"], L["Receipts.Created.Detail"]), L["Receipts.Created"]);
        Lines.Clear();
        await NavigateAsync(PageKey.Receipt, created!.Id);
    }

    [RelayCommand]
    private Task BackAsync() => NavigateAsync(PageKey.Receipts);
}

/// <summary>One step of the horizontal process bar.</summary>
public sealed record StageStep(string Label, string State);

/// <summary>One of the three board checks, with the result recorded so far.</summary>
public sealed partial class CheckRow(string code, string label, string? result, string? remarks, string? by) : ObservableObject
{
    public string Code { get; } = code;

    public string Label { get; } = label;

    public string? RecordedBy { get; } = by;

    [ObservableProperty]
    public partial string? Result { get; set; } = result;

    public bool IsPass { get => Result == "PASS"; set => Pick(value, "PASS"); }

    public bool IsFail { get => Result == "FAIL"; set => Pick(value, "FAIL"); }

    public bool IsNa { get => Result == "NOT_APPLICABLE"; set => Pick(value, "NOT_APPLICABLE"); }

    partial void OnResultChanged(string? value)
    {
        OnPropertyChanged(nameof(IsPass));
        OnPropertyChanged(nameof(IsFail));
        OnPropertyChanged(nameof(IsNa));
    }

    private void Pick(bool on, string code)
    {
        if (on)
        {
            Result = code;
        }
    }

    [ObservableProperty]
    public partial string? Remarks { get; set; } = remarks;
}

/// <summary>
/// The receipt workspace: process bar on top, what is blocking the next step, the checks, the board members and the actions this
/// person may take now. The screen only offers actions the server says this user may take; the server enforces them again.
/// </summary>
public sealed partial class ReceiptViewModel(PageContext context) : PageViewModel(context)
{
    private Guid _id;

    public override string TitleKey => "Receipt.Title";

    public override string GroupKey => "Nav.Group.Stock";

    public ObservableCollection<StageStep> Steps { get; } = [];

    public ObservableCollection<CheckRow> Checks { get; } = [];

    [ObservableProperty]
    public partial ReceiptDetail? Detail { get; set; }

    [ObservableProperty]
    public partial string? MyRemarks { get; set; }

    public string Heading => Detail is { } d ? d.ReceiptNumber : string.Empty;

    public string TypeLabel => Detail is { } d ? L[$"Receipts.Type.{d.ReceiptTypeCode}"] : string.Empty;

    public string StageLabel => Detail is { } d ? L[$"Receipts.Stage.{d.Stage}"] : string.Empty;

    public string BlockersText => Detail is { Blockers.Count: > 0 } d ? string.Join(Environment.NewLine, d.Blockers.Select(BlockerText)) : string.Empty;

    private static string BlockerText(string code)
    {
        var parts = code.Split('|', 2);
        return parts[0] switch
        {
            "NO_BOARD" => L["Receipt.Blocker.NO_BOARD"],
            "CHECKS_MISSING" => L.Format("Receipt.Blocker.CHECKS_MISSING", parts[1]),
            "CHECK_FAILED" => L["Receipt.Blocker.CHECK_FAILED"],
            "WAITING" => L.Format("Receipt.Blocker.WAITING", parts[1]),
            _ => code,
        };
    }

    public bool HasBlockers => Detail is { Blockers.Count: > 0 };

    public string NextText => Detail?.NextResponsible is { Length: > 0 } n ? L.Format("Receipt.Next", ReceiptsViewModel.NextLabel(n)) : string.Empty;

    public bool CanRecordCheck => Has("RECORD_CHECK");

    public bool CanParticipate => Has("PARTICIPATE");

    public bool CanCertify => Has("CERTIFY");

    public bool CanAssignBoard => Has("ASSIGN_BOARD");

    public bool CanCancel => Has("CANCEL");

    public bool CanSetBoard => CanAssignBoard && Session.Can(Capability.SettingsManage);

    public bool CanPrepareVoucher => Has("PREPARE_VOUCHER");

    public bool CanAccept => Has("ACCEPT");

    public bool CanTakeCustody => Has("TAKE_CUSTODY");

    public ObservableCollection<ReceivedRow> Received { get; } = [];

    public ObservableCollection<ReceiptDifferenceRow> Discrepancies { get; } = [];

    public bool HasAcceptance => Detail?.AcceptedAt is not null;

    public bool HasDiscrepancies => Discrepancies.Count > 0;

    public string AccountText => Detail is { AcceptedAt: { } at } d ? L.Format("Receipt.Received.Account", d.AcceptedBy ?? "—", at.ToLocalTime().ToString("dd MMM yyyy HH:mm", System.Globalization.CultureInfo.CurrentCulture)) : string.Empty;

    public string CustodyText => Detail switch
    {
        { CustodyAt: { } at } d => L.Format("Receipt.Received.Custody", d.CustodyBy ?? "—", at.ToLocalTime().ToString("dd MMM yyyy HH:mm", System.Globalization.CultureInfo.CurrentCulture)),
        { AcceptedAt: not null } => L["Receipt.Received.CustodyWaiting"],
        _ => string.Empty,
    };

    public bool IsCancelled => Detail?.StatusCode == "CANCELLED";

    public string CancelledText => Detail is { StatusCode: "CANCELLED" } d ? L.Format("Receipt.Cancelled.Banner", d.CancelReason ?? "—") : string.Empty;

    public bool CanOpenVoucher => Detail is { } d && d.StatusCode != "CANCELLED" && (CanPrepareVoucher || d.DocumentId is not null);

    public string VoucherButton => CanPrepareVoucher ? L["Receipt.Voucher.Prepare"] : L["Receipt.Voucher.View"];

    private bool Has(string action) => Detail?.Actions.Contains(action) == true;

    public override Task OnNavigatedToAsync(object? parameter, CancellationToken ct)
    {
        if (parameter is Guid id)
        {
            _id = id;
        }

        return base.OnNavigatedToAsync(parameter, ct);
    }

    protected override async Task<bool> LoadAsync(CancellationToken ct)
    {
        var d = await Api.ReceiptAsync(_id, ct);
        Detail = d;

        Steps.Clear();
        var current = Array.IndexOf(ReceiptCodes.Stages, d.Stage);
        for (var i = 0; i < ReceiptCodes.Stages.Length; i++)
        {
            var state = d.StatusCode == "CANCELLED" ? "Upcoming" : i < current ? "Done" : i == current ? "Current" : "Upcoming";
            Steps.Add(new StageStep(L[$"Receipts.Stage.{ReceiptCodes.Stages[i]}"], state));
        }

        Received.Clear();
        if (d.AcceptedAt is not null && d.DocumentId is not null)
        {
            foreach (var line in (await Api.ReceiptVoucherAsync(_id, ct)).Lines)
            {
                Received.Add(new ReceivedRow(line.Nomenclature, line.AssetId ?? "—", line.SerialNumber ?? "—", line.Quantity));
            }
        }

        Discrepancies.Clear();
        foreach (var x in d.Discrepancies ?? [])
        {
            Discrepancies.Add(new ReceiptDifferenceRow(x.DiscrepancyNumber, L[$"Receipt.Disc.Type.{x.TypeCode}"], x.Nomenclature, x.AssetId ?? x.SerialNumber ?? "—", x.QuantityDifference, L[$"Receipt.Disc.Status.{x.StatusCode}"]));
        }

        Checks.Clear();
        foreach (var code in ReceiptCodes.Checks)
        {
            var existing = d.Checks.FirstOrDefault(c => c.CheckCode == code);
            Checks.Add(new CheckRow(code, L[$"Receipts.Check.{code}"], existing?.ResultCode, existing?.Remarks, existing?.CheckedBy));
        }

        foreach (var name in new[]
        {
            nameof(Heading), nameof(TypeLabel), nameof(StageLabel), nameof(BlockersText), nameof(HasBlockers), nameof(NextText), nameof(CanRecordCheck), nameof(CanParticipate),
            nameof(CanCertify), nameof(CanAssignBoard), nameof(CanSetBoard), nameof(CanCancel), nameof(CanPrepareVoucher), nameof(IsCancelled), nameof(CanOpenVoucher), nameof(VoucherButton), nameof(CancelledText),
            nameof(CanAccept), nameof(CanTakeCustody), nameof(HasAcceptance), nameof(HasDiscrepancies), nameof(AccountText), nameof(CustodyText),
        })
        {
            OnPropertyChanged(name);
        }

        return true;
    }

    [RelayCommand]
    private async Task SaveCheckAsync(CheckRow? row, CancellationToken ct)
    {
        if (row is null || string.IsNullOrEmpty(row.Result))
        {
            ActionMessage = UserMessage.Validation(L["Receipt.Check.PickResult"]);
            return;
        }

        if (await RunActionAsync(() => Api.RecordReceiptCheckAsync(_id, new RecordReceiptCheck(row.Code, row.Result, string.IsNullOrWhiteSpace(row.Remarks) ? null : row.Remarks.Trim()), ct)))
        {
            Announce(UserMessage.Success(L["Receipt.Check.Saved"], L["Receipt.Check.Saved.Detail"]), L["Receipt.Check.Saved"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private async Task ParticipateAsync(CancellationToken ct)
    {
        var ok = await Dialogs.ConfirmAsync(new ConfirmRequest(L["Receipt.Participate.Title"], L["Receipt.Participate.Message"], L["Receipt.Participate.Confirm"],
            [new(L["Receipt.F.Number"], Detail?.ReceiptNumber ?? string.Empty)]));
        if (ok && await RunActionAsync(() => Api.ParticipateInReceiptAsync(_id, MyRemarks, ct)))
        {
            Announce(UserMessage.Success(L["Receipt.Participated"], L["Receipt.Participated.Detail"]), L["Receipt.Participated"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private async Task CertifyAsync(CancellationToken ct)
    {
        var ok = await Dialogs.ConfirmAsync(new ConfirmRequest(L["Receipt.Certify.Title"], L["Receipt.Certify.Message"], L["Receipt.Certify.Confirm"],
            [new(L["Receipt.F.Number"], Detail?.ReceiptNumber ?? string.Empty)]));
        if (ok && await RunActionAsync(() => Api.CertifyReceiptAsync(_id, ct)))
        {
            Announce(UserMessage.Success(L["Receipt.Certified"], L["Receipt.Certified.Detail"]), L["Receipt.Certified"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private async Task AssignBoardAsync(CancellationToken ct)
    {
        if (await RunActionAsync(() => Api.AssignReceiptBoardAsync(_id, ct)))
        {
            Announce(UserMessage.Success(L["Receipt.BoardAssigned"]), L["Receipt.BoardAssigned"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private async Task CancelReceiptAsync(CancellationToken ct)
    {
        var reason = await Dialogs.PromptAsync(new PromptRequest(L["Receipt.Cancel.Title"], L["Receipt.Cancel.Message"], L["Receipt.Cancel.Reason"], L["Receipt.Cancel.Confirm"], IsDestructive: true));
        if (reason is not null && await RunActionAsync(() => Api.CancelReceiptAsync(_id, reason, ct)))
        {
            Announce(UserMessage.Success(L["Receipt.Cancelled"]), L["Receipt.Cancelled"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private async Task AcceptAsync(CancellationToken ct)
    {
        // The numbers come from the server (the same rule it applies on accepting); nothing is worked out here.
        var preview = (await Api.ReceiptVoucherAsync(_id, ct)).Preview ?? new AcceptancePreview(0, 0, 0);
        var mismatch = preview.ShortQuantity > 0 || preview.ExcessQuantity > 0;
        var ok = await Dialogs.ConfirmAsync(new ConfirmRequest(L["Receipt.Accept.Title"], L[mismatch ? "Receipt.Accept.MessageMismatch" : "Receipt.Accept.Message"], L["Receipt.Accept.Confirm"],
        [
            new(L["Receipt.F.Number"], Detail?.ReceiptNumber ?? string.Empty),
            new(L["Receipt.Accept.F.Accepted"], preview.AcceptedQuantity.ToString(System.Globalization.CultureInfo.CurrentCulture)),
            new(L["Receipt.Accept.F.Short"], preview.ShortQuantity.ToString(System.Globalization.CultureInfo.CurrentCulture)),
            new(L["Receipt.Accept.F.Excess"], preview.ExcessQuantity.ToString(System.Globalization.CultureInfo.CurrentCulture)),
        ]));
        if (!ok)
        {
            return;
        }

        ReceiptAcceptResult? result = null;
        if (await RunActionAsync(async () => result = await Api.AcceptReceiptAsync(_id, ct)) && result is not null)
        {
            var detail = result.DiscrepancyCount > 0 ? L.Format("Receipt.Accepted.DetailMismatch", result.AcceptedQuantity, result.DiscrepancyCount) : L.Format("Receipt.Accepted.Detail", result.AcceptedQuantity);
            Announce(UserMessage.Success(L["Receipt.Accepted"], detail), L["Receipt.Accepted"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private async Task TakeCustodyAsync(CancellationToken ct)
    {
        var ok = await Dialogs.ConfirmAsync(new ConfirmRequest(L["Receipt.TakeCustody.Title"], L["Receipt.TakeCustody.Message"], L["Receipt.TakeCustody.Confirm"],
            [new(L["Receipt.F.Number"], Detail?.ReceiptNumber ?? string.Empty)]));
        if (ok && await RunActionAsync(() => Api.TakeReceiptCustodyAsync(_id, ct)))
        {
            Announce(UserMessage.Success(L["Receipt.CustodyTaken"], L["Receipt.CustodyTaken.Detail"]), L["Receipt.CustodyTaken"], Detail?.ReceiptNumber);
            await LoadSafelyAsync(ct);
        }
    }

    [RelayCommand]
    private Task OpenVoucherAsync() => NavigateAsync(PageKey.ReceiptVoucher, _id);

    [RelayCommand]
    private Task BoardSettingsAsync() => NavigateAsync(PageKey.ReceiptBoard);

    [RelayCommand]
    private Task BackAsync() => NavigateAsync(PageKey.Receipts);
}

/// <summary>One member row of the receiving-board setting.</summary>
public sealed partial class BoardMemberRow : ObservableObject
{
    [ObservableProperty]
    public partial string RoleLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial AppointmentListItem? Appointment { get; set; }

    [ObservableProperty]
    public partial bool IsMandatory { get; set; } = true;
}

/// <summary>
/// Unit setting: who sits on the receiving board, as ordered by the CO. Saving starts a new setting from the chosen date; receipts
/// already registered keep the board they were registered with.
/// </summary>
public sealed partial class ReceiptBoardViewModel(PageContext context) : PageViewModel(context)
{
    public override string TitleKey => "Nav.ReceiptBoard";

    public override string GroupKey => "Nav.Group.Admin";

    public override string? SubtitleKey => "ReceiptBoard.Subtitle";

    public IReadOnlyList<AppointmentListItem> Appointments => Reference.Appointments.Where(a => a.IsActive && a.UnitId == UnitId).ToList();

    public ObservableCollection<BoardMemberRow> Members { get; } = [];

    [ObservableProperty]
    public partial string? OrderReference { get; set; }

    [ObservableProperty]
    public partial DateTime? EffectiveFrom { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial BoardSettingView? Current { get; set; }

    public bool HasCurrent => Current is not null;

    public string CurrentHeading => Current is { } c ? L.Format("ReceiptBoard.Current.Heading", c.OrderReference, c.EffectiveFrom) : string.Empty;

    partial void OnCurrentChanged(BoardSettingView? value)
    {
        OnPropertyChanged(nameof(HasCurrent));
        OnPropertyChanged(nameof(CurrentHeading));
    }

    protected override async Task<bool> LoadAsync(CancellationToken ct)
    {
        Current = await Api.CurrentReceivingBoardAsync(UnitId, ct);
        if (Members.Count == 0)
        {
            Members.Add(new BoardMemberRow());
        }

        return true;
    }

    [RelayCommand]
    private void AddMember() => Members.Add(new BoardMemberRow());

    [RelayCommand]
    private void RemoveMember(BoardMemberRow? row)
    {
        if (row is not null && Members.Count > 1)
        {
            Members.Remove(row);
        }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct)
    {
        ActionMessage = null;
        if (string.IsNullOrWhiteSpace(OrderReference) || EffectiveFrom is null || Members.Any(m => string.IsNullOrWhiteSpace(m.RoleLabel) || m.Appointment is null))
        {
            ActionMessage = UserMessage.Validation(L["ReceiptBoard.Missing"]);
            return;
        }

        var command = new SetReceivingBoard(UnitId, OrderReference.Trim(), DateOnly.FromDateTime(EffectiveFrom.Value),
            Members.Select(m => new BoardMemberInput(m.RoleLabel.Trim(), m.Appointment!.Id, null, m.IsMandatory)).ToList());
        if (await RunActionAsync(() => Api.SetReceivingBoardAsync(command, ct)))
        {
            Announce(UserMessage.Success(L["ReceiptBoard.Saved"], L["ReceiptBoard.Saved.Detail"]), L["ReceiptBoard.Saved"], OrderReference.Trim());
            await LoadSafelyAsync(ct);
        }
    }
}

/// <summary>One item on the voucher grid: what the Kote NCO saw arrive.</summary>
/// <summary>One accepted item as the Quartermaster's account shows it.</summary>
public sealed record ReceivedRow(string Item, string AssetId, string Serial, int Quantity);

/// <summary>One discrepancy raised when the receipt was accepted.</summary>
public sealed record ReceiptDifferenceRow(string Number, string Kind, string Item, string Identity, int Difference, string Status);

public sealed record VoucherEntry(Guid ItemTypeId, string ItemCode, string Nomenclature, bool IsSerialized, int Quantity, string? Serial, string? Chc, string? Manufacturer,
    string? Lot, string? Remarks, string AssetId);

/// <summary>Expected against entered for one item type.</summary>
public sealed record VoucherCompare(string Nomenclature, int Expected, int Entered, string Status);

/// <summary>
/// Step 3: the Kote NCO's draft receipt voucher. Items are added one at a time (serial, CHC, manufacturer serial, lot or quantity), compared against
/// what was expected, saved as a draft that can be resumed, and finally sent to the Quartermaster. Asset IDs are given by the server on save; saving a
/// draft never adds stock.
/// </summary>
public sealed partial class ReceiptVoucherViewModel(PageContext context) : PageViewModel(context)
{
    private Guid _id;

    public override string TitleKey => "Receipt.Voucher.Title";

    public override string GroupKey => "Nav.Group.Stock";

    public override string? SubtitleKey => "Receipt.Voucher.Subtitle";

    public ObservableCollection<VoucherEntry> Entries { get; } = [];

    public ObservableCollection<VoucherCompare> Compare { get; } = [];

    public ObservableCollection<ItemTypeListItem> Choices { get; } = [];

    [ObservableProperty]
    public partial ReceiptDetail? Detail { get; set; }

    [ObservableProperty]
    public partial ReceiptVoucherView? Voucher { get; set; }

    [ObservableProperty]
    public partial string? ItemSearch { get; set; }

    [ObservableProperty]
    public partial ItemTypeListItem? Item { get; set; }

    [ObservableProperty]
    public partial string? Serial { get; set; }

    [ObservableProperty]
    public partial string? Chc { get; set; }

    [ObservableProperty]
    public partial string? Manufacturer { get; set; }

    [ObservableProperty]
    public partial string Quantity { get; set; } = "1";

    [ObservableProperty]
    public partial string? Lot { get; set; }

    [ObservableProperty]
    public partial string? LineRemarks { get; set; }

    [ObservableProperty]
    public partial bool IsDirty { get; set; }

    public bool CanEdit => Voucher?.CanEdit == true;

    public bool IsSerializedItem => Item?.TrackingModeCode == "SERIALIZED";

    public bool IsLotItem => Item is { IsLotTracked: true };

    public bool IsQuantityItem => Item is not null && !IsSerializedItem;

    public bool HasMismatch => Entries.Count > 0 && Compare.Any(c => c.Expected != c.Entered);

    public string Heading => Detail is { } d ? $"{d.ReceiptNumber} · {d.Consignor}" : string.Empty;

    public string DraftNumber => Voucher?.DocumentNumber is { } n ? L.Format("Receipt.Voucher.Number", n) : L["Receipt.Voucher.NotSaved"];

    public override Task OnNavigatedToAsync(object? parameter, CancellationToken ct)
    {
        if (parameter is Guid id)
        {
            _id = id;
        }

        return base.OnNavigatedToAsync(parameter, ct);
    }

    protected override async Task<bool> LoadAsync(CancellationToken ct)
    {
        Detail = await Api.ReceiptAsync(_id, ct);
        Voucher = await Api.ReceiptVoucherAsync(_id, ct);
        Entries.Clear();
        foreach (var line in Voucher.Lines)
        {
            Entries.Add(new VoucherEntry(line.ItemTypeId, line.ItemCode, line.Nomenclature, line.TrackingModeCode == "SERIALIZED", line.Quantity, line.SerialNumber, line.ChcNumber,
                line.ManufacturerSerial, line.LotNumber, line.Remarks, line.AssetId ?? "—"));
        }

        IsDirty = false;
        RefreshChoices();
        Recompute();
        foreach (var name in new[] { nameof(CanEdit), nameof(Heading), nameof(DraftNumber) })
        {
            OnPropertyChanged(name);
        }

        return true;
    }

    private void RefreshChoices()
    {
        var expected = Detail?.Lines.Select(l => l.ItemTypeId).ToHashSet() ?? [];
        var text = ItemSearch?.Trim();
        var list = Reference.ItemTypes.Where(i => i.IsActive
                && (string.IsNullOrEmpty(text) || i.Nomenclature.Contains(text, StringComparison.CurrentCultureIgnoreCase) || i.ItemCode.Contains(text, StringComparison.CurrentCultureIgnoreCase)))
            .OrderByDescending(i => expected.Contains(i.Id)).ThenBy(i => i.Nomenclature, StringComparer.CurrentCultureIgnoreCase).ToList();
        Choices.Clear();
        foreach (var i in list)
        {
            Choices.Add(i);
        }

        if (list.Count == 1)
        {
            Item = list[0];
        }
    }

    partial void OnItemSearchChanged(string? value) => RefreshChoices();

    partial void OnItemChanged(ItemTypeListItem? value)
    {
        OnPropertyChanged(nameof(IsSerializedItem));
        OnPropertyChanged(nameof(IsLotItem));
        OnPropertyChanged(nameof(IsQuantityItem));
    }

    private void Recompute()
    {
        Compare.Clear();
        var expected = Detail?.Lines.GroupBy(l => l.ItemTypeId).ToDictionary(g => g.Key, g => (g.First().Nomenclature, Qty: g.Sum(x => x.ExpectedQuantity))) ?? [];
        var entered = Entries.GroupBy(e => e.ItemTypeId).ToDictionary(g => g.Key, g => (g.First().Nomenclature, Qty: g.Sum(x => x.Quantity)));
        foreach (var id in expected.Keys.Union(entered.Keys))
        {
            var exp = expected.TryGetValue(id, out var e) ? e.Qty : 0;
            var got = entered.TryGetValue(id, out var g) ? g.Qty : 0;
            var name = expected.TryGetValue(id, out var en) ? en.Nomenclature : entered[id].Nomenclature;
            var status = exp == 0 ? L["Receipt.Voucher.Cmp.Unexpected"] : got == exp ? L["Receipt.Voucher.Cmp.Match"] : got < exp ? L.Format("Receipt.Voucher.Cmp.Short", exp - got) : L.Format("Receipt.Voucher.Cmp.Over", got - exp);
            Compare.Add(new VoucherCompare(name, exp, got, status));
        }

        OnPropertyChanged(nameof(HasMismatch));
    }

    [RelayCommand]
    private void AddLine()
    {
        ActionMessage = null;
        if (Item is null)
        {
            ActionMessage = UserMessage.Validation(L["Receipt.Voucher.PickItem"]);
            return;
        }

        var serial = Serial?.Trim();
        var chc = string.IsNullOrWhiteSpace(Chc) ? null : Chc.Trim();
        var lot = string.IsNullOrWhiteSpace(Lot) ? null : Lot.Trim();
        var remarks = string.IsNullOrWhiteSpace(LineRemarks) ? null : LineRemarks.Trim();
        if (IsSerializedItem)
        {
            if (string.IsNullOrEmpty(serial))
            {
                ActionMessage = UserMessage.Validation(L["Receipt.Voucher.NeedSerial"]);
                return;
            }

            if (Entries.Any(e => e.ItemTypeId == Item.Id && string.Equals(e.Serial, serial, StringComparison.OrdinalIgnoreCase)))
            {
                ActionMessage = UserMessage.Validation(L.Format("Receipt.Voucher.SerialTwice", serial));
                return;
            }

            if (chc is not null && Entries.Any(e => e.ItemTypeId == Item.Id && string.Equals(e.Chc, chc, StringComparison.OrdinalIgnoreCase)))
            {
                ActionMessage = UserMessage.Validation(L.Format("Receipt.Voucher.ChcTwice", chc));
                return;
            }

            Entries.Add(new VoucherEntry(Item.Id, Item.ItemCode, Item.Nomenclature, true, 1, serial, chc, string.IsNullOrWhiteSpace(Manufacturer) ? null : Manufacturer.Trim(), null, remarks, L["Receipt.Voucher.AssetOnSave"]));
        }
        else
        {
            if (!int.TryParse(Quantity, out var qty) || qty < 1)
            {
                ActionMessage = UserMessage.Validation(L["Receipt.Voucher.NeedQuantity"]);
                return;
            }

            if (Item.IsLotTracked && lot is null)
            {
                ActionMessage = UserMessage.Validation(L["Receipt.Voucher.NeedLot"]);
                return;
            }

            Entries.Add(new VoucherEntry(Item.Id, Item.ItemCode, Item.Nomenclature, false, qty, null, null, null, lot, remarks, "—"));
        }

        Serial = Chc = Manufacturer = LineRemarks = null;
        IsDirty = true;
        Recompute();
    }

    [RelayCommand]
    private void RemoveEntry(VoucherEntry? entry)
    {
        if (entry is not null && Entries.Remove(entry))
        {
            IsDirty = true;
            Recompute();
        }
    }

    private SaveReceiptVoucher Build() => new(Entries.Select(e => new VoucherLineInput(e.ItemTypeId, e.Quantity, e.Serial, e.Chc, e.Manufacturer, e.Lot, e.Remarks)).ToList());

    [RelayCommand]
    private async Task SaveDraftAsync(CancellationToken ct)
    {
        if (Entries.Count == 0)
        {
            ActionMessage = UserMessage.Validation(L["Receipt.Voucher.Empty"]);
            return;
        }

        if (await RunActionAsync(() => Api.SaveReceiptVoucherAsync(_id, Build(), ct)))
        {
            await LoadSafelyAsync(ct);
            AnnounceInline(UserMessage.Success(L["Receipt.Voucher.Saved"], L["Receipt.Voucher.Saved.Detail"]), L["Receipt.Voucher.Saved"], Detail?.ReceiptNumber);
        }
    }

    [RelayCommand]
    private async Task SendAsync(CancellationToken ct)
    {
        if (Entries.Count == 0)
        {
            ActionMessage = UserMessage.Validation(L["Receipt.Voucher.Empty"]);
            return;
        }

        var ok = await Dialogs.ConfirmAsync(new ConfirmRequest(L["Receipt.Voucher.Send.Title"], L[HasMismatch ? "Receipt.Voucher.Send.MessageMismatch" : "Receipt.Voucher.Send.Message"],
            L["Receipt.Voucher.Send.Confirm"], [new(L["Receipt.F.Number"], Detail?.ReceiptNumber ?? string.Empty), new(L["Receipt.Voucher.Items"], Entries.Sum(e => e.Quantity).ToString(System.Globalization.CultureInfo.CurrentCulture))]));
        if (!ok)
        {
            return;
        }

        if (await RunActionAsync(async () =>
            {
                if (IsDirty)
                {
                    await Api.SaveReceiptVoucherAsync(_id, Build(), ct);
                }

                await Api.CompleteReceiptVoucherAsync(_id, ct);
            }))
        {
            Announce(UserMessage.Success(L["Receipt.Voucher.Sent"], L["Receipt.Voucher.Sent.Detail"]), L["Receipt.Voucher.Sent"], Detail?.ReceiptNumber);
            await NavigateAsync(PageKey.Receipt, _id);
        }
    }

    [RelayCommand]
    private Task BackAsync() => NavigateAsync(PageKey.Receipt, _id);
}

