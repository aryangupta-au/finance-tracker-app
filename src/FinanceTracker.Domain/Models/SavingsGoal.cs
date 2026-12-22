using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Models;

/// <summary>A named savings target, e.g. an emergency fund or a holiday.</summary>
public sealed class SavingsGoal
{
    public SavingsGoal(
        Guid id,
        string name,
        decimal targetAmountAud,
        decimal savedAmountAud,
        DateOnly? targetDate = null,
        SavingsGoalStatus status = SavingsGoalStatus.Active)
    {
        Id = Guard.RequiredId(id, nameof(Id));
        Name = Guard.Required(name, nameof(Name), 80);
        TargetAmountAud = Guard.PositiveAmount(targetAmountAud, nameof(TargetAmountAud));
        SavedAmountAud = Guard.NonNegativeAmount(savedAmountAud, nameof(SavedAmountAud));
        TargetDate = targetDate;
        Status = SavedAmountAud >= TargetAmountAud
            ? SavingsGoalStatus.Completed
            : status;
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public decimal TargetAmountAud { get; private set; }
    public decimal SavedAmountAud { get; private set; }
    public DateOnly? TargetDate { get; private set; }
    public SavingsGoalStatus Status { get; private set; }

    public decimal RemainingAud =>
        Money.RoundToCents(Math.Max(0m, TargetAmountAud - SavedAmountAud));

    public decimal PercentageComplete =>
        Money.RoundToCents(Math.Min(100m, SavedAmountAud / TargetAmountAud * 100m));

    public void Contribute(decimal amountAud)
    {
        if (Status == SavingsGoalStatus.Paused)
            throw new InvalidOperationException("Cannot contribute to a paused savings goal.");

        SavedAmountAud = Money.RoundToCents(
            SavedAmountAud + Guard.PositiveAmount(amountAud, nameof(amountAud)));

        if (SavedAmountAud >= TargetAmountAud)
            Status = SavingsGoalStatus.Completed;
    }

    public void Withdraw(decimal amountAud)
    {
        var amount = Guard.PositiveAmount(amountAud, nameof(amountAud));
        if (amount > SavedAmountAud)
            throw new InvalidOperationException("Withdrawal cannot exceed the amount saved.");

        SavedAmountAud = Money.RoundToCents(SavedAmountAud - amount);
        if (Status == SavingsGoalStatus.Completed)
            Status = SavingsGoalStatus.Active;
    }

    public void Pause()
    {
        if (Status == SavingsGoalStatus.Active)
            Status = SavingsGoalStatus.Paused;
    }

    public void Resume()
    {
        if (Status == SavingsGoalStatus.Paused)
            Status = SavingsGoalStatus.Active;
    }

    /// <summary>
    /// Monthly contribution needed to reach the target by
    /// <see cref="TargetDate"/>, or <c>null</c> when no target date is set
    /// or the goal is already complete.
    /// </summary>
    public decimal? RequiredMonthlyContribution(DateOnly today)
    {
        if (TargetDate is null || RemainingAud == 0m)
            return null;

        var months = (TargetDate.Value.Year - today.Year) * 12
                     + TargetDate.Value.Month - today.Month;
        if (TargetDate.Value.Day > today.Day)
            months += 1;

        months = Math.Max(1, months);
        return Money.RoundToCents(RemainingAud / months);
    }
}
