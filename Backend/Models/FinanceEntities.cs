using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Backend.Models;

public class User
{
    public string UserId { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutUntil { get; set; }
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
    public string? PaymentMethodId { get; set; }
    public string PaymentMethodName { get; set; } = null!;
    public string Status { get; set; } = "Active";
    public string UserId { get; set; } = null!;
}

public class FinanceTransaction
{
    [ValidateNever]
    public string TransactionId { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime TransactionDateTime { get; set; }
    public string? Description { get; set; }
    public string UserId { get; set; } = null!;
    public string CategoryId { get; set; } = null!;
    public string PaymentMethodId { get; set; } = null!;

    // Request/response compatibility fields. These are derived and are not database columns.
    [NotMapped]
    public DateOnly TransactionDate { get; set; }
    [NotMapped]
    public TimeOnly TransactionTime { get; set; }
    [NotMapped]
    public string TransactionType { get; set; } = null!;
}

public sealed class TransactionRequest
{
    public decimal? Amount { get; set; }
    public DateOnly? TransactionDate { get; set; }
    public TimeOnly? TransactionTime { get; set; }
    public string? TransactionType { get; set; }
    public string? Description { get; set; }
    public string? CategoryId { get; set; }
    public string? PaymentMethodId { get; set; }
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
