using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class RecurringEntryRepository(MeuFinanceiroDbContext context) : IRecurringEntryRepository
{
    public async Task AddAsync(RecurringEntry entry, CancellationToken cancellationToken)
    {
        context.RecurringEntries.Add(entry);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public async Task AddPostedAsync(
        RecurringEntry entry,
        RecurringOccurrence occurrence,
        CancellationToken cancellationToken)
    {
        context.RecurringEntries.Add(entry);
        context.RecurringOccurrences.Add(occurrence);
        await DbSave.SaveAsync(
            context,
            cancellationToken,
            "Este lançamento fixo já foi registrado neste mês.");
    }

    public async Task AddOccurrenceAsync(RecurringOccurrence occurrence, CancellationToken cancellationToken)
    {
        context.RecurringOccurrences.Add(occurrence);
        await DbSave.SaveAsync(
            context,
            cancellationToken,
            "Este lançamento fixo já foi registrado neste mês.");
    }

    public async Task PostOccurrenceAsync(
        RecurringOccurrence occurrence,
        Transaction transaction,
        CancellationToken cancellationToken)
    {
        context.Transactions.Add(transaction);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public Task<RecurringEntry?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.RecurringEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(entry => entry.Id == id && entry.UserId == userId, cancellationToken);

    public Task<RecurringEntry?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.RecurringEntries.FirstOrDefaultAsync(
            entry => entry.Id == id && entry.UserId == userId,
            cancellationToken);

    public Task<RecurringOccurrence?> GetTrackedOccurrenceAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken) =>
        context.RecurringOccurrences.FirstOrDefaultAsync(
            occurrence => occurrence.Id == id && occurrence.UserId == userId,
            cancellationToken);

    public Task<bool> OccurrenceExistsAsync(
        Guid recurringEntryId,
        int year,
        int month,
        CancellationToken cancellationToken) =>
        context.RecurringOccurrences.AnyAsync(
            occurrence =>
                occurrence.RecurringEntryId == recurringEntryId
                && occurrence.Year == year
                && occurrence.Month == month,
            cancellationToken);

    public async Task<IReadOnlyList<RecurringEntry>> ListActiveByUserAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await context.RecurringEntries
            .AsNoTracking()
            .Where(entry => entry.UserId == userId && entry.IsActive)
            .OrderBy(entry => entry.PostingDay)
            .ThenBy(entry => entry.Description)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<RecurringEntry>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.RecurringEntries.AsNoTracking().Where(entry => entry.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(entry => entry.Type)
            .ThenBy(entry => entry.PostingDay)
            .ThenBy(entry => entry.Description)
            .ThenBy(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RecurringEntry>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<RecurringOccurrence>> ListOccurrencesAsync(
        Guid userId,
        int year,
        int month,
        CancellationToken cancellationToken) =>
        await context.RecurringOccurrences
            .AsNoTracking()
            .Where(occurrence =>
                occurrence.UserId == userId
                && occurrence.Year == year
                && occurrence.Month == month)
            .OrderBy(occurrence => occurrence.DueDate)
            .ThenBy(occurrence => occurrence.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RecurringOccurrence>> ListTrackedPendingAsync(
        Guid recurringEntryId,
        Guid userId,
        CancellationToken cancellationToken) =>
        await context.RecurringOccurrences
            .Where(occurrence =>
                occurrence.RecurringEntryId == recurringEntryId
                && occurrence.UserId == userId
                && occurrence.Status == RecurringOccurrenceStatus.Pending)
            .ToListAsync(cancellationToken);

    public Task<bool> AnyByCategoryAsync(Guid categoryId, Guid userId, CancellationToken cancellationToken) =>
        context.RecurringEntries.AnyAsync(
            entry => entry.CategoryId == categoryId && entry.UserId == userId,
            cancellationToken);

    public Task<bool> AnyByAccountAsync(Guid accountId, Guid userId, CancellationToken cancellationToken) =>
        context.RecurringEntries.AnyAsync(
            entry => entry.AccountId == accountId && entry.UserId == userId,
            cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(context, cancellationToken);

    public async Task DeleteAsync(RecurringEntry entry, CancellationToken cancellationToken)
    {
        var occurrences = await context.RecurringOccurrences
            .Where(occurrence => occurrence.RecurringEntryId == entry.Id && occurrence.UserId == entry.UserId)
            .ToListAsync(cancellationToken);

        context.RecurringOccurrences.RemoveRange(occurrences);
        context.RecurringEntries.Remove(entry);
        await DbSave.SaveAsync(context, cancellationToken);
    }
}
