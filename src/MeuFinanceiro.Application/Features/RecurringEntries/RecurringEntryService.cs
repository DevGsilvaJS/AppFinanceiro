using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.RecurringEntries;

public sealed class RecurringEntryService(
    IRecurringEntryRepository entries,
    IAccountRepository accounts,
    ICategoryRepository categories,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<UpdateRecurringEntryRequest> updateValidator,
    IValidator<ListRecurringEntriesQuery> listValidator,
    IValidator<ListRecurringOccurrencesQuery> occurrencesValidator,
    IValidator<PostRecurringOccurrenceRequest> postValidator)
{
    public async Task RegisterPostedAsync(
        Transaction transaction,
        int postingDay,
        CancellationToken cancellationToken)
    {
        if (transaction.AccountId is not Guid accountId)
            throw new DomainException("Lançamento fixo exige uma conta.");

        var account = await accounts.GetByIdAsync(accountId, transaction.UserId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        var category = await categories.GetByIdAsync(transaction.CategoryId, transaction.UserId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        if (transaction.Type == EntryType.Income)
            EnsureCheckingAccount(account);

        var entry = RecurringEntry.Create(
            account,
            category,
            transaction.Description,
            transaction.Amount,
            transaction.Type,
            postingDay,
            transaction.Date,
            transaction.Notes,
            transaction.CreatedByUserId);

        var (year, month) = PostingCalendar.MonthOf(transaction.Date);
        var occurrence = RecurringOccurrence.CreatePosted(entry, year, month, transaction.Id, account.Id);
        await entries.AddPostedAsync(entry, occurrence, cancellationToken);
    }

    public async Task EnsureCurrentAsync(CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        await EnsureForUserAsync(userId, cancellationToken);
    }

    public async Task<PagedResult<RecurringEntryResponse>> ListAsync(
        ListRecurringEntriesQuery query,
        CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        await EnsureForUserAsync(userId, cancellationToken);

        var page = await entries.ListByUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<RecurringEntryResponse>(
            page.Items.Select(RecurringEntryMappings.ToResponse).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    public async Task<RecurringEntryResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var entry = await entries.GetByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Lançamento fixo não encontrado.");
        return RecurringEntryMappings.ToResponse(entry);
    }

    public async Task<RecurringEntryResponse> UpdateAsync(
        Guid id,
        UpdateRecurringEntryRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var entry = await entries.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Lançamento fixo não encontrado.");

        var category = await categories.GetByIdAsync(request.CategoryId, userId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        if (request.AccountId is not Guid accountId || accountId == Guid.Empty)
            throw new DomainException(entry.Type == EntryType.Income
                ? "Receita fixa exige uma conta corrente."
                : "Despesa fixa exige uma conta.");

        var account = await accounts.GetByIdAsync(accountId, userId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        if (entry.Type == EntryType.Income)
            EnsureCheckingAccount(account);

        entry.Update(account, category, request.Description, request.Amount, request.PostingDay, request.Notes);

        var pending = await entries.ListTrackedPendingAsync(entry.Id, userId, cancellationToken);
        foreach (var occurrence in pending)
            occurrence.Reschedule(entry);

        await entries.SaveAsync(cancellationToken);
        return RecurringEntryMappings.ToResponse(entry);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var entry = await entries.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Lançamento fixo não encontrado.");

        await entries.DeleteAsync(entry, cancellationToken);
    }

    public async Task<IReadOnlyList<RecurringOccurrenceResponse>> ListOccurrencesAsync(
        ListRecurringOccurrencesQuery query,
        CancellationToken cancellationToken)
    {
        await occurrencesValidator.ValidateAndThrowAsync(query, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        await EnsureForUserAsync(userId, cancellationToken);

        var today = DateTime.UtcNow;
        var year = query.Year ?? today.Year;
        var month = query.Month ?? today.Month;
        var occurrences = await entries.ListOccurrencesAsync(userId, year, month, cancellationToken);
        var templates = await entries.ListActiveByUserAsync(userId, cancellationToken);
        var byId = templates.ToDictionary(entry => entry.Id);

        var missingIds = occurrences
            .Select(occurrence => occurrence.RecurringEntryId)
            .Where(id => !byId.ContainsKey(id))
            .Distinct()
            .ToArray();

        foreach (var id in missingIds)
        {
            var entry = await entries.GetByIdAsync(id, userId, cancellationToken);
            if (entry is not null)
                byId[entry.Id] = entry;
        }

        return occurrences
            .Where(occurrence => byId.ContainsKey(occurrence.RecurringEntryId))
            .Select(occurrence => RecurringEntryMappings.ToResponse(occurrence, byId[occurrence.RecurringEntryId]))
            .ToArray();
    }

    public async Task<RecurringOccurrenceResponse> PostAsync(
        Guid occurrenceId,
        PostRecurringOccurrenceRequest request,
        CancellationToken cancellationToken)
    {
        await postValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var occurrence = await entries.GetTrackedOccurrenceAsync(occurrenceId, userId, cancellationToken)
            ?? throw new NotFoundException("Lançamento do mês não encontrado.");

        if (occurrence.Status == RecurringOccurrenceStatus.Posted)
            throw new ConflictException("Este lançamento fixo já foi registrado neste mês.");

        var entry = await entries.GetByIdAsync(occurrence.RecurringEntryId, userId, cancellationToken)
            ?? throw new NotFoundException("Lançamento fixo não encontrado.");

        if (entry.Type != EntryType.Income)
            throw new DomainException("Despesa fixa entra sozinha na conta cadastrada.");

        if (entry.AccountId is not Guid storedAccountId)
            throw new DomainException("Receita fixa sem conta corrente cadastrada.");

        var account = await accounts.GetByIdAsync(storedAccountId, userId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");
        EnsureCheckingAccount(account);

        var category = await categories.GetByIdAsync(entry.CategoryId, userId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        var author = await RequireAuthorAsync(userId, cancellationToken);
        var transaction = Transaction.Create(
            account,
            category,
            entry.Description,
            entry.Amount,
            entry.Type,
            occurrence.DueDate,
            TransactionStatus.Completed,
            entry.Notes,
            author.Id);

        occurrence.MarkPosted(transaction.Id, account.Id);
        await entries.PostOccurrenceAsync(occurrence, transaction, cancellationToken);
        return RecurringEntryMappings.ToResponse(occurrence, entry);
    }

    private async Task EnsureForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow;
        var templates = await entries.ListActiveByUserAsync(userId, cancellationToken);

        foreach (var entry in templates)
        {
            foreach (var (year, month) in PostingCalendar.MonthsInclusive(entry.StartsOn, today))
            {
                if (await entries.OccurrenceExistsAsync(entry.Id, year, month, cancellationToken))
                {
                    await TryAutoPostExpenseAsync(entry, year, month, today, cancellationToken);
                    await TryAutoPostIncomeAsync(entry, year, month, today, cancellationToken);
                    continue;
                }

                try
                {
                    var occurrence = RecurringOccurrence.Create(entry, year, month);
                    await entries.AddOccurrenceAsync(occurrence, cancellationToken);
                }
                catch (ConflictException)
                {
                }

                await TryAutoPostExpenseAsync(entry, year, month, today, cancellationToken);
                await TryAutoPostIncomeAsync(entry, year, month, today, cancellationToken);
            }
        }
    }

    private async Task TryAutoPostIncomeAsync(
        RecurringEntry entry,
        int year,
        int month,
        DateTime today,
        CancellationToken cancellationToken)
    {
        if (entry.Type != EntryType.Income || entry.AccountId is not Guid accountId)
            return;

        var due = entry.DueDate(year, month);
        if (due.Date > today.Date)
            return;

        var occurrences = await entries.ListOccurrencesAsync(entry.UserId, year, month, cancellationToken);
        var current = occurrences.FirstOrDefault(item => item.RecurringEntryId == entry.Id);
        if (current is null || current.Status == RecurringOccurrenceStatus.Posted)
            return;

        var tracked = await entries.GetTrackedOccurrenceAsync(current.Id, entry.UserId, cancellationToken);
        if (tracked is null || tracked.Status == RecurringOccurrenceStatus.Posted)
            return;

        var account = await accounts.GetByIdAsync(accountId, entry.UserId, cancellationToken);
        var category = await categories.GetByIdAsync(entry.CategoryId, entry.UserId, cancellationToken);
        if (account is null || !account.IsActive || account.Type != AccountType.Checking || category is null || !category.IsActive)
            return;

        var transaction = Transaction.Create(
            account,
            category,
            entry.Description,
            entry.Amount,
            entry.Type,
            tracked.DueDate,
            TransactionStatus.Completed,
            entry.Notes,
            entry.CreatedByUserId);

        tracked.MarkPosted(transaction.Id, account.Id);
        await entries.PostOccurrenceAsync(tracked, transaction, cancellationToken);
    }

    private async Task TryAutoPostExpenseAsync(
        RecurringEntry entry,
        int year,
        int month,
        DateTime today,
        CancellationToken cancellationToken)
    {
        if (entry.Type != EntryType.Expense || entry.AccountId is not Guid accountId)
            return;

        var due = entry.DueDate(year, month);
        if (due.Date > today.Date)
            return;

        var occurrences = await entries.ListOccurrencesAsync(entry.UserId, year, month, cancellationToken);
        var current = occurrences.FirstOrDefault(item => item.RecurringEntryId == entry.Id);
        if (current is null || current.Status == RecurringOccurrenceStatus.Posted)
            return;

        var tracked = await entries.GetTrackedOccurrenceAsync(current.Id, entry.UserId, cancellationToken);
        if (tracked is null || tracked.Status == RecurringOccurrenceStatus.Posted)
            return;

        var account = await accounts.GetByIdAsync(accountId, entry.UserId, cancellationToken);
        var category = await categories.GetByIdAsync(entry.CategoryId, entry.UserId, cancellationToken);
        if (account is null || !account.IsActive || category is null || !category.IsActive)
            return;

        var transaction = Transaction.Create(
            account,
            category,
            entry.Description,
            entry.Amount,
            entry.Type,
            tracked.DueDate,
            TransactionStatus.Completed,
            entry.Notes,
            entry.CreatedByUserId);

        tracked.MarkPosted(transaction.Id, account.Id);
        await entries.PostOccurrenceAsync(tracked, transaction, cancellationToken);
    }

    private async Task<User> RequireAuthorAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var person = await users.GetByIdAsync(currentUser.PersonId, cancellationToken)
            ?? throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        if (person.Id != tenantId && person.PrincipalUserId != tenantId)
            throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        return person;
    }

    private static void EnsureCheckingAccount(Account account)
    {
        if (account.Type != AccountType.Checking)
            throw new DomainException("Receita fixa deve entrar em uma conta corrente.");

        if (!account.IsActive)
            throw new DomainException("A conta informada está inativa.");
    }
}
