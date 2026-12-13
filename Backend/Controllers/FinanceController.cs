using System.Data;
using System.Security.Claims;
using System.Text;
using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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

    private static bool IsSerializationFailure(Exception exception) =>
        exception.GetBaseException() is PostgresException postgresException &&
        postgresException.SqlState == "40001";

    private static bool IsUniqueConstraintViolation(Exception exception) =>
        exception.GetBaseException() is PostgresException postgresException &&
        postgresException.SqlState == "23505";

    private static bool IsValidBudgetAmount(decimal amount)
    {
        var decimalPlaces = (decimal.GetBits(amount)[3] >> 16) & 0x7F;
        return amount > 0m && amount <= 99999999.99m && decimalPlaces <= 2;
    }

    private static bool IsValidBudgetDates(string periodType, DateOnly startDate, DateOnly endDate)
    {
        if (startDate == default || endDate == default || endDate < startDate) return false;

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
        var max = ids
            .Where(id => !string.IsNullOrEmpty(id) && id.StartsWith(prefix, StringComparison.Ordinal) && id.Length > prefix.Length)
            .Select(id => int.TryParse(id[prefix.Length..], out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();
        if (max >= (int)Math.Pow(10, digits) - 1)
            throw new InvalidOperationException($"The {prefix} identifier range is exhausted.");
        return prefix + (max + 1).ToString($"D{digits}");
    }

    private static bool IsValidTransactionAmount(decimal? amount)
    {
        if (!amount.HasValue) return false;
        var decimalPlaces = (decimal.GetBits(amount.Value)[3] >> 16) & 0x7F;
        return amount.Value > 0m && amount.Value <= 99999999.99m && decimalPlaces <= 2;
    }

    private static DateTime MalaysiaNow() => DateTime.UtcNow.AddHours(8);
    private static DateOnly MalaysiaToday() => DateOnly.FromDateTime(MalaysiaNow());

    private static int CountUnicodeScalars(string value)
    {
        var count = 0;
        foreach (var rune in value.EnumerateRunes()) count++;
        return count;
    }

    private static bool IsValidDescription(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        (!value.Any(char.IsControl) && CountUnicodeScalars(value.Trim()) <= 30);

    private static bool IsValidOptionName(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !value.Any(char.IsControl) &&
        CountUnicodeScalars(value.Trim()) is >= 1 and <= 30;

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
        if (!IsValidOptionName(input.CategoryName) || input.CategoryType is not ("Income" or "Expense"))
            return BadRequest(new { message = "Enter a category name (1–30 characters, no control characters) and a valid type." });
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
        if (!IsValidOptionName(input.PaymentMethodName))
            return BadRequest(new { message = "Payment method name must contain 1–30 characters and no control characters." });
        var existingMethod = await _db.PaymentMethods.FirstOrDefaultAsync(x =>
            x.UserId == input.UserId && x.PaymentMethodName.ToLower() == input.PaymentMethodName.ToLower());
        if (existingMethod is not null)
        {
            existingMethod.Status = "Active";
            await _db.SaveChangesAsync();
            return Ok(existingMethod);
        }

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
    public async Task<IActionResult> CreateTransaction(TransactionRequest input)
    {
        var userId = CurrentUserId;
        if (!IsValidTransactionAmount(input.Amount))
            return BadRequest(new { message = "Transaction amount must be between RM 0.01 and RM 99,999,999.99, with no more than 2 decimal places." });
        if (input.TransactionType is not ("Income" or "Expense"))
            return BadRequest(new { message = "Transaction type must be Income or Expense." });
        if (!input.TransactionDate.HasValue || input.TransactionDate.Value == default)
            return BadRequest(new { message = "A valid transaction date is required." });
        if (input.TransactionDate.Value > MalaysiaToday())
            return BadRequest(new { message = "Transaction date cannot be later than today in Malaysia." });
        if (!input.TransactionTime.HasValue)
            return BadRequest(new { message = "A valid transaction time is required." });
        if (input.TransactionDate.Value == MalaysiaToday() && input.TransactionTime.Value > TimeOnly.FromDateTime(MalaysiaNow()))
            return BadRequest(new { message = "Transaction time cannot be in the future." });
        if (!IsValidDescription(input.Description))
            return BadRequest(new { message = "Description cannot exceed 30 characters or contain control characters." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == userId && x.Status == "Active");
        var method = string.IsNullOrWhiteSpace(input.PaymentMethodId) ? null : await _db.PaymentMethods.SingleOrDefaultAsync(x =>
            x.PaymentMethodId == input.PaymentMethodId && x.UserId == userId && x.Status == "Active");

        if (category is null)
            return BadRequest(new { message = "Choose an active category from your account." });
        if (method is null)
            return BadRequest(new { message = "Choose an active payment method from your account." });
        if (category.CategoryType != input.TransactionType)
            return BadRequest(new { message = "Transaction type must match the selected category type." });

        await using var transactionScope = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var balances = await (from row in _db.Transactions
                                  join cat in _db.Categories on new { row.UserId, row.CategoryId } equals new { cat.UserId, cat.CategoryId }
                                  where row.UserId == userId
                                  group row by cat.CategoryType into g
                                  select new { Type = g.Key, Total = g.Sum(x => x.Amount) }).ToListAsync();
            var income = balances.Where(x => x.Type == "Income").Sum(x => x.Total);
            var expense = balances.Where(x => x.Type == "Expense").Sum(x => x.Total);
            if (input.TransactionType == "Expense" && input.Amount!.Value > income - expense)
                return BadRequest(new { message = "Expense cannot exceed your available income balance." });

            var transaction = new FinanceTransaction
            {
                TransactionId = await NextIdAsync(_db.Transactions, nameof(FinanceTransaction.TransactionId), "TRN", 6),
                Amount = input.Amount.Value,
                TransactionDateTime = input.TransactionDate.Value.ToDateTime(input.TransactionTime.Value),
                Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
                UserId = userId,
                CategoryId = input.CategoryId!,
                PaymentMethodId = input.PaymentMethodId!,
            };
            _db.Transactions.Add(transaction);
            await _db.SaveChangesAsync();
            await transactionScope.CommitAsync();
            return Ok(new { transaction.TransactionId, transaction.Amount, input.TransactionDate, input.TransactionTime, input.TransactionType, transaction.Description, transaction.UserId, transaction.CategoryId, transaction.PaymentMethodId });
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict(new { message = "Another transaction was saved at the same time. Refresh the records and try again." });
        }
        catch (Exception exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict(new { message = "Another transaction was recorded at the same time. Refresh the records before submitting again." });
        }
    }

    [HttpPut("transactions/{id}")]
    public async Task<IActionResult> UpdateTransaction(string id, TransactionRequest input)
    {
        var userId = CurrentUserId;
        var existing = await _db.Transactions.SingleOrDefaultAsync(x => x.TransactionId == id && x.UserId == userId);
        if (existing is null) return NotFound(new { message = "Transaction not found. It may have been deleted in another tab." });
        if (!IsValidTransactionAmount(input.Amount))
            return BadRequest(new { message = "Transaction amount must be between RM 0.01 and RM 99,999,999.99, with no more than 2 decimal places." });
        if (input.TransactionType is not ("Income" or "Expense"))
            return BadRequest(new { message = "Transaction type must be Income or Expense." });
        if (!input.TransactionDate.HasValue || input.TransactionDate.Value == default)
            return BadRequest(new { message = "A valid transaction date is required." });
        if (input.TransactionDate.Value > MalaysiaToday())
            return BadRequest(new { message = "Transaction date cannot be later than today in Malaysia." });
        if (!input.TransactionTime.HasValue)
            return BadRequest(new { message = "A valid transaction time is required." });
        if (input.TransactionDate.Value == MalaysiaToday() && input.TransactionTime.Value > TimeOnly.FromDateTime(MalaysiaNow()))
            return BadRequest(new { message = "Transaction time cannot be in the future." });
        if (!IsValidDescription(input.Description))
            return BadRequest(new { message = "Description cannot exceed 30 characters or contain control characters." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == userId && x.Status == "Active");
        if (category is null || category.CategoryType != input.TransactionType)
            return BadRequest(new { message = "Choose an active category that matches the transaction type." });
        if (string.IsNullOrWhiteSpace(input.PaymentMethodId) ||
            !await _db.PaymentMethods.AnyAsync(x => x.PaymentMethodId == input.PaymentMethodId && x.UserId == userId && x.Status == "Active"))
            return BadRequest(new { message = "Choose an active payment method from your account." });

        await using var transactionScope = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var totals = await (from row in _db.Transactions
                                join cat in _db.Categories on new { row.UserId, row.CategoryId } equals new { cat.UserId, cat.CategoryId }
                                where row.UserId == userId && row.TransactionId != id
                                group row by cat.CategoryType into g
                                select new { Type = g.Key, Total = g.Sum(x => x.Amount) }).ToListAsync();
            var income = totals.Where(x => x.Type == "Income").Sum(x => x.Total);
            var expense = totals.Where(x => x.Type == "Expense").Sum(x => x.Total);
            if (input.TransactionType == "Expense" && input.Amount!.Value > income - expense)
                return BadRequest(new { message = "Expense cannot exceed your available income balance." });

            existing.Amount = input.Amount.Value;
            existing.TransactionDateTime = input.TransactionDate.Value.ToDateTime(input.TransactionTime.Value);
            existing.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
            existing.CategoryId = input.CategoryId!;
            existing.PaymentMethodId = input.PaymentMethodId!;
            await _db.SaveChangesAsync();
            await transactionScope.CommitAsync();
            return Ok(new { message = "Transaction updated." });
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict(new { message = "Another transaction changed the available balance at the same time. Refresh and try again." });
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound(new { message = "This transaction was deleted in another tab. Refresh the records." });
        }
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
        if (existing.Status != "Active") return StatusCode(410, new { message = "This budget was deactivated in another tab. Refresh the Budget Records before editing it again." });
        if (!IsValidBudgetAmount(input.AllocatedAmount))
            return BadRequest(new { message = "Budget amount must be between RM 0.01 and RM 99,999,999.99, with no more than 2 decimal places." });
        if (!IsValidBudgetDates(input.PeriodType, input.StartDate, input.EndDate))
            return BadRequest(new { message = "Check the selected period and date range. Weekly, Monthly and Yearly dates must match the selected period." });

        var category = await _db.Categories.SingleOrDefaultAsync(x =>
            x.CategoryId == input.CategoryId && x.UserId == userId &&
            x.Status == "Active" && x.CategoryType == "Expense");
        if (category is null)
            return BadRequest(new { message = "A budget must use one of your active expense categories." });

        await using var transactionScope = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var overlappingBudgets = await _db.Budgets.Where(x =>
                x.BudgetId != id && x.UserId == userId && x.CategoryId == input.CategoryId &&
                x.Status == "Active" && x.StartDate <= input.EndDate && input.StartDate <= x.EndDate).ToListAsync();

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
            await transactionScope.CommitAsync();
            return Ok(existing);
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict(new { message = "Another budget was changed at the same time. Refresh Budget Records and try again." });
        }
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

        await using var transactionScope = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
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
            await transactionScope.CommitAsync();
            return Ok(input);
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict(new { message = "Another budget was created at the same time. Refresh Budget Records and try again." });
        }
        catch (Exception exception) when (IsUniqueConstraintViolation(exception))
        {
            return Conflict(new { message = "Another budget was created at the same time. Refresh Budget Records before submitting again." });
        }
    }
}
