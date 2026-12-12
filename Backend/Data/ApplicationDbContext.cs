using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<FinanceTransaction> Transactions => Set<FinanceTransaction>();
    public DbSet<Budget> Budgets => Set<Budget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("User", table => table.HasCheckConstraint("CHK_User_Gender", "\"Gender\" IS NULL OR \"Gender\" IN ('Male', 'Female')"));
            e.HasKey(x => x.UserId).HasName("User_pkey");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10);
            e.Property(x => x.Email).HasColumnName("Email").HasMaxLength(30).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("Password_Hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.FirstName).HasColumnName("First_Name").HasMaxLength(30);
            e.Property(x => x.LastName).HasColumnName("Last_Name").HasMaxLength(30);
            e.Property(x => x.Gender).HasColumnName("Gender").HasMaxLength(10);
            e.Property(x => x.DateOfBirth).HasColumnName("Date_Of_Birth");
            e.Property(x => x.FailedLoginAttempts).HasColumnName("Failed_Login_Attempts").HasDefaultValue(0);
            e.Property(x => x.LockoutUntil).HasColumnName("Lockout_Until").HasColumnType("timestamp without time zone");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_User_Email");
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Category");
            e.HasKey(x => x.CategoryId).HasName("Category_pkey");
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10);
            e.Property(x => x.CategoryName).HasColumnName("Category_Name").HasMaxLength(30).IsRequired();
            e.Property(x => x.CategoryType).HasColumnName("Category_Type").HasMaxLength(10).IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10).IsRequired();
            e.HasAlternateKey(x => new { x.UserId, x.CategoryId }).HasName("UQ_Category_User_ID");
            e.HasIndex(x => new { x.UserId, x.CategoryName, x.CategoryType }).IsUnique().HasDatabaseName("UQ_Category_User_Name_Type");
            e.HasIndex(x => new { x.UserId, x.Status }).HasDatabaseName("IX_Category_User_Status");
            e.HasOne<User>().WithMany(x => x.Categories).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentMethod>(e =>
        {
            e.ToTable("Payment_Method");
            e.HasKey(x => x.PaymentMethodId).HasName("Payment_Method_pkey");
            e.Property(x => x.PaymentMethodId).HasColumnName("Payment_Method_ID").HasMaxLength(10);
            e.Property(x => x.PaymentMethodName).HasColumnName("Payment_Method_Name").HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10).IsRequired();
            e.HasAlternateKey(x => new { x.UserId, x.PaymentMethodId }).HasName("UQ_Payment_Method_User_ID");
            e.HasIndex(x => new { x.UserId, x.PaymentMethodName }).IsUnique().HasDatabaseName("UQ_Payment_Method_User_Name");
            e.HasIndex(x => new { x.UserId, x.Status }).HasDatabaseName("IX_Payment_Method_User_Status");
            e.HasOne<User>().WithMany(x => x.PaymentMethods).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FinanceTransaction>(e =>
        {
            e.ToTable("Transaction");
            e.HasKey(x => x.TransactionId).HasName("Transaction_pkey");
            e.Property(x => x.TransactionId).HasColumnName("Transaction_ID").HasMaxLength(10);
            e.Property(x => x.Amount).HasColumnName("Amount").HasPrecision(10, 2).IsRequired();
            e.Property(x => x.TransactionDateTime).HasColumnName("Transaction_Date_Time").HasColumnType("timestamp without time zone").IsRequired();
            e.Property(x => x.Description).HasColumnName("Description").HasMaxLength(30);
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10).IsRequired();
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10).IsRequired();
            e.Property(x => x.PaymentMethodId).HasColumnName("Payment_Method_ID").HasMaxLength(10).IsRequired(false);
            e.HasIndex(x => new { x.UserId, x.TransactionDateTime }).HasDatabaseName("IX_Transaction_User_Date");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Category>().WithMany()
                .HasForeignKey(x => new { x.UserId, x.CategoryId })
                .HasPrincipalKey(x => new { x.UserId, x.CategoryId })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PaymentMethod>().WithMany()
                .HasForeignKey(x => new { x.UserId, x.PaymentMethodId })
                .HasPrincipalKey(x => new { x.UserId, x.PaymentMethodId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.ToTable("Budget");
            e.HasKey(x => x.BudgetId).HasName("Budget_pkey");
            e.Property(x => x.BudgetId).HasColumnName("Budget_ID").HasMaxLength(10);
            e.Property(x => x.AllocatedAmount).HasColumnName("Allocated_Amount").HasPrecision(10, 2).IsRequired();
            e.Property(x => x.PeriodType).HasColumnName("Period_Type").HasMaxLength(10).IsRequired();
            e.Property(x => x.StartDate).HasColumnName("Start_Date").IsRequired();
            e.Property(x => x.EndDate).HasColumnName("End_Date").IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(10).HasDefaultValue("Active");
            e.Property(x => x.UserId).HasColumnName("User_ID").HasMaxLength(10).IsRequired();
            e.Property(x => x.CategoryId).HasColumnName("Category_ID").HasMaxLength(10).IsRequired();
            e.HasIndex(x => new { x.UserId, x.StartDate, x.EndDate }).HasDatabaseName("IX_Budget_User_Dates");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Category>().WithMany()
                .HasForeignKey(x => new { x.UserId, x.CategoryId })
                .HasPrincipalKey(x => new { x.UserId, x.CategoryId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
