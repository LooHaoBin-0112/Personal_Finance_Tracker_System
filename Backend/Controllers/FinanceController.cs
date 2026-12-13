using System.Security.Claims;
using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/finance")]
public sealed class FinanceController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public FinanceController(ApplicationDbContext db) => _db = db;

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Authentication is required.");

    private static bool IsValidBudgetAmount(decimal amount)
    {
        var decimalPlaces = (decimal.GetBits(amount)[3] >> 16) & 0x7F;
        return amount > 0m && amount <= 99999999.99m && decimalPlaces <= 2;
    }

    private static bool IsValidBudgetDates(string periodType, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate) return false;

        try
        {
            return periodType switch
            {
                "Weekly" => endDate == startDate.AddDays(6),
                "Monthly" => endDate == startDate.AddMonths(1).AddDays(-1),
                "Yearly" => endDate == startDate.AddYears(1).AddDays(-1),
                "Custom" => true,
                _ => false
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private async Task<string> NextIdAsync<TEntity>(IQueryable<TEntity> query, string property, string prefix, int digits)
        where TEntity : class
    {
        var ids = await query.Select(x => EF.Property<string>(x, property)).ToListAsync();
        var max = ids.Select(id => int.TryParse(id[prefix.Length..], out var value) ? value : 0).DefaultIfEmpty(0).Max();
        return prefix + (max + 1).ToString($"D{digits}");
    }

    [HttpGet("health")]
    [AllowAnonymous]
    public async Task<IActionResult> GetHealth()
    {
        try
        {
            var connected = await _db.Database.CanConnectAsync();
            return Ok(new { api = "online", database = connected ? "connected" : "unavailable" });
        }
        catch
        {
            return StatusCode(503, new { api = "online", database = "unavailable" });
        }
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
        => Ok(await _db.Categories.Where(x => x.UserId == CurrentUserId).OrderBy(x => x.CategoryName).ToListAsync());

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(Category input)
    {
        input.UserId = CurrentUserId;
        input.CategoryName = input.CategoryName?.Trim() ?? string.Empty;
        if (input.CategoryName.Length is < 1 or > 30 || input.CategoryType is not ("Income" or "Expense"))
            return BadRequest(new { message = "Enter a category name (1–30 characters) and a valid type." });
        var existing = await _db.Categories.FirstOrDefaultAsync(x => x.UserId == input.UserId && x.CategoryName.ToLower() == input.CategoryName.ToLower() && x.CategoryType == input.CategoryType);
        if (existing is not null)
        {
            existing.Status = "Active";
            await _db.SaveChangesAsync();
            return Ok(existing);
        }

        input.CategoryId = await NextIdAsync(_db.Categories, nameof(Category.CategoryId), "CAT", 7);
        input.Status = "Active";
        _db.Categories.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpDelete("categories/{id}")]
    public async Task<IActionResult> DeactivateCategory(string id)
    {
        var category = await _db.Categories.SingleOrDefaultAsync(x => x.CategoryId == id && x.UserId == CurrentUserId);
        if (category is null) return NotFound(new { message = "Category not found." });
        category.Status = "Inactive";
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods()
        => Ok(await _db.PaymentMethods.Where(x => x.UserId == CurrentUserId).OrderBy(x => x.PaymentMethodName).ToListAsync());

    [HttpDelete("payment-methods/{id}")]
    public async Task<IActionResult> DeactivatePaymentMethod(string id)
    {
        var paymentMethod = await _db.PaymentMethods.SingleOrDefaultAsync(x => x.PaymentMethodId == id && x.UserId == CurrentUserId);
        if (paymentMethod is null) return NotFound(new { message = "Payment method not found." });
        paymentMethod.Status = "Inactive";
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("payment-methods")]
    public async Task<IActionResult> CreatePaymentMethod(PaymentMethod input)
    {
        input.UserId = CurrentUserId;
        input.PaymentMethodName = input.PaymentMethodName?.Trim() ?? string.Empty;
        if (input.PaymentMethodName.Length is < 1 or > 30)
            return BadRequest(new { message = "Payment method name must contain 1–30 characters." });
        if (await _db.PaymentMethods.AnyAsync(x => x.UserId == input.UserId && x.PaymentMethodName == input.PaymentMethodName))
            return Conflict(new { message = "This payment method already exists." });

        input.PaymentMethodId = await NextIdAsync(_db.PaymentMethods, nameof(PaymentMethod.PaymentMethodId), "PMT", 7);
        input.Status = "Active";
        _db.PaymentMethods.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions()
    {
        var userId = CurrentUserId;
        var rows = await (
            from transaction in _db.Transactions
            join category in _db.Categories
                on new { transaction.UserId, transaction.CategoryId } equals new { category.UserId, category.CategoryId }
            where transaction.UserId == userId
            orderby transaction.TransactionDateTime descending
            select new { Transaction = transaction, category.CategoryType }).ToListAsync();

        return Ok(rows.Select(row => new
        {
            row.Transaction.TransactionId,
            row.Transaction.Amount,
            TransactionDate = DateOnly.FromDateTime(row.Transaction.TransactionDateTime),
            TransactionTime = TimeOnly.FromDateTime(row.Transaction.TransactionDateTime),
            TransactionType = row.CategoryType,
            row.Transaction.Description,
            row.Transaction.UserId,
            row.Transaction.CategoryId,
            row.Transaction.PaymentMethodId
        }));
    }

    [HttpPost("transactions")]
    public async Task<IActionResult> CreateTransaction(FinanceTransaction input)
    {
        input.UserId = CurrentUserId;
        if (input.Amount <= 0 || input.TransactionType is not ("Income" or "Expense"))
            return BadRequest(new { message = "Enter a positive amount and select Income or Expense." });
        if (input.TransactionDate > DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { message = "Transaction date cannot be later than today." });

        input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        if (input.Description?.Length > 30)
            return BadRequest(new { message = "Description cannot exceed 30 characters." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == input.UserId && x.Status == "Active");
        var method = string.IsNullOrWhiteSpace(input.PaymentMethodId) ? null : await _db.PaymentMethods.SingleOrDefaultAsync(x =>
            x.PaymentMethodId == input.PaymentMethodId && x.UserId == input.UserId && x.Status == "Active");

        if (category is null)
            return BadRequest(new { message = "Choose an active category from your account." });
        if (method is null)
            return BadRequest(new { message = "Choose an active payment method from your account." });
        if (category.CategoryType != input.TransactionType)
            return BadRequest(new { message = "Transaction type must match the selected category type." });

        var balances = await (from transaction in _db.Transactions
                              join cat in _db.Categories on new { transaction.UserId, transaction.CategoryId } equals new { cat.UserId, cat.CategoryId }
                              where transaction.UserId == input.UserId
                              group transaction by cat.CategoryType into g
                              select new { Type = g.Key, Total = g.Sum(x => x.Amount) }).ToListAsync();
        var income = balances.Where(x => x.Type == "Income").Sum(x => x.Total);
        var expense = balances.Where(x => x.Type == "Expense").Sum(x => x.Total);
        if (input.TransactionType == "Expense" && input.Amount > income - expense)
            return BadRequest(new { message = "Expense cannot exceed your available income balance." });

        input.TransactionId = await NextIdAsync(_db.Transactions, nameof(FinanceTransaction.TransactionId), "TRN", 6);
        input.TransactionDateTime = input.TransactionDate.ToDateTime(input.TransactionTime);
        _db.Transactions.Add(input);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            input.TransactionId,
            input.Amount,
            input.TransactionDate,
            input.TransactionTime,
            input.TransactionType,
            input.Description,
            input.UserId,
            input.CategoryId,
            input.PaymentMethodId
        });
    }

    [HttpPut("transactions/{id}")]
    public async Task<IActionResult> UpdateTransaction(string id, FinanceTransaction input)
    {
        var userId = CurrentUserId;
        var existing = await _db.Transactions.SingleOrDefaultAsync(x => x.TransactionId == id && x.UserId == userId);
        if (existing is null) return NotFound(new { message = "Transaction not found." });
        if (input.Amount <= 0 || input.TransactionType is not ("Income" or "Expense"))
            return BadRequest(new { message = "Enter a positive amount and select Income or Expense." });
        if (input.TransactionDate > DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { message = "Transaction date cannot be later than today." });
        var category = await _db.Categories.SingleOrDefaultAsync(x => x.CategoryId == input.CategoryId && x.UserId == userId && x.Status == "Active");
        if (category is null || category.CategoryType != input.TransactionType)
            return BadRequest(new { message = "Choose an active category that matches the transaction type." });
        if (string.IsNullOrWhiteSpace(input.PaymentMethodId) ||
            !await _db.PaymentMethods.AnyAsync(x => x.PaymentMethodId == input.PaymentMethodId && x.UserId == userId && x.Status == "Active"))
            return BadRequest(new { message = "Choose an active payment method from your account." });

        var totals = await (from transaction in _db.Transactions
                            join cat in _db.Categories on new { transaction.UserId, transaction.CategoryId } equals new { cat.UserId, cat.CategoryId }
                            where transaction.UserId == userId && transaction.TransactionId != id
                            group transaction by cat.CategoryType into g
                            select new { Type = g.Key, Total = g.Sum(x => x.Amount) }).ToListAsync();
        var income = totals.Where(x => x.Type == "Income").Sum(x => x.Total);
        var expense = totals.Where(x => x.Type == "Expense").Sum(x => x.Total);
        if (input.TransactionType == "Expense" && input.Amount > income - expense)
            return BadRequest(new { message = "Expense cannot exceed your available income balance." });

        existing.Amount = input.Amount;
        existing.TransactionDateTime = input.TransactionDate.ToDateTime(input.TransactionTime);
        existing.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        existing.CategoryId = input.CategoryId;
        existing.PaymentMethodId = input.PaymentMethodId;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Transaction updated." });
    }

    [HttpDelete("transactions/{id}")]
    public async Task<IActionResult> DeleteTransaction(string id)
    {
        var transaction = await _db.Transactions.SingleOrDefaultAsync(x => x.TransactionId == id && x.UserId == CurrentUserId);
        if (transaction is null) return NotFound(new { message = "Transaction not found." });
        _db.Transactions.Remove(transaction);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("budgets")]
    public async Task<IActionResult> GetBudgets()
        => Ok(await _db.Budgets.Where(x => x.UserId == CurrentUserId).OrderByDescending(x => x.StartDate).ToListAsync());

    [HttpPut("budgets/{id}")]
    public async Task<IActionResult> UpdateBudget(string id, Budget input, [FromQuery] bool replaceOverlapping = false)
    {
        var userId = CurrentUserId;
        var existing = await _db.Budgets.SingleOrDefaultAsync(x => x.BudgetId == id && x.UserId == userId);
        if (existing is null) return NotFound(new { message = "Budget not found." });
        if (!IsValidBudgetAmount(input.AllocatedAmount))
            return BadRequest(new { message = "Budget amount must be between RM 0.01 and RM 99,999,999.99, with no more than 2 decimal places." });
        if (!IsValidBudgetDates(input.PeriodType, input.StartDate, input.EndDate))
            return BadRequest(new { message = "Check the selected period and date range. Weekly, Monthly and Yearly dates must match the selected period." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == userId &&
            x.Status == "Active" && x.CategoryType == "Expense");
        if (category is null)
            return BadRequest(new { message = "A budget must use one of your active expense categories." });

        var overlappingBudgets = existing.Status == "Active"
            ? await _db.Budgets.Where(x =>
                x.BudgetId != id && x.UserId == userId && x.CategoryId == input.CategoryId &&
                x.Status == "Active" && x.StartDate <= input.EndDate && input.StartDate <= x.EndDate).ToListAsync()
            : new List<Budget>();

        if (overlappingBudgets.Count > 0 && !replaceOverlapping)
            return Conflict(new { message = "One or more active budgets for this category overlap the selected date range." });

        foreach (var overlappingBudget in overlappingBudgets)
            overlappingBudget.Status = "Inactive";

        existing.AllocatedAmount = input.AllocatedAmount;
        existing.PeriodType = input.PeriodType;
        existing.StartDate = input.StartDate;
        existing.EndDate = input.EndDate;
        existing.CategoryId = input.CategoryId;
        await _db.SaveChangesAsync();
        return Ok(existing);
    }

    [HttpDelete("budgets/{id}")]
    public async Task<IActionResult> DeactivateBudget(string id)
    {
        var budget = await _db.Budgets.SingleOrDefaultAsync(x => x.BudgetId == id && x.UserId == CurrentUserId);
        if (budget is null) return NotFound(new { message = "Budget not found." });
        budget.Status = "Inactive";
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("budgets")]
    public async Task<IActionResult> CreateBudget(Budget input, [FromQuery] bool replaceOverlapping = false)
    {
        input.UserId = CurrentUserId;
        if (!IsValidBudgetAmount(input.AllocatedAmount))
            return BadRequest(new { message = "Budget amount must be between RM 0.01 and RM 99,999,999.99, with no more than 2 decimal places." });
        if (!IsValidBudgetDates(input.PeriodType, input.StartDate, input.EndDate))
            return BadRequest(new { message = "Check the selected period and date range. Weekly, Monthly and Yearly dates must match the selected period." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == input.UserId &&
            x.Status == "Active" && x.CategoryType == "Expense");
        if (category is null)
            return BadRequest(new { message = "A budget must use one of your active expense categories." });

        var overlappingBudgets = await _db.Budgets.Where(x =>
            x.UserId == input.UserId && x.CategoryId == input.CategoryId && x.Status == "Active" &&
            x.StartDate <= input.EndDate && input.StartDate <= x.EndDate).ToListAsync();

        if (overlappingBudgets.Count > 0 && !replaceOverlapping)
            return Conflict(new { message = "One or more active budgets for this category overlap the selected date range." });

        foreach (var overlappingBudget in overlappingBudgets)
            overlappingBudget.Status = "Inactive";

        input.BudgetId = await NextIdAsync(_db.Budgets, nameof(Budget.BudgetId), "BUD", 7);
        input.Status = "Active";
        _db.Budgets.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }
}
