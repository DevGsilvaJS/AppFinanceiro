using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.RecurringEntries;

public sealed record UpdateRecurringEntryRequest(
    string Description,
    decimal Amount,
    Guid CategoryId,
    int PostingDay,
    string? Notes,
    Guid? AccountId = null);

public sealed record ListRecurringEntriesQuery(int Page = 1, int PageSize = 20);

public sealed record ListRecurringOccurrencesQuery(int? Year = null, int? Month = null);

public sealed record PostRecurringOccurrenceRequest(Guid AccountId);

public sealed record RecurringEntryResponse(
    Guid Id,
    Guid UserId,
    Guid? AccountId,
    Guid CategoryId,
    string Description,
    decimal Amount,
    EntryType Type,
    int PostingDay,
    DateTime StartsOn,
    string? Notes,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid CreatedByUserId);

public sealed record RecurringOccurrenceResponse(
    Guid Id,
    Guid RecurringEntryId,
    int Year,
    int Month,
    DateTime DueDate,
    RecurringOccurrenceStatus Status,
    Guid? TransactionId,
    Guid? AccountId,
    EntryType Type,
    string Description,
    decimal Amount,
    Guid CategoryId,
    int PostingDay);

internal static class RecurringEntryMappings
{
    public static RecurringEntryResponse ToResponse(RecurringEntry entry) =>
        new(
            entry.Id,
            entry.UserId,
            entry.AccountId,
            entry.CategoryId,
            entry.Description,
            entry.Amount,
            entry.Type,
            entry.PostingDay,
            entry.StartsOn,
            entry.Notes,
            entry.IsActive,
            entry.CreatedAt,
            entry.UpdatedAt,
            entry.CreatedByUserId);

    public static RecurringOccurrenceResponse ToResponse(
        RecurringOccurrence occurrence,
        RecurringEntry entry) =>
        new(
            occurrence.Id,
            occurrence.RecurringEntryId,
            occurrence.Year,
            occurrence.Month,
            occurrence.DueDate,
            occurrence.Status,
            occurrence.TransactionId,
            occurrence.AccountId,
            entry.Type,
            entry.Description,
            entry.Amount,
            entry.CategoryId,
            entry.PostingDay);
}
