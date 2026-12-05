using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Backend.Models;

public class User
{
    public string UserId { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!; // Plain-text storage follows the current project specification; do not use for real accounts.
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public DateTimeOffset? PhoneUpdatedAt { get; set; }
    public string? SecurityQuestion1 { get; set; }
    public string? SecurityAnswerHash1 { get; set; }
    public string? SecurityQuestion2 { get; set; }
    public string? SecurityAnswerHash2 { get; set; }
    public string? SecurityQuestion3 { get; set; }
    public string? SecurityAnswerHash3 { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateOnly? LockoutUntilDate { get; set; }
    public TimeOnly? LockoutUntilTime { get; set; }
    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<PaymentMethod> PaymentMethods { get; set; } = new List<PaymentMethod>();
}

public class Category
{
    [ValidateNever]
    public string CategoryId { get; set; } = null!;
    public string CategoryName { get; set; } = null!;
    public string CategoryType { get; set; } = null!;
    public string Status { get; set; } = "Active";
    public string UserId { get; set; } = null!;
}

public class PaymentMethod
{
    [ValidateNever]
    public string PaymentMethodId { get; set; } = null!;
    public string PaymentMethodName { get; set; } = null!;
    public string Status { get; set; } = "Active";
    public string UserId { get; set; } = null!;
}

public class FinanceTransaction
{
    [ValidateNever]
    public string TransactionId { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly TransactionDate { get; set; }
    public TimeOnly TransactionTime { get; set; }
    public string TransactionType { get; set; } = null!;
    public string? Description { get; set; }
    public string? OccurrenceId { get; set; }
    public string UserId { get; set; } = null!;
    public string CategoryId { get; set; } = null!;
    public string PaymentMethodId { get; set; } = null!;
}

public class Budget
{
    [ValidateNever]
    public string BudgetId { get; set; } = null!;
    public decimal AllocatedAmount { get; set; }
    public string PeriodType { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Status { get; set; } = "Active";
    public string UserId { get; set; } = null!;
    public string CategoryId { get; set; } = null!;
}

public class SavingsGoal
{
    [ValidateNever]
    public string GoalId { get; set; } = null!;
    public decimal TargetAmount { get; set; }
    public DateOnly? TargetDate { get; set; }
    public string? Description { get; set; }
    public string UserId { get; set; } = null!;
    public string GoalName { get; set; } = null!;
}

public class SavingsContribution
{
    [ValidateNever]
    public string ContributionId { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly ContributionDate { get; set; }
    public string? Description { get; set; }
    public string GoalId { get; set; } = null!;
    public string UserId { get; set; } = null!;
}

public class RecurringSchedule
{
    [ValidateNever]
    public string ScheduleId { get; set; } = null!;
    public string ScheduleTitle { get; set; } = null!;
    public string ScheduleType { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Frequency { get; set; } = null!;
    public DateOnly NextDueDate { get; set; }
    public string? DescriptionSchedule { get; set; }
    public string Status { get; set; } = "Active";
    public string UserId { get; set; } = null!;
    public string CategoryId { get; set; } = null!;
}

public class RecurringOccurrence
{
    [ValidateNever]
    public string OccurrenceId { get; set; } = null!;
    public DateOnly DueDate { get; set; }
    public decimal ScheduledAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string UserId { get; set; } = null!;
    public string ScheduleId { get; set; } = null!;
}

public class DebtRecord
{
    [ValidateNever]
    public string DebtId { get; set; } = null!;
    public string DebtType { get; set; } = null!;
    public string PersonName { get; set; } = null!;
    public decimal PrincipalAmount { get; set; }
    public DateOnly DebtDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public int? RepaymentDurationMonths { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
    public string UserId { get; set; } = null!;
}

public class DebtRepayment
{
    [ValidateNever]
    public string RepaymentId { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly RepaymentDate { get; set; }
    public string? Description { get; set; }
    public string DebtId { get; set; } = null!;
    public string UserId { get; set; } = null!;
}
