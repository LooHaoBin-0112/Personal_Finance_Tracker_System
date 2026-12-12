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
        if (await _db.Categories.AnyAsync(x => x.UserId == input.UserId && x.CategoryName == input.CategoryName && x.CategoryType == input.CategoryType))
            return Conflict(new { message = "This category already exists." });

        input.CategoryId = await NextIdAsync(_db.Categories, nameof(Category.CategoryId), "CAT", 7);
        input.Status = "Active";
        _db.Categories.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods()
        => Ok(await _db.PaymentMethods.Where(x => x.UserId == CurrentUserId).OrderBy(x => x.PaymentMethodName).ToListAsync());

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

        input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        if (input.Description?.Length > 30)
            return BadRequest(new { message = "Description cannot exceed 30 characters." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == input.UserId && x.Status == "Active");
        var method = await _db.PaymentMethods.SingleOrDefaultAsync(x =>
            x.PaymentMethodId == input.PaymentMethodId && x.UserId == input.UserId && x.Status == "Active");

        if (category is null || method is null)
            return BadRequest(new { message = "Choose an active category and payment method from your account." });
        if (category.CategoryType != input.TransactionType)
            return BadRequest(new { message = "Transaction type must match the selected category type." });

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

    [HttpGet("budgets")]
    public async Task<IActionResult> GetBudgets()
        => Ok(await _db.Budgets.Where(x => x.UserId == CurrentUserId).OrderByDescending(x => x.StartDate).ToListAsync());

    [HttpPost("budgets")]
    public async Task<IActionResult> CreateBudget(Budget input)
    {
        input.UserId = CurrentUserId;
        if (input.AllocatedAmount <= 0 || input.EndDate < input.StartDate)
            return BadRequest(new { message = "Check the budget amount and date range." });
        if (input.PeriodType is not ("Weekly" or "Monthly" or "Custom"))
            return BadRequest(new { message = "Select a valid budget period." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == input.UserId &&
            x.Status == "Active" && x.CategoryType == "Expense");
        if (category is null)
            return BadRequest(new { message = "A budget must use one of your active expense categories." });

        if (input.Status == "Active" && await _db.Budgets.AnyAsync(x =>
            x.UserId == input.UserId && x.CategoryId == input.CategoryId && x.Status == "Active" &&
            x.StartDate <= input.EndDate && input.StartDate <= x.EndDate))
            return Conflict(new { message = "An active budget for this category already overlaps the selected date range." });

        input.BudgetId = await NextIdAsync(_db.Budgets, nameof(Budget.BudgetId), "BUD", 7);
        input.Status = "Active";
        _db.Budgets.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }
}
