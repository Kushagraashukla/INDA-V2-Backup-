using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Common.Security;
using Inventory.Application.Modules.Identity;
using Inventory.Application.Modules.Inventory;
using Inventory.Application.Modules.Organization;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Transactions;
using Inventory.Domain.Modules.Identity;
using Inventory.Domain.Modules.Receipts;
using Inventory.Domain.Modules.Reconciliation;

namespace Inventory.Application.Modules.Receipts;

/// <summary>
/// Workflow 5 (receipt of new arms and equipment), steps 1 and 2: the Quartermaster registers the expected receipt; the receiving board
/// (copied from the unit's board setting when the receipt is created) records its checks and certifies. Stock itself is not touched here.
/// </summary>
public sealed class ReceiptService(
    IReceiptData data,
    IInventoryData inventory,
    IOrganizationData organization,
    IIdentityData identity,
    IAccessControl access,
    IRecordNumbers numbers,
    CatalogueService catalogue,
    DocumentService documents,
    ITransactionData transactions,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public Task<Guid> CreateAsync(CreateExpectedReceipt command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await access.DemandAsync(PermissionCatalog.ReceiptRegister, command.UnitId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            Guard.Rule(ReceiptTypes.All.Contains(command.ReceiptTypeCode), "rcp.type", "Choose what kind of receipt this is.");
            var store = Guard.Found(await organization.FindStoreAsync(command.StoreId, ct).ConfigureAwait(false), "Store", command.StoreId);
            Guard.Rule(store.UnitId == command.UnitId, "rcp.store", "The store does not belong to the receiving unit.");
            Guard.Rule(command.ConsignorUnitId is not null || !string.IsNullOrWhiteSpace(command.ConsignorName), "rcp.consignor", "Say who is sending the items.");
            Guard.Rule(command.Lines is { Count: > 0 }, "rcp.lines", "Add at least one expected item.");
            Guard.Rule(command.Lines.Select(l => l.ItemTypeId).Distinct().Count() == command.Lines.Count, "rcp.lines.duplicate", "Each item appears once; add the quantities together.");

            var now = clock.UtcNow;
            var receipt = new ExpectedReceipt
            {
                ReceiptNumber = await numbers.NextAsync(RecordSeries.ExpectedReceipt, now.Year, ct).ConfigureAwait(false),
                UnitId = command.UnitId,
                StoreId = command.StoreId,
                ReceiptTypeCode = command.ReceiptTypeCode,
                ExpectedOn = command.ExpectedOn,
                ConsignorUnitId = command.ConsignorUnitId,
                ConsignorName = Guard.Optional(command.ConsignorName),
                AuthorityReference = Guard.Required(command.AuthorityReference, "The authority reference"),
                AuthorityDate = command.AuthorityDate,
                Remarks = Guard.Optional(command.Remarks),
                CreatedByUserId = user,
                CreatedAt = now,
                UpdatedAt = now,
            };
            var lineNo = 0;
            foreach (var line in command.Lines)
            {
                Guard.Rule(line.ExpectedQuantity > 0, "rcp.lines.quantity", "Each quantity must be at least 1.");
                var type = Guard.Found(await inventory.FindItemTypeAsync(line.ItemTypeId, ct).ConfigureAwait(false), "Item type", line.ItemTypeId);
                Guard.Rule(type.IsActive, "rcp.lines.inactive", $"Item '{type.ItemCode}' is not active.");
                data.Add(new ExpectedReceiptLine
                {
                    ReceiptId = receipt.Id, LineNo = ++lineNo, ItemTypeId = type.Id, ExpectedQuantity = line.ExpectedQuantity,
                    ExpectedSerials = Guard.Optional(line.ExpectedSerials), DocumentReference = Guard.Optional(line.DocumentReference),
                });
            }

            data.Add(receipt);
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            await TrySnapshotBoardAsync(receipt, ct).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return receipt.Id;
        }, cancellationToken);
    }

    /// <summary>Copies the unit's currently effective board onto a receipt that has none yet (use after the board has been configured).</summary>
    public Task AssignBoardAsync(Guid receiptId, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
            await access.DemandAsync(PermissionCatalog.ReceiptRegister, receipt.UnitId, ct).ConfigureAwait(false);
            Guard.Rule(receipt.StatusCode == ReceiptStatuses.Expected, "rcp.state", "The board can only be assigned before the receipt is certified.");
            Guard.Rule(receipt.BoardSettingId is null, "rcp.board.assigned", "This receipt already has its board.");
            var assigned = await TrySnapshotBoardAsync(receipt, ct, throwIfUnresolved: true).ConfigureAwait(false);
            Guard.Rule(assigned, "rcp.board.none", "No receiving board is in force for this unit. Ask the administrator to record the CO's order in Unit Settings.");
            receipt.UpdatedAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);

    /// <summary>Records the receiving board ordered by the commanding officer; the previous board (if any) ends the day before.</summary>
    public Task<Guid> SetBoardAsync(SetReceivingBoard command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await access.DemandAsync(PermissionCatalog.SettingsManage, command.UnitId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            Guard.Found(await organization.FindUnitAsync(command.UnitId, ct).ConfigureAwait(false), "Unit", command.UnitId);
            var order = Guard.Required(command.OrderReference, "The commanding officer's order");
            Guard.Rule(command.Members is { Count: > 0 }, "rcp.board.members", "A board needs at least one member.");
            Guard.Rule(command.Members.Any(m => m.IsMandatory), "rcp.board.mandatory", "At least one member must be mandatory.");
            foreach (var m in command.Members)
            {
                Guard.Required(m.RoleLabel, "Each member's role");
                Guard.Rule(m.AppointmentId is not null || m.PersonId is not null, "rcp.board.who", $"Name an appointment or a person for '{m.RoleLabel}'.");
            }

            var previous = await data.LatestSettingAsync(command.UnitId, ct).ConfigureAwait(false);
            if (previous is not null)
            {
                Guard.Rule(command.EffectiveFrom > previous.EffectiveFrom, "rcp.board.date", "The new board must start after the one it replaces.");
                if (previous.EffectiveTo is null || previous.EffectiveTo >= command.EffectiveFrom)
                {
                    previous.EffectiveTo = command.EffectiveFrom.AddDays(-1);
                }
            }

            var setting = new BoardSetting { UnitId = command.UnitId, OrderReference = order, EffectiveFrom = command.EffectiveFrom, CreatedByUserId = user, CreatedAt = clock.UtcNow };
            data.Add(setting);
            foreach (var m in command.Members)
            {
                data.Add(new BoardSettingMember
                {
                    SettingId = setting.Id, RoleLabel = m.RoleLabel.Trim(), AppointmentId = m.AppointmentId, PersonId = m.PersonId, IsMandatory = m.IsMandatory,
                });
            }

            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return setting.Id;
        }, cancellationToken);
    }

    public Task RecordCheckAsync(Guid receiptId, RecordReceiptCheck command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = await LoadForBoardAsync(receiptId, ct).ConfigureAwait(false);
            Guard.Rule(ReceiptCheckCodes.All.Contains(command.CheckCode), "rcp.check.code", "Unknown check.");
            Guard.Rule(ReceiptCheckResults.All.Contains(command.ResultCode), "rcp.check.result", "Choose Pass, Fail or Not applicable.");
            Guard.Rule(command.ResultCode != ReceiptCheckResults.Fail || !string.IsNullOrWhiteSpace(command.Remarks), "rcp.check.remarks", "Say what was wrong when a check fails.");
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            await RequireBoardMemberAsync(receipt.Id, user, ct).ConfigureAwait(false);

            var check = await data.FindCheckAsync(receipt.Id, command.CheckCode, ct).ConfigureAwait(false);
            if (check is null)
            {
                data.Add(new ReceiptCheck
                {
                    ReceiptId = receipt.Id, CheckCode = command.CheckCode, ResultCode = command.ResultCode, Remarks = Guard.Optional(command.Remarks),
                    CheckedByUserId = user, CheckedAt = clock.UtcNow,
                });
            }
            else
            {
                check.ResultCode = command.ResultCode;
                check.Remarks = Guard.Optional(command.Remarks);
                check.CheckedByUserId = user;
                check.CheckedAt = clock.UtcNow;
            }

            // A changed result takes back every member's confirmation: they confirmed something else.
            foreach (var member in await data.MembersAsync(receipt.Id, ct).ConfigureAwait(false))
            {
                member.ParticipatedAt = null;
                member.ParticipatedByUserId = null;
            }

            receipt.UpdatedAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);
    }

    /// <summary>A board member confirms that they took part in the verification (needs all three checks recorded).</summary>
    public Task ParticipateAsync(Guid receiptId, string? remarks, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = await LoadForBoardAsync(receiptId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            var person = await RequireBoardMemberAsync(receipt.Id, user, ct).ConfigureAwait(false);
            await RequireChecksRecordedAsync(receipt.Id, ct).ConfigureAwait(false);
            var now = clock.UtcNow;
            foreach (var member in (await data.MembersAsync(receipt.Id, ct).ConfigureAwait(false)).Where(m => m.PersonId == person))
            {
                member.ParticipatedAt = now;
                member.ParticipatedByUserId = user;
                member.Remarks = Guard.Optional(remarks);
            }

            receipt.UpdatedAt = now;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);

    /// <summary>The board certifies the receipt: every mandatory member has taken part and no check failed.</summary>
    public Task CertifyAsync(Guid receiptId, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = await LoadForBoardAsync(receiptId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            await RequireBoardMemberAsync(receipt.Id, user, ct).ConfigureAwait(false);
            var checks = await RequireChecksRecordedAsync(receipt.Id, ct).ConfigureAwait(false);
            Guard.Rule(checks.All(c => c.ResultCode != ReceiptCheckResults.Fail), "rcp.certify.failed_check",
                "A check has failed. Report the difference as a discrepancy and resolve it before the board certifies.");
            var members = await data.MembersAsync(receipt.Id, ct).ConfigureAwait(false);
            var missing = members.Where(m => m.IsMandatory && m.ParticipatedAt is null).Select(m => m.RoleLabel).Distinct().ToList();
            Guard.Rule(missing.Count == 0, "rcp.certify.members", $"Waiting for the board member(s): {string.Join(", ", missing)}.");

            receipt.StatusCode = ReceiptStatuses.Certified;
            receipt.CertifiedByUserId = user;
            receipt.CertifiedAt = clock.UtcNow;
            receipt.UpdatedAt = receipt.CertifiedAt.Value;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);

    /// <summary>
    /// Step 3: the Kote NCO enters what physically arrived. The entries become a DRAFT receipt voucher (a normal RECEIPT document in the
    /// receipt's store) that can be saved and resumed any number of times; saving never adds stock. New serial numbers are registered here,
    /// and the backend allocates their permanent Asset IDs. Re-saving reuses the serials already registered for this voucher.
    /// </summary>
    public Task SaveVoucherAsync(Guid receiptId, SaveReceiptVoucher command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
            await access.DemandAsync(PermissionCatalog.ReceiptEnter, receipt.UnitId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            Guard.Rule(receipt.StatusCode == ReceiptStatuses.Certified, "rcp.voucher.state",
                "The voucher can be prepared after the board has certified the receipt, and only until it is sent to the Quartermaster.");
            Guard.Rule(command.Lines is { Count: > 0 }, "rcp.voucher.lines", "Add at least one item that arrived.");

            var current = receipt.DocumentId is { } existing ? await transactions.GetLinesAsync(existing, ct).ConfigureAwait(false) : [];
            var onThisVoucher = current.Where(l => l.SerializedItemId is not null).Select(l => l.SerializedItemId!.Value).ToHashSet();
            var seenSerials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenChc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var inputs = new List<DocumentLineInput>();
            var n = 0;
            foreach (var line in command.Lines)
            {
                n++;
                var type = Guard.Found(await inventory.FindItemTypeAsync(line.ItemTypeId, ct).ConfigureAwait(false), "Item type", line.ItemTypeId);
                Guard.Rule(type.IsActive, "rcp.voucher.inactive", $"Line {n}: '{type.ItemCode}' is not an active item.");
                var remarks = Guard.Optional(line.Remarks);
                if (type.IsSerialized)
                {
                    var serial = Guard.Required(line.SerialNumber, $"Line {n}: the serial number");
                    Guard.Rule(line.Quantity == 1, "rcp.voucher.quantity", $"Line {n}: each serialized item is entered on its own line (quantity 1).");
                    Guard.Rule(seenSerials.Add($"{type.Id}|{serial}"), "rcp.voucher.duplicate_serial", $"Line {n}: serial '{serial}' is entered twice on this voucher.");
                    var chc = Guard.Optional(line.ChcNumber);
                    Guard.Rule(chc is null || seenChc.Add($"{type.Id}|{chc}"), "rcp.voucher.duplicate_chc", $"Line {n}: CHC number '{chc}' is entered twice on this voucher.");
                    var manufacturer = Guard.Optional(line.ManufacturerSerial);
                    var item = await data.FindSerialAsync(type.Id, serial, ct).ConfigureAwait(false);
                    Guid itemId;
                    if (item is null)
                    {
                        itemId = await catalogue.RegisterSerializedItemCoreAsync(type.Id, serial, null, chc, manufacturer, ct).ConfigureAwait(false);
                    }
                    else
                    {
                        itemId = item.Id;
                        if (!onThisVoucher.Contains(item.Id))
                        {
                            Guard.Rule(receipt.ReceiptTypeCode != ReceiptTypes.SupplyOrder, "rcp.voucher.serial_exists",
                                $"Line {n}: serial '{serial}' is already registered ({item.AssetId ?? "no Asset ID"}). A new supply cannot use a serial that exists.");
                            Guard.Rule(!await data.SerialInStockAsync(item.Id, ct).ConfigureAwait(false), "rcp.voucher.serial_in_stock",
                                $"Line {n}: serial '{serial}' ({item.AssetId ?? "no Asset ID"}) is already in stock.");
                            Guard.Rule(!await data.SerialOnOpenDocumentAsync(item.Id, receipt.DocumentId, ct).ConfigureAwait(false), "rcp.voucher.serial_on_draft",
                                $"Line {n}: serial '{serial}' ({item.AssetId ?? "no Asset ID"}) is already on another open document.");
                        }

                        Guard.Rule(chc is null || string.Equals(item.ChcNumber, chc, StringComparison.OrdinalIgnoreCase), "rcp.voucher.chc_differs",
                            $"Line {n}: the CHC number differs from the one recorded for this item. Correct it in the catalogue, not here.");
                        Guard.Rule(manufacturer is null || string.Equals(item.ManufacturerSerial, manufacturer, StringComparison.OrdinalIgnoreCase), "rcp.voucher.mfr_differs",
                            $"Line {n}: the manufacturer serial differs from the one recorded for this item. Correct it in the catalogue, not here.");
                    }

                    inputs.Add(new DocumentLineInput(type.Id, 1, itemId, LineRemarks: remarks));
                }
                else
                {
                    Guard.Rule(line.Quantity > 0, "rcp.voucher.quantity", $"Line {n}: the quantity must be at least 1.");
                    Guard.Rule(string.IsNullOrWhiteSpace(line.SerialNumber), "rcp.voucher.not_serialized", $"Line {n}: '{type.ItemCode}' is counted by quantity; it has no serial number.");
                    Guid? lotId = null;
                    if (type.IsLotTracked)
                    {
                        var lotNumber = Guard.Required(line.LotNumber, $"Line {n}: the lot number");
                        lotId = await data.FindLotIdAsync(type.Id, lotNumber, ct).ConfigureAwait(false) ?? await catalogue.RegisterLotCoreAsync(type.Id, lotNumber, ct).ConfigureAwait(false);
                    }

                    inputs.Add(new DocumentLineInput(type.Id, line.Quantity, LotId: lotId, LineRemarks: remarks));
                }
            }

            if (receipt.DocumentId is { } draftId)
            {
                await documents.ReplaceDraftLinesCoreAsync(draftId, inputs, ct).ConfigureAwait(false);
            }
            else
            {
                var created = await documents.CreateDraftAsync(new CreateDocument(
                    DocumentKinds.Receipt, receipt.UnitId, clock.UtcNow, inputs, ToStoreId: receipt.StoreId, OwnerUnitId: receipt.UnitId,
                    SourceReference: receipt.ReceiptNumber, AuthorityReference: receipt.AuthorityReference,
                    Remarks: $"Receipt {receipt.ReceiptNumber} from {receipt.ConsignorName ?? "unit"}"), user, ct).ConfigureAwait(false);
                receipt.DocumentId = created.Id;
            }

            receipt.UpdatedAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);
    }

    /// <summary>The NCO hands the finished draft voucher to the Quartermaster. Nothing is accepted yet; the draft stays a draft.</summary>
    public Task CompleteVoucherAsync(Guid receiptId, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
            await access.DemandAsync(PermissionCatalog.ReceiptEnter, receipt.UnitId, ct).ConfigureAwait(false);
            Guard.Rule(receipt.StatusCode == ReceiptStatuses.Certified, "rcp.voucher.state", "The voucher can only be sent while the receipt is waiting for it.");
            Guard.Rule(receipt.DocumentId is { } d && (await transactions.GetLinesAsync(d, ct).ConfigureAwait(false)).Count > 0, "rcp.voucher.empty", "Save the voucher with at least one item first.");
            receipt.StatusCode = ReceiptStatuses.Drafted;
            receipt.UpdatedAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);

    /// <summary>
    /// Step 5: the Quartermaster accepts the receipt into the primary account on the board's signed certificate. Per item type only what matches the
    /// authority is accepted (the smaller of expected and entered); every short or excess quantity becomes a discrepancy (step 4) and excess
    /// items stay registered but not on charge ("not accepted"). The RECEIPT document is then posted, which is the only thing that adds stock.
    /// </summary>
    public Task<ReceiptAcceptResult> AcceptAsync(Guid receiptId, AcceptReceipt command, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
            await access.DemandAsync(PermissionCatalog.ReceiptAccept, receipt.UnitId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            Guard.Rule(receipt.StatusCode == ReceiptStatuses.Drafted && receipt.AcceptedAt is null, "rcp.accept.state", "This receipt is not waiting for the Quartermaster's acceptance.");
            Guard.Rule(receipt.CertifiedAt is not null && receipt.DocumentId is not null, "rcp.accept.certificate", "The board's certificate and the voucher are needed before acceptance.");
            var documentId = receipt.DocumentId!.Value;

            var expected = (await data.ExpectedLinesAsync(receipt.Id, ct).ConfigureAwait(false)).GroupBy(l => l.ItemTypeId).ToDictionary(g => g.Key, g => g.Sum(l => l.ExpectedQuantity));
            var lines = (await transactions.GetLinesAsync(documentId, ct).ConfigureAwait(false)).OrderBy(l => l.LineNo).ToList();
            var left = new Dictionary<Guid, int>(expected);
            var keep = new Dictionary<Guid, int>();
            var excess = new List<(Domain.Modules.Transactions.DocumentLine Line, int Quantity)>();
            foreach (var line in lines)
            {
                left.TryGetValue(line.ItemTypeId, out var remaining);
                var take = Math.Min(remaining, line.Quantity);
                if (take > 0)
                {
                    keep[line.Id] = take;
                    left[line.ItemTypeId] = remaining - take;
                }

                if (line.Quantity > take)
                {
                    excess.Add((line, line.Quantity - take));
                }
            }

            var accepted = keep.Values.Sum();
            Guard.Rule(accepted > 0, "rcp.accept.nothing", "Nothing on the voucher matches what was expected, so there is nothing to accept. Cancel the receipt or have the voucher corrected.");

            var now = clock.UtcNow;
            var raised = new List<Discrepancy>();
            foreach (var (itemTypeId, shortBy) in left.Where(l => l.Value > 0))
            {
                raised.Add(await NewDiscrepancyAsync(receipt, DiscrepancyTypes.QuantityShort, itemTypeId, null, null, -shortBy, user, now, ct).ConfigureAwait(false));
            }

            foreach (var (line, quantity) in excess)
            {
                raised.Add(await NewDiscrepancyAsync(receipt, DiscrepancyTypes.QuantityExcess, line.ItemTypeId, line.SerializedItemId, line.LotId, quantity, user, now, ct).ConfigureAwait(false));
            }

            await documents.TrimDraftLinesCoreAsync(documentId, keep, ct).ConfigureAwait(false);
            await documents.PostDraftCoreAsync(documentId, user, ct).ConfigureAwait(false);

            receipt.AcceptedByUserId = user;
            receipt.AcceptedAt = now;
            receipt.UpdatedAt = now;
            var shortTotal = left.Values.Sum();
            var excessTotal = excess.Sum(e => e.Quantity);
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            await NotifyAcceptedAsync(receipt, accepted, shortTotal, excessTotal, raised.Count, ct).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return new ReceiptAcceptResult(accepted, shortTotal, excessTotal, raised.Count);
        }, cancellationToken);

    /// <summary>Step 6: the Kote JCO takes custody of the accepted items. The account stays with the Quartermaster; both names are shown against every item.</summary>
    public Task TakeCustodyAsync(Guid receiptId, TakeCustody command, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
            await access.DemandAsync(PermissionCatalog.ReceiptCustody, receipt.UnitId, ct).ConfigureAwait(false);
            var user = await access.GetActiveUserIdAsync(ct).ConfigureAwait(false);
            Guard.Rule(receipt.StatusCode == ReceiptStatuses.Drafted && receipt.AcceptedAt is not null, "rcp.custody.state", "Custody can be taken only after the Quartermaster has accepted the receipt.");
            Guard.Rule(receipt.CustodyAt is null, "rcp.custody.done", "Custody of this receipt has already been taken.");
            var person = (await identity.FindUserAsync(user, ct).ConfigureAwait(false))?.PersonId;
            Guard.Rule(person is not null, "rcp.custody.person", "Your login is not linked to a person record, so custody cannot be recorded in your name.");
            receipt.CustodyByUserId = user;
            receipt.CustodyPersonId = person;
            receipt.CustodyAt = clock.UtcNow;
            receipt.UpdatedAt = receipt.CustodyAt.Value;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);

    private async Task<Discrepancy> NewDiscrepancyAsync(
        ExpectedReceipt receipt, string type, Guid itemTypeId, Guid? serializedItemId, Guid? lotId, int difference, Guid user, DateTime now, CancellationToken ct)
    {
        var discrepancy = new Discrepancy
        {
            DiscrepancyNumber = await numbers.NextAsync(RecordSeries.Discrepancy, now.Year, ct).ConfigureAwait(false),
            DiscrepancyTypeCode = type,
            UnitId = receipt.UnitId,
            StoreId = receipt.StoreId,
            ItemTypeId = itemTypeId,
            SerializedItemId = serializedItemId,
            LotId = lotId,
            QuantityDifference = difference,
            SourceCode = DiscrepancySources.Other,
            DetectedAt = now,
            RecordedByUserId = user,
        };
        data.Add(discrepancy);
        data.Add(new ReceiptDiscrepancy { ReceiptId = receipt.Id, DiscrepancyId = discrepancy.Id });
        await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
        return discrepancy;
    }

    /// <summary>
    /// Step 7: the CO and 2IC are informed of what was added and of any shortage or excess; the Kote JCO is told custody is waiting.
    /// What counts as "significant" is not defined by the unit yet, so every acceptance informs them (provisional; a threshold can be added once confirmed).
    /// </summary>
    private async Task NotifyAcceptedAsync(ExpectedReceipt receipt, int accepted, int shortQuantity, int excess, int discrepancies, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(clock.UtcNow);
        var mismatch = discrepancies > 0;
        var message = $"Receipt {receipt.ReceiptNumber}: {accepted} item(s) accepted into the account"
            + (mismatch ? $"; {shortQuantity} short and {excess} excess recorded as {discrepancies} discrepancy record(s)." : ".");
        await NotifyRolesAsync(receipt, ["BN_CO", "BN_2IC"], mismatch ? NotificationSeverities.Warning : NotificationSeverities.Info,
            mismatch ? NotificationTypes.DiscrepancyRaised : NotificationTypes.General, $"Receipt {receipt.ReceiptNumber} accepted", message, $"rcp-accepted:{receipt.Id}", day, ct).ConfigureAwait(false);
        await NotifyRolesAsync(receipt, ["KOTE_JCO"], NotificationSeverities.Info, NotificationTypes.General, $"Receipt {receipt.ReceiptNumber}: take custody",
            $"The Quartermaster has accepted receipt {receipt.ReceiptNumber}. The items are waiting for you to take custody.", $"rcp-custody:{receipt.Id}", day, ct).ConfigureAwait(false);
    }

    private async Task NotifyRolesAsync(
        ExpectedReceipt receipt, string[] roles, string severity, string type, string title, string message, string dedupeKey, DateOnly day, CancellationToken ct)
    {
        if (await data.NotificationExistsAsync(dedupeKey, ct).ConfigureAwait(false))
        {
            return;
        }

        var recipients = new HashSet<Guid>();
        foreach (var role in roles)
        {
            recipients.UnionWith(await data.RoleHolderUserIdsAsync(role, receipt.UnitId, day, ct).ConfigureAwait(false));
        }

        var notification = new Notification
        {
            NotificationTypeCode = type, SeverityCode = severity, UnitId = receipt.UnitId, Title = title, Message = message,
            SubjectType = "rcp_expected_receipt", SubjectId = receipt.Id.ToString(), DedupeKey = dedupeKey, CreatedAt = clock.UtcNow,
        };
        data.Add(notification);
        foreach (var recipient in recipients)
        {
            data.Add(new NotificationRecipient { NotificationId = notification.Id, UserId = recipient });
        }
    }

    public Task CancelAsync(Guid receiptId, string reason, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
            await access.DemandAsync(PermissionCatalog.ReceiptRegister, receipt.UnitId, ct).ConfigureAwait(false);
            Guard.Rule(receipt.StatusCode is ReceiptStatuses.Expected or ReceiptStatuses.Certified or ReceiptStatuses.Drafted && receipt.AcceptedAt is null, "rcp.cancel.state",
                "A receipt can be cancelled only before the Quartermaster accepts it.");
            receipt.CancelReason = Guard.Required(reason, "The reason");
            if (receipt.DocumentId is { } draftId)
            {
                await documents.CancelDraftCoreAsync(draftId, $"Receipt {receipt.ReceiptNumber} cancelled: {receipt.CancelReason}", ct).ConfigureAwait(false);
            }

            receipt.StatusCode = ReceiptStatuses.Cancelled;
            receipt.UpdatedAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }, cancellationToken);

    private async Task<ExpectedReceipt> LoadForBoardAsync(Guid receiptId, CancellationToken ct)
    {
        var receipt = Guard.Found(await data.FindAsync(receiptId, ct).ConfigureAwait(false), "Receipt", receiptId);
        Guard.Rule(receipt.StatusCode == ReceiptStatuses.Expected, "rcp.state", "The board's work is closed for this receipt.");
        Guard.Rule(receipt.BoardSettingId is not null, "rcp.board.none", "This receipt has no receiving board yet. The Quartermaster assigns it once the CO's order is recorded in Unit Settings.");
        return receipt;
    }

    private async Task<Guid> RequireBoardMemberAsync(Guid receiptId, Guid userId, CancellationToken ct)
    {
        var person = (await identity.FindUserAsync(userId, ct).ConfigureAwait(false))?.PersonId;
        var members = await data.MembersAsync(receiptId, ct).ConfigureAwait(false);
        if (person is null || members.All(m => m.PersonId != person))
        {
            throw new BusinessRuleException("rcp.board.not_member", "Only a member of this receipt's board can do this.");
        }

        return person.Value;
    }

    private async Task<IReadOnlyList<ReceiptCheck>> RequireChecksRecordedAsync(Guid receiptId, CancellationToken ct)
    {
        var checks = await data.ChecksAsync(receiptId, ct).ConfigureAwait(false);
        var missing = ReceiptCheckCodes.All.Where(c => checks.All(x => x.CheckCode != c)).ToList();
        Guard.Rule(missing.Count == 0, "rcp.checks.incomplete", "Record all three checks (documents, consignor authority, physical items) first.");
        return checks;
    }

    /// <summary>Copies the board in force today onto the receipt. Returns false (and copies nothing) when none is in force or a mandatory role has nobody.</summary>
    private async Task<bool> TrySnapshotBoardAsync(ExpectedReceipt receipt, CancellationToken ct, bool throwIfUnresolved = false)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        var setting = await data.EffectiveSettingAsync(receipt.UnitId, today, ct).ConfigureAwait(false);
        if (setting is null)
        {
            return false;
        }

        var copies = new List<ReceiptBoardMember>();
        foreach (var member in await data.SettingMembersAsync(setting.Id, ct).ConfigureAwait(false))
        {
            var people = member.PersonId is { } p ? [p] : await data.AppointmentHolderIdsAsync(member.AppointmentId!.Value, today, ct).ConfigureAwait(false);
            if (people.Count == 0)
            {
                if (member.IsMandatory)
                {
                    Guard.Rule(!throwIfUnresolved, "rcp.board.vacant", $"Nobody holds the appointment for '{member.RoleLabel}'. Fill it or change the board in Unit Settings.");
                    return false;
                }

                continue;
            }

            copies.AddRange(people.Select(person => new ReceiptBoardMember { ReceiptId = receipt.Id, RoleLabel = member.RoleLabel, PersonId = person, IsMandatory = member.IsMandatory }));
        }

        foreach (var copy in copies.GroupBy(c => (c.PersonId, c.RoleLabel)).Select(g => g.First()))
        {
            data.Add(copy);
        }

        receipt.BoardSettingId = setting.Id;
        return true;
    }
}
