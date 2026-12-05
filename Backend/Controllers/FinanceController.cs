using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

[ApiController]
[Route("api/finance")]
public class FinanceController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public FinanceController(ApplicationDbContext db) => _db = db;

    // The user ID is supplied by the current demo session until authentication is connected.
    private static string RequireUser(string? userId) => string.IsNullOrWhiteSpace(userId)
        ? throw new ArgumentException("User_ID is required.")
        : userId;

    private async Task<string> NextIdAsync<TEntity>(IQueryable<TEntity> query, string property, string prefix, int digits)
        where TEntity : class
    {
        var ids = await query.Select(x => EF.Property<string>(x, property)).ToListAsync();
        var max = ids.Select(id => int.TryParse(id[prefix.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return prefix + (max + 1).ToString($"D{digits}");
    }


    // Return the profile details and the server-calculated phone number change availability.
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == id);
        if (user is null) return NotFound("User profile not found.");

        var nextPhoneChangeAt = user.PhoneUpdatedAt?.AddDays(30);
        return Ok(new
        {
            userId = user.UserId,
            firstName = user.FirstName,
            lastName = user.LastName,
            email = user.Email,
            dateOfBirth = user.DateOfBirth?.ToString("yyyy-MM-dd"),
            gender = user.Gender,
            phoneNumber = user.PhoneNumber,
            address = user.Address,
            phoneChangeAvailable = !nextPhoneChangeAt.HasValue || DateTimeOffset.UtcNow >= nextPhoneChangeAt.Value,
            nextPhoneChangeAt
        });
    }

    private static string? NormalizeMalaysianPhoneNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var digits = System.Text.RegularExpressions.Regex.Replace(value, @"\\D", "");
        if (digits.StartsWith("60", StringComparison.Ordinal)) digits = digits[2..];
        if (digits.StartsWith("0", StringComparison.Ordinal)) digits = digits[1..];
        return "+60" + digits;
    }

    // Update profile details. A changed Malaysian phone number must contain 9-10 digits after +60.
    // The server enforces the same validation even if a request bypasses the frontend.
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromQuery] string userId, [FromBody] UpdateProfileRequest request)
    {
        var id = RequireUser(userId);
        if (request.UserId != id) return BadRequest("The profile user does not match the request user.");

        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == id);
        if (user is null) return NotFound("User profile not found.");

        var firstName = request.FirstName?.Trim() ?? "";
        var lastName = request.LastName?.Trim() ?? "";
        var email = request.Email?.Trim() ?? "";
        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        if (firstName.Length is < 1 or > 30 || lastName.Length is < 1 or > 30)
            return BadRequest("First name and last name must contain between 1 and 30 characters.");
        if (email.Length is < 3 or > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            return BadRequest("Please enter a valid email address.");
        if (request.Gender is not (null or "" or "Male" or "Female"))
            return BadRequest("Please select a valid gender.");
        if (request.DateOfBirth.HasValue && request.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest("Date of birth cannot be in the future.");
        if (phoneNumber is not null && !System.Text.RegularExpressions.Regex.IsMatch(phoneNumber, @"^\\+60[0-9]{9,10}$"))
            return BadRequest("Enter a Malaysian phone number with 9 to 10 digits after +60. Letters and symbols are not allowed.");

        var emailAlreadyUsed = await _db.Users.AnyAsync(x => x.UserId != id && x.Email.ToLower() == email.ToLower());
        if (emailAlreadyUsed) return Conflict("This email address is already registered.");

        var currentPhoneNumber = NormalizeMalaysianPhoneNumber(user.PhoneNumber);
        var phoneHasChanged = !string.Equals(currentPhoneNumber ?? "", phoneNumber ?? "", StringComparison.Ordinal);
        var nextPhoneChangeAt = user.PhoneUpdatedAt?.AddDays(30);
        if (phoneHasChanged && nextPhoneChangeAt.HasValue && DateTimeOffset.UtcNow < nextPhoneChangeAt.Value)
            return Conflict($"Phone number can only be changed once every 30 days. You can change it again on {nextPhoneChangeAt.Value:dd MMM yyyy}.");

        user.FirstName = firstName;
        user.LastName = lastName;
        user.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        user.Email = email;
        user.DateOfBirth = request.DateOfBirth;
        user.Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender;
        if (phoneHasChanged)
        {
            user.PhoneNumber = phoneNumber;
            user.PhoneUpdatedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync();

        var updatedNextPhoneChangeAt = user.PhoneUpdatedAt?.AddDays(30);
        return Ok(new
        {
            userId = user.UserId,
            firstName = user.FirstName,
            lastName = user.LastName,
            email = user.Email,
            dateOfBirth = user.DateOfBirth?.ToString("yyyy-MM-dd"),
            gender = user.Gender,
            phoneNumber = user.PhoneNumber,
            address = user.Address,
            phoneChangeAvailable = !updatedNextPhoneChangeAt.HasValue || DateTimeOffset.UtcNow >= updatedNextPhoneChangeAt.Value,
            nextPhoneChangeAt = updatedNextPhoneChangeAt
        });
    }


    // API and PostgreSQL connectivity diagnostic.
    [HttpGet("health")]
    public async Task<IActionResult> GetHealth()
    {
        try
        {
            var connected = await _db.Database.CanConnectAsync();
            return Ok(new { api = "online", database = connected ? "connected" : "unavailable" });
        }
        catch (Exception exception)
        {
            return StatusCode(503, new { api = "online", database = "unavailable", detail = exception.GetBaseException().Message });
        }
    }

    private static string HashSecurityAnswer(string answer) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(answer.Trim().ToLowerInvariant())));

    private static readonly string[] AllowedSecurityQuestions =
    {
        "Father's Name", "Mother's Name", "Primary School Name", "Secondary School Name", "Favourite Hobby"
    };

    [HttpGet("security-questions")]
    public async Task<IActionResult> GetSecurityQuestions([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == id);
        if (user is null) return NotFound("User account not found.");
        return Ok(new { questions = new[] {
            new { question = user.SecurityQuestion1, hasAnswer = !string.IsNullOrWhiteSpace(user.SecurityAnswerHash1) },
            new { question = user.SecurityQuestion2, hasAnswer = !string.IsNullOrWhiteSpace(user.SecurityAnswerHash2) },
            new { question = user.SecurityQuestion3, hasAnswer = !string.IsNullOrWhiteSpace(user.SecurityAnswerHash3) }
        }});
    }

    [HttpPut("security-questions")]
    public async Task<IActionResult> SaveSecurityQuestions([FromQuery] string userId, [FromBody] SaveSecurityQuestionsRequest request)
    {
        var id = RequireUser(userId);
        if (request.UserId != id) return BadRequest("The account does not match this request.");
        var questions = new[] { request.Question1, request.Question2, request.Question3 };
        var answers = new[] { request.Answer1, request.Answer2, request.Answer3 };
        if (questions.Any(q => !AllowedSecurityQuestions.Contains(q ?? ""))) return BadRequest("Please select three valid security questions.");
        if (questions.Distinct(StringComparer.Ordinal).Count() != 3) return BadRequest("Please choose three different security questions.");
        if (answers.Any(a => string.IsNullOrWhiteSpace(a) || a.Trim().Length > 100)) return BadRequest("All three security answers are required and must be 100 characters or fewer.");
        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == id);
        if (user is null) return NotFound("User account not found.");
        user.SecurityQuestion1 = request.Question1; user.SecurityAnswerHash1 = HashSecurityAnswer(request.Answer1!);
        user.SecurityQuestion2 = request.Question2; user.SecurityAnswerHash2 = HashSecurityAnswer(request.Answer2!);
        user.SecurityQuestion3 = request.Question3; user.SecurityAnswerHash3 = HashSecurityAnswer(request.Answer3!);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Your security questions have been saved." });
    }

    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromQuery] string userId, [FromBody] ChangePasswordRequest request)
    {
        var id = RequireUser(userId);
        if (request.UserId != id) return BadRequest("The account does not match this request.");
        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == id);
        if (user is null) return NotFound("User account not found.");
        if (request.CurrentPassword != user.Password) return BadRequest("Your current password is incorrect.");
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8 || request.NewPassword.Length > 20) return BadRequest("New password must be between 8 and 20 characters.");
        if (request.NewPassword != request.ConfirmPassword) return BadRequest("The new passwords do not match.");
        if (request.NewPassword == user.Password) return BadRequest("Please choose a password different from your current password.");
        user.Password = request.NewPassword;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Your password has been changed successfully." });
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.Categories.Where(x => x.UserId == id).OrderBy(x => x.CategoryName).ToListAsync());
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(Category input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || string.IsNullOrWhiteSpace(input.CategoryName))
            return BadRequest("User_ID and Category_Name are required.");
        if (input.CategoryName.Length > 30 || input.CategoryType is not ("Income" or "Expense"))
            return BadRequest("Invalid category name or type.");
        if (await _db.Categories.AnyAsync(x => x.UserId == input.UserId && x.CategoryName == input.CategoryName && x.CategoryType == input.CategoryType))
            return Conflict("This category already exists.");
        input.CategoryId = await NextIdAsync(_db.Categories, nameof(Category.CategoryId), "CAT", 4);
        input.Status = "Active";
        _db.Categories.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.PaymentMethods.Where(x => x.UserId == id).OrderBy(x => x.PaymentMethodName).ToListAsync());
    }

    [HttpPost("payment-methods")]
    public async Task<IActionResult> CreatePaymentMethod(PaymentMethod input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || string.IsNullOrWhiteSpace(input.PaymentMethodName))
            return BadRequest("User_ID and Payment_Method_Name are required.");
        if (input.PaymentMethodName.Length > 30) return BadRequest("Payment method name is too long.");
        if (await _db.PaymentMethods.AnyAsync(x => x.UserId == input.UserId && x.PaymentMethodName == input.PaymentMethodName))
            return Conflict("This payment method already exists.");
        input.PaymentMethodId = await NextIdAsync(_db.PaymentMethods, nameof(PaymentMethod.PaymentMethodId), "PMT", 4);
        input.Status = "Active";
        _db.PaymentMethods.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.Transactions.Where(x => x.UserId == id).OrderByDescending(x => x.TransactionDate).ThenByDescending(x => x.TransactionTime).ToListAsync());
    }

    [HttpPost("transactions")]
    public async Task<IActionResult> CreateTransaction(FinanceTransaction input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || input.Amount <= 0 || input.TransactionType is not ("Income" or "Expense"))
            return BadRequest("Please provide a valid user, amount and transaction type.");
        var category = await _db.Categories.SingleOrDefaultAsync(x => x.CategoryId == input.CategoryId && x.UserId == input.UserId && x.Status == "Active");
        var method = await _db.PaymentMethods.SingleOrDefaultAsync(x => x.PaymentMethodId == input.PaymentMethodId && x.UserId == input.UserId && x.Status == "Active");
        if (category is null || method is null) return BadRequest("Choose an active category and payment method belonging to your account.");
        if (category.CategoryType != input.TransactionType) return BadRequest("Transaction type must match the selected category type.");
        input.TransactionId = await NextIdAsync(_db.Transactions, nameof(FinanceTransaction.TransactionId), "TRN", 6);
        _db.Transactions.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("budgets")]
    public async Task<IActionResult> GetBudgets([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.Budgets.Where(x => x.UserId == id).OrderByDescending(x => x.StartDate).ToListAsync());
    }

    [HttpPost("budgets")]
    public async Task<IActionResult> CreateBudget(Budget input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || input.AllocatedAmount <= 0 || input.EndDate < input.StartDate)
            return BadRequest("Please check the budget amount and date range.");
        var category = await _db.Categories.SingleOrDefaultAsync(x => x.CategoryId == input.CategoryId && x.UserId == input.UserId && x.Status == "Active" && x.CategoryType == "Expense");
        if (category is null) return BadRequest("A budget must use one of your active expense categories.");
        if (input.Status == "Active" && await _db.Budgets.AnyAsync(x => x.UserId == input.UserId && x.CategoryId == input.CategoryId && x.Status == "Active" && x.StartDate <= input.EndDate && input.StartDate <= x.EndDate))
            return Conflict("An active budget for this category already overlaps the selected date range.");
        input.BudgetId = await NextIdAsync(_db.Budgets, nameof(Budget.BudgetId), "BDG", 4);
        _db.Budgets.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("savings-goals")]
    public async Task<IActionResult> GetSavingsGoals([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        var goals = await _db.SavingsGoals.Where(x => x.UserId == id).OrderBy(x => x.TargetDate).ToListAsync();
        var contributions = await _db.SavingsContributions.Where(x => x.UserId == id).ToListAsync();
        return Ok(goals.Select(g => new { g.GoalId, g.GoalName, g.TargetAmount, g.TargetDate, g.Description, SavedAmount = contributions.Where(c => c.GoalId == g.GoalId).Sum(c => c.Amount) }));
    }

    [HttpPost("savings-goals")]
    public async Task<IActionResult> CreateSavingsGoal(SavingsGoal input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || string.IsNullOrWhiteSpace(input.GoalName) || input.TargetAmount <= 0)
            return BadRequest("Goal name and a positive target amount are required.");
        input.GoalId = await NextIdAsync(_db.SavingsGoals, nameof(SavingsGoal.GoalId), "GOL", 4);
        _db.SavingsGoals.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("savings-goals/{goalId}/contributions")]
    public async Task<IActionResult> GetContributions(string goalId, [FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.SavingsContributions.Where(x => x.GoalId == goalId && x.UserId == id).OrderByDescending(x => x.ContributionDate).ToListAsync());
    }

    [HttpPost("savings-contributions")]
    public async Task<IActionResult> CreateContribution(SavingsContribution input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || input.Amount <= 0) return BadRequest("A positive contribution amount is required.");
        var goal = await _db.SavingsGoals.SingleOrDefaultAsync(x => x.GoalId == input.GoalId && x.UserId == input.UserId);
        if (goal is null) return NotFound("Savings goal not found.");
        var saved = await _db.SavingsContributions.Where(x => x.GoalId == input.GoalId && x.UserId == input.UserId).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        if (saved >= goal.TargetAmount) return Conflict("This goal is already completed and locked.");
        input.ContributionId = await NextIdAsync(_db.SavingsContributions, nameof(SavingsContribution.ContributionId), "CON", 4);
        _db.SavingsContributions.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("recurring-schedules")]
    public async Task<IActionResult> GetRecurringSchedules([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.RecurringSchedules.Where(x => x.UserId == id).OrderBy(x => x.NextDueDate).ToListAsync());
    }

    [HttpPost("recurring-schedules")]
    public async Task<IActionResult> CreateRecurringSchedule(RecurringSchedule input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || input.Amount <= 0 || input.ScheduleType is not ("Income" or "Expense"))
            return BadRequest("Please provide a valid recurring schedule.");
        var category = await _db.Categories.SingleOrDefaultAsync(x => x.CategoryId == input.CategoryId && x.UserId == input.UserId && x.Status == "Active");
        if (category is null || category.CategoryType != input.ScheduleType) return BadRequest("Choose an active category matching the schedule type.");
        input.ScheduleId = await NextIdAsync(_db.RecurringSchedules, nameof(RecurringSchedule.ScheduleId), "SCH", 4);
        input.Status = "Active";
        _db.RecurringSchedules.Add(input);
        var occurrence = new RecurringOccurrence
        {
            OccurrenceId = await NextIdAsync(_db.RecurringOccurrences, nameof(RecurringOccurrence.OccurrenceId), "OCC", 4),
            DueDate = input.NextDueDate,
            ScheduledAmount = input.Amount,
            Status = "Pending",
            UserId = input.UserId,
            ScheduleId = input.ScheduleId
        };
        _db.RecurringOccurrences.Add(occurrence);
        await _db.SaveChangesAsync();
        return Ok(new { Schedule = input, FirstOccurrence = occurrence });
    }

    [HttpGet("recurring-occurrences")]
    public async Task<IActionResult> GetOccurrences([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.RecurringOccurrences.Where(x => x.UserId == id).OrderBy(x => x.DueDate).ToListAsync());
    }

    [HttpPost("recurring-occurrences/{occurrenceId}/complete")]
    public async Task<IActionResult> CompleteOccurrence(string occurrenceId, [FromQuery] string userId, [FromBody] CompleteOccurrenceRequest request)
    {
        var id = RequireUser(userId);
        var occurrence = await _db.RecurringOccurrences.SingleOrDefaultAsync(x => x.OccurrenceId == occurrenceId && x.UserId == id);
        if (occurrence is null) return NotFound("Occurrence not found.");
        if (occurrence.Status != "Pending" && occurrence.Status != "Overdue") return Conflict("This occurrence has already been processed.");
        var schedule = await _db.RecurringSchedules.SingleOrDefaultAsync(x => x.ScheduleId == occurrence.ScheduleId && x.UserId == id);
        if (schedule is null) return NotFound("Recurring schedule not found.");
        var method = await _db.PaymentMethods.SingleOrDefaultAsync(x => x.PaymentMethodId == request.PaymentMethodId && x.UserId == id && x.Status == "Active");
        if (method is null) return BadRequest("Choose an active payment method.");
        var transaction = new FinanceTransaction
        {
            TransactionId = await NextIdAsync(_db.Transactions, nameof(FinanceTransaction.TransactionId), "TRN", 6),
            Amount = occurrence.ScheduledAmount,
            TransactionDate = occurrence.DueDate,
            TransactionTime = TimeOnly.FromDateTime(DateTime.Now),
            TransactionType = schedule.ScheduleType,
            Description = request.Description ?? schedule.ScheduleTitle,
            OccurrenceId = occurrence.OccurrenceId,
            UserId = id,
            CategoryId = schedule.CategoryId,
            PaymentMethodId = method.PaymentMethodId
        };
        occurrence.Status = "Completed";
        _db.Transactions.Add(transaction);
        schedule.NextDueDate = schedule.Frequency switch
        {
            "Daily" => occurrence.DueDate.AddDays(1),
            "Weekly" => occurrence.DueDate.AddDays(7),
            "Monthly" => occurrence.DueDate.AddMonths(1),
            "Yearly" => occurrence.DueDate.AddYears(1),
            _ => occurrence.DueDate.AddMonths(1)
        };
        var next = new RecurringOccurrence
        {
            OccurrenceId = await NextIdAsync(_db.RecurringOccurrences, nameof(RecurringOccurrence.OccurrenceId), "OCC", 4),
            DueDate = schedule.NextDueDate,
            ScheduledAmount = schedule.Amount,
            Status = "Pending",
            UserId = id,
            ScheduleId = schedule.ScheduleId
        };
        _db.RecurringOccurrences.Add(next);
        await _db.SaveChangesAsync();
        return Ok(new { Transaction = transaction, NextOccurrence = next });
    }

    [HttpGet("debts")]
    public async Task<IActionResult> GetDebts([FromQuery] string userId)
    {
        var id = RequireUser(userId);
        var debts = await _db.DebtRecords.Where(x => x.UserId == id).OrderByDescending(x => x.DebtDate).ToListAsync();
        var repayments = await _db.DebtRepayments.Where(x => x.UserId == id).ToListAsync();
        return Ok(debts.Select(d => new { Debt = d, RepaidAmount = repayments.Where(r => r.DebtId == d.DebtId).Sum(r => r.Amount), OutstandingAmount = Math.Max(0, d.PrincipalAmount - repayments.Where(r => r.DebtId == d.DebtId).Sum(r => r.Amount)) }));
    }

    [HttpPost("debts")]
    public async Task<IActionResult> CreateDebt(DebtRecord input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || input.PrincipalAmount <= 0 || input.DebtType is not ("Borrowed" or "Lent") || string.IsNullOrWhiteSpace(input.PersonName))
            return BadRequest("Please provide a valid Borrowed or Lent record.");
        input.DebtId = await NextIdAsync(_db.DebtRecords, nameof(DebtRecord.DebtId), "DBT", 4);
        input.Status = "Active";
        _db.DebtRecords.Add(input);
        await _db.SaveChangesAsync();
        return Ok(input);
    }

    [HttpGet("debts/{debtId}/repayments")]
    public async Task<IActionResult> GetRepayments(string debtId, [FromQuery] string userId)
    {
        var id = RequireUser(userId);
        return Ok(await _db.DebtRepayments.Where(x => x.DebtId == debtId && x.UserId == id).OrderByDescending(x => x.RepaymentDate).ToListAsync());
    }

    [HttpPost("debt-repayments")]
    public async Task<IActionResult> CreateRepayment(DebtRepayment input)
    {
        if (string.IsNullOrWhiteSpace(input.UserId) || input.Amount <= 0) return BadRequest("A positive repayment amount is required.");
        var debt = await _db.DebtRecords.SingleOrDefaultAsync(x => x.DebtId == input.DebtId && x.UserId == input.UserId);
        if (debt is null) return NotFound("Borrow & Lend record not found.");
        var total = await _db.DebtRepayments.Where(x => x.DebtId == input.DebtId && x.UserId == input.UserId).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        if (total >= debt.PrincipalAmount) return Conflict("This record is already settled.");
        if (input.Amount > debt.PrincipalAmount - total) return BadRequest("Repayment cannot exceed the outstanding amount.");
        input.RepaymentId = await NextIdAsync(_db.DebtRepayments, nameof(DebtRepayment.RepaymentId), "RPT", 4);
        _db.DebtRepayments.Add(input);
        if (total + input.Amount >= debt.PrincipalAmount) debt.Status = "Settled";
        await _db.SaveChangesAsync();
        return Ok(input);
    }
}

public sealed class CompleteOccurrenceRequest
{
    public string PaymentMethodId { get; set; } = null!;
    public string? Description { get; set; }
}

public sealed class UpdateProfileRequest
{
    public string UserId { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
}

public sealed class ChangePasswordRequest
{
    public string UserId { get; set; } = null!;
    public string CurrentPassword { get; set; } = null!;
    public string NewPassword { get; set; } = null!;
    public string ConfirmPassword { get; set; } = null!;
}
public sealed class SaveSecurityQuestionsRequest
{
    public string UserId { get; set; } = null!;
    public string? Question1 { get; set; }
    public string? Answer1 { get; set; }
    public string? Question2 { get; set; }
    public string? Answer2 { get; set; }
    public string? Question3 { get; set; }
    public string? Answer3 { get; set; }
}
