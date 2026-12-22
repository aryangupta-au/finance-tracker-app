using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed class SavingsGoalService
{
    private readonly ISavingsGoalRepository _goals;

    public SavingsGoalService(ISavingsGoalRepository goals) => _goals = goals;

    public Task<IReadOnlyList<SavingsGoal>> ListAsync(CancellationToken cancellationToken = default) =>
        _goals.ListAsync(cancellationToken);

    public async Task<SavingsGoal> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _goals.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Savings goal", id);

    public async Task<SavingsGoal> CreateAsync(
        string name,
        decimal targetAmountAud,
        decimal savedAmountAud,
        DateOnly? targetDate,
        CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Required(name, "name")
            .MaxLength(name, "name", 80)
            .Positive(targetAmountAud, "targetAmountAud")
            .MoneyToTheCent(targetAmountAud, "targetAmountAud")
            .NonNegative(savedAmountAud, "savedAmountAud")
            .MoneyToTheCent(savedAmountAud, "savedAmountAud")
            .ThrowIfInvalid();

        var goal = new SavingsGoal(
            Guid.NewGuid(), name, targetAmountAud, savedAmountAud, targetDate);
        await _goals.AddAsync(goal, cancellationToken);
        return goal;
    }

    public async Task<SavingsGoal> ContributeAsync(
        Guid id, decimal amountAud, CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Positive(amountAud, "amountAud")
            .MoneyToTheCent(amountAud, "amountAud")
            .ThrowIfInvalid();

        var goal = await GetAsync(id, cancellationToken);
        goal.Contribute(amountAud);
        await _goals.UpdateAsync(goal, cancellationToken);
        return goal;
    }

    public async Task<SavingsGoal> WithdrawAsync(
        Guid id, decimal amountAud, CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Positive(amountAud, "amountAud")
            .MoneyToTheCent(amountAud, "amountAud")
            .ThrowIfInvalid();

        var goal = await GetAsync(id, cancellationToken);
        goal.Withdraw(amountAud);
        await _goals.UpdateAsync(goal, cancellationToken);
        return goal;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _goals.DeleteAsync(id, cancellationToken);
}
