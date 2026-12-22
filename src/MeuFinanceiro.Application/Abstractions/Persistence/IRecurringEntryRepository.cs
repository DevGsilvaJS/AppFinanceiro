using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface IRecurringEntryRepository
{
    Task AddAsync(RecurringEntry entry, CancellationToken cancellationToken);

    Task AddPostedAsync(
        RecurringEntry entry,
        RecurringOccurrence occurrence,
        CancellationToken cancellationToken);

    Task AddOccurrenceAsync(RecurringOccurrence occurrence, CancellationToken cancellationToken);

    Task PostOccurrenceAsync(
        RecurringOccurrence occurrence,
        Transaction transaction,
        CancellationToken cancellationToken);

    Task<RecurringEntry?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<RecurringEntry?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<RecurringOccurrence?> GetTrackedOccurrenceAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> OccurrenceExistsAsync(
        Guid recurringEntryId,
        int year,
        int month,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RecurringEntry>> ListActiveByUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<PagedResult<RecurringEntry>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RecurringOccurrence>> ListOccurrencesAsync(
        Guid userId,
        int year,
        int month,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RecurringOccurrence>> ListTrackedPendingAsync(
        Guid recurringEntryId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> AnyByCategoryAsync(Guid categoryId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByAccountAsync(Guid accountId, Guid userId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(RecurringEntry entry, CancellationToken cancellationToken);
}
