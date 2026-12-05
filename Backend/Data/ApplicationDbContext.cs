using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<FinanceTransaction> Transactions => Set<FinanceTransaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<SavingsContribution> SavingsContributions => Set<SavingsContribution>();
    public DbSet<RecurringSchedule> RecurringSchedules => Set<RecurringSchedule>();
    public DbSet<RecurringOccurrence> RecurringOccurrences => Set<RecurringOccurrence>();
    public DbSet<DebtRecord> DebtRecords => Set<DebtRecord>();
    public DbSet<DebtRepayment> DebtRepayments => Set<DebtRepayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("User");
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.Email).HasColumnName("Email").HasMaxLength(254).IsRequired();
            e.Property(x => x.Password).HasColumnName("Password").HasMaxLength(20).IsRequired();
            e.Property(x => x.FirstName).HasColumnName("First_Name").HasMaxLength(30).IsRequired();
            e.Property(x => x.LastName).HasColumnName("Last_Name").HasMaxLength(30).IsRequired();
            e.Property(x => x.Gender).HasColumnName("Gender").HasMaxLength(10);
            e.Property(x => x.DateOfBirth).HasColumnName("Date_Of_Birth");
            e.Property(x => x.PhoneNumber).HasColumnName("Phone_Number").HasMaxLength(20);
            e.Property(x => x.Address).HasColumnName("Address").HasMaxLength(255);
            e.Property(x => x.PhoneUpdatedAt).HasColumnName("Phone_Updated_At").HasColumnType("timestamp with time zone");
            e.Property(x => x.SecurityQuestion1).HasColumnName("Security_Question_1").HasMaxLength(40);
            e.Property(x => x.SecurityAnswerHash1).HasColumnName("Security_Answer_Hash_1").HasMaxLength(64);
            e.Property(x => x.SecurityQuestion2).HasColumnName("Security_Question_2").HasMaxLength(40);
            e.Property(x => x.SecurityAnswerHash2).HasColumnName("Security_Answer_Hash_2").HasMaxLength(64);
            e.Property(x => x.SecurityQuestion3).HasColumnName("Security_Question_3").HasMaxLength(40);
            e.Property(x => x.SecurityAnswerHash3).HasColumnName("Security_Answer_Hash_3").HasMaxLength(64);
            e.Property(x => x.FailedLoginAttempts).HasColumnName("Failed_Login_Attempts").HasDefaultValue(0);
            e.Property(x => x.LockoutUntilDate).HasColumnName("Lockout_Until_Date");
            e.Property(x => x.LockoutUntilTime).HasColumnName("Lockout_Until_Time");
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Category"); e.HasKey(x => x.CategoryId);
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10);
            e.Property(x => x.CategoryName).HasColumnName("Category_Name").HasMaxLength(30).IsRequired();
            e.Property(x => x.CategoryType).HasColumnName("Category_Type").HasMaxLength(10).IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10).IsRequired();
            e.HasIndex(x => new { x.UserId, x.CategoryName, x.CategoryType }).IsUnique();
            e.HasOne<User>().WithMany(x => x.Categories).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PaymentMethod>(e =>
        {
            e.ToTable("Payment_Method"); e.HasKey(x => x.PaymentMethodId);
            e.Property(x => x.PaymentMethodId).HasColumnName("Payment_Method_ID").HasMaxLength(10);
            e.Property(x => x.PaymentMethodName).HasColumnName("Payment_Method_Name").HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10).IsRequired();
            e.HasIndex(x => new { x.UserId, x.PaymentMethodName }).IsUnique();
            e.HasOne<User>().WithMany(x => x.PaymentMethods).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        ConfigureId<FinanceTransaction>(modelBuilder, "Transaction", nameof(FinanceTransaction.TransactionId), "Transaction_ID");
        modelBuilder.Entity<FinanceTransaction>(e =>
        {
            e.Property(x => x.Amount).HasColumnName("Amount").HasPrecision(10, 2);
            e.Property(x => x.TransactionDate).HasColumnName("Transaction_Date");
            e.Property(x => x.TransactionTime).HasColumnName("Transaction_Time");
            e.Property(x => x.TransactionType).HasColumnName("Transaction_Type").HasMaxLength(10);
            e.Property(x => x.Description).HasColumnName("Description").HasMaxLength(255);
            e.Property(x => x.OccurrenceId).HasColumnName("Occurrence_ID").HasMaxLength(10);
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10);
            e.Property(x => x.PaymentMethodId).HasColumnName("Payment_Method_ID").HasMaxLength(10);
            e.HasIndex(x => new { x.UserId, x.TransactionDate });
            e.HasOne<RecurringOccurrence>().WithMany().HasForeignKey(x => x.OccurrenceId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PaymentMethod>().WithMany().HasForeignKey(x => x.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.ToTable("Budget"); e.HasKey(x => x.BudgetId);
            e.Property(x => x.BudgetId).HasColumnName("Budget_ID").HasMaxLength(10);
            e.Property(x => x.AllocatedAmount).HasColumnName("Allocated_Amount").HasPrecision(10, 2);
            e.Property(x => x.PeriodType).HasColumnName("Period_Type").HasMaxLength(10);
            e.Property(x => x.StartDate).HasColumnName("Start_Date");
            e.Property(x => x.EndDate).HasColumnName("End_Date");
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SavingsGoal>(e =>
        {
            e.ToTable("Savings_Goal"); e.HasKey(x => x.GoalId);
            e.Property(x => x.GoalId).HasColumnName("Goal_ID").HasMaxLength(10);
            e.Property(x => x.TargetAmount).HasColumnName("Target_Amount").HasPrecision(10, 2);
            e.Property(x => x.TargetDate).HasColumnName("Target_Date");
            e.Property(x => x.Description).HasColumnName("Description").HasMaxLength(255);
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.GoalName).HasColumnName("Goal_Name").HasMaxLength(50);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SavingsContribution>(e =>
        {
            e.ToTable("Savings_Contribution"); e.HasKey(x => x.ContributionId);
            e.Property(x => x.ContributionId).HasColumnName("Contribution_ID").HasMaxLength(10);
            e.Property(x => x.Amount).HasColumnName("Amount").HasPrecision(10, 2);
            e.Property(x => x.ContributionDate).HasColumnName("Contribution_Date");
            e.Property(x => x.Description).HasColumnName("Description").HasMaxLength(255);
            e.Property(x => x.GoalId).HasColumnName("Goal_ID").HasMaxLength(10);
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.HasOne<SavingsGoal>().WithMany().HasForeignKey(x => x.GoalId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RecurringSchedule>(e =>
        {
            e.ToTable("Recurring_Schedule"); e.HasKey(x => x.ScheduleId);
            e.Property(x => x.ScheduleId).HasColumnName("Schedule_ID").HasMaxLength(10);
            e.Property(x => x.ScheduleTitle).HasColumnName("Schedule_Title").HasMaxLength(50);
            e.Property(x => x.ScheduleType).HasColumnName("Schedule_Type").HasMaxLength(10);
            e.Property(x => x.Amount).HasColumnName("Amount").HasPrecision(10, 2);
            e.Property(x => x.Frequency).HasColumnName("Frequency").HasMaxLength(15);
            e.Property(x => x.NextDueDate).HasColumnName("Next_Due_Date");
            e.Property(x => x.DescriptionSchedule).HasColumnName("Description_Schedule").HasMaxLength(255);
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RecurringOccurrence>(e =>
        {
            e.ToTable("Recurring_Occurrence"); e.HasKey(x => x.OccurrenceId);
            e.Property(x => x.OccurrenceId).HasColumnName("Occurrence_ID").HasMaxLength(10);
            e.Property(x => x.DueDate).HasColumnName("Due_Date");
            e.Property(x => x.ScheduledAmount).HasColumnName("Scheduled_Amount").HasPrecision(10, 2);
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Pending");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.ScheduleId).HasColumnName("Schedule_ID").HasMaxLength(10);
            e.HasIndex(x => new { x.ScheduleId, x.DueDate }).IsUnique();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RecurringSchedule>().WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DebtRecord>(e =>
        {
            e.ToTable("Debt_Record"); e.HasKey(x => x.DebtId);
            e.Property(x => x.DebtId).HasColumnName("Debt_ID").HasMaxLength(10);
            e.Property(x => x.DebtType).HasColumnName("Debt_Type").HasMaxLength(10);
            e.Property(x => x.PersonName).HasColumnName("Person_Name").HasMaxLength(50);
            e.Property(x => x.PrincipalAmount).HasColumnName("Principal_Amount").HasPrecision(10, 2);
            e.Property(x => x.DebtDate).HasColumnName("Debt_Date");
            e.Property(x => x.DueDate).HasColumnName("Due_Date");
            e.Property(x => x.RepaymentDurationMonths).HasColumnName("Repayment_Duration_Months");
            e.Property(x => x.Description).HasColumnName("Description").HasMaxLength(255);
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DebtRepayment>(e =>
        {
            e.ToTable("Debt_Repayment"); e.HasKey(x => x.RepaymentId);
            e.Property(x => x.RepaymentId).HasColumnName("Repayment_ID").HasMaxLength(10);
            e.Property(x => x.Amount).HasColumnName("Amount").HasPrecision(10, 2);
            e.Property(x => x.RepaymentDate).HasColumnName("Repayment_Date");
            e.Property(x => x.Description).HasColumnName("Description").HasMaxLength(255);
            e.Property(x => x.DebtId).HasColumnName("Debt_ID").HasMaxLength(10);
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.HasOne<DebtRecord>().WithMany().HasForeignKey(x => x.DebtId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureId<TEntity>(ModelBuilder modelBuilder, string table, string keyProperty, string column) where TEntity : class
    {
        var entity = modelBuilder.Entity<TEntity>();
        entity.ToTable(table);
        entity.HasKey(keyProperty);
        entity.Property<string>(keyProperty).HasColumnName(column).HasMaxLength(10);
    }
}
