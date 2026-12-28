using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application.DTOs.Debts;
using Tracker.Application.Interfaces;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class DebtService : IDebtService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGenerator;

    public DebtService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGenerator)
    {
        _db = db;
        _currentUser = currentUser;
        _idGenerator = idGenerator;
    }

    public async Task<IReadOnlyList<DebtDto>> GetAllAsync(DebtType? type, DebtStatus? status, CancellationToken ct)
    {
        IQueryable<Debt> query = _db.Debts.AsNoTracking();
        if (type.HasValue) query = query.Where(d => d.Type == type.Value);
        if (status.HasValue) query = query.Where(d => d.Status == status.Value);

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DebtDto(
                d.Id, d.Type, d.PersonName, d.PersonContact, d.Amount,
                d.SettledAmount, d.DueDate, d.Status, d.Notes,
                DateOnly.FromDateTime(d.CreatedAt)))
            .ToListAsync(ct);
    }

    public async Task<DebtDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Debts.AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DebtDto(
                d.Id, d.Type, d.PersonName, d.PersonContact, d.Amount,
                d.SettledAmount, d.DueDate, d.Status, d.Notes,
                DateOnly.FromDateTime(d.CreatedAt)))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<DebtRepaymentDto>> GetRepaymentsAsync(Guid debtId, CancellationToken ct)
    {
        var debtExists = await _db.Debts.AsNoTracking().AnyAsync(d => d.Id == debtId, ct);
        if (!debtExists) throw new NotFoundException($"No Debt with id '{debtId}' was found.");

        return await _db.DebtRepayments.AsNoTracking()
            .Where(r => r.DebtId == debtId)
            .OrderByDescending(r => r.PaymentDate)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => new DebtRepaymentDto(
                r.Id, r.DebtId, r.Amount, r.PaymentDate, r.AccountId, r.TransactionId, r.Note, r.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<DebtDto> CreateAsync(CreateDebtRequest request, CancellationToken ct)
    {
        var personName = request.PersonName.Trim();
        if (string.IsNullOrWhiteSpace(personName))
            throw ValidationException.ForField("personName", "Person name is required.");

        if (request.Amount <= 0)
            throw ValidationException.ForField("amount", "Amount must be greater than zero.");

        var debt = new Debt
        {
            Id = _idGenerator.NewId(),
            OwnerId = _currentUser.Id,
            Type = request.Type,
            PersonName = personName,
            PersonContact = NormalizeOptional(request.PersonContact),
            Amount = decimal.Round(request.Amount, 2),
            SettledAmount = 0m,
            DueDate = request.DueDate,
            Status = DebtStatus.UNPAID,
            Notes = NormalizeOptional(request.Notes),
            CreatedAt = DateTime.UtcNow
        };

        _db.Debts.Add(debt);
        await _db.SaveChangesAsync(ct);
        return MapToDto(debt);
    }

    public async Task<DebtDto> UpdateAsync(Guid id, UpdateDebtRequest request, CancellationToken ct)
    {
        var existing = await _db.Debts.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException($"No Debt with id '{id}' was found.");

        var personName = request.PersonName.Trim();
        if (string.IsNullOrWhiteSpace(personName))
            throw ValidationException.ForField("personName", "Person name is required.");

        var amount = decimal.Round(request.Amount, 2);
        if (amount <= 0)
            throw ValidationException.ForField("amount", "Amount must be greater than zero.");

        if (amount < existing.SettledAmount)
            throw ValidationException.ForField("amount", $"Total amount cannot be less than already settled amount ({existing.SettledAmount:0.00}).");

        existing.Type = request.Type;
        existing.PersonName = personName;
        existing.PersonContact = NormalizeOptional(request.PersonContact);
        existing.Amount = amount;
        existing.DueDate = request.DueDate;
        existing.Notes = NormalizeOptional(request.Notes);
        existing.Status = CalculateStatus(existing.Amount, existing.SettledAmount);
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return MapToDto(existing);
    }

    public async Task<DebtDto> SettleAsync(Guid id, SettleDebtRequest request, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var existing = await _db.Debts.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException($"No Debt with id '{id}' was found.");

        if (existing.Status == DebtStatus.SETTLED)
            throw new ValidationException("This debt is already fully settled.");

        var payment = decimal.Round(request.Amount, 2);
        if (payment <= 0)
            throw ValidationException.ForField("amount", "Repayment amount must be greater than zero.");

        var remaining = existing.Amount - existing.SettledAmount;
        if (payment > remaining)
            throw ValidationException.ForField("amount", $"Repayment amount cannot exceed remaining balance ({remaining:0.00}).");

        if (request.AccountId.HasValue)
        {
            var accountExists = await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct);
            if (!accountExists) throw ValidationException.ForField("accountId", "Account was not found.");
        }

        if (request.TransactionId.HasValue)
        {
            var txnExists = await _db.Transactions.AnyAsync(t => t.Id == request.TransactionId.Value, ct);
            if (!txnExists) throw ValidationException.ForField("transactionId", "Transaction was not found.");
        }

        existing.SettledAmount += payment;
        existing.Status = CalculateStatus(existing.Amount, existing.SettledAmount);
        existing.UpdatedAt = DateTime.UtcNow;

        _db.DebtRepayments.Add(new DebtRepayment
        {
            Id = _idGenerator.NewId(),
            OwnerId = _currentUser.Id,
            DebtId = existing.Id,
            Amount = payment,
            PaymentDate = request.PaymentDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            AccountId = request.AccountId,
            TransactionId = request.TransactionId,
            Note = NormalizeOptional(request.Note),
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MapToDto(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.Debts.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException($"No Debt with id '{id}' was found.");

        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private static DebtStatus CalculateStatus(decimal amount, decimal settledAmount)
    {
        if (settledAmount >= amount) return DebtStatus.SETTLED;
        if (settledAmount > 0) return DebtStatus.PARTIAL;
        return DebtStatus.UNPAID;
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DebtDto MapToDto(Debt d) => new(
        d.Id, d.Type, d.PersonName, d.PersonContact, d.Amount,
        d.SettledAmount, d.DueDate, d.Status, d.Notes,
        DateOnly.FromDateTime(d.CreatedAt));
}
