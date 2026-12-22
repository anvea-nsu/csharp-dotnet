using Microsoft.EntityFrameworkCore;

namespace SkipMaster.Persistence;

internal class SemesterDatabase : DbContext
{
    public SemesterDatabase(DbContextOptions<SemesterDatabase> options) : base(options)
    {
    }

    public DbSet<SemesterRow> Semesters { get; set; }
    public DbSet<RuleRow> Rules { get; set; }
    public DbSet<DayRow> Days { get; set; }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<RuleRow>().HasKey(rule => new { rule.SemesterId, rule.Subject });
        model.Entity<DayRow>().HasKey(day => new { day.SemesterId, day.Number });
        model.Entity<RuleRow>().HasOne<SemesterRow>().WithMany().HasForeignKey(rule => rule.SemesterId);
        model.Entity<DayRow>().HasOne<SemesterRow>().WithMany().HasForeignKey(day => day.SemesterId);
        model.Entity<SemesterRow>().Property(row => row.Strategy).IsRequired();
        model.Entity<RuleRow>().Property(rule => rule.Kind).IsRequired();
        model.Entity<DayRow>().Property(day => day.Attended).IsRequired();
        model.Entity<DayRow>().Property(day => day.Asked).IsRequired();
        model.Entity<DayRow>().ToTable("Days", table => table.HasCheckConstraint(
            "day_has_six_subjects", "cardinality(\"Attended\") = 6 AND cardinality(\"Asked\") = 6"));
        model.Entity<SemesterRow>().Property(row => row.DaysCompleted).IsConcurrencyToken();
    }
}

internal class SemesterRow
{
    public Guid Id { get; set; }
    public long Seed { get; set; }
    public string Strategy { get; set; }
    public int DayLimit { get; set; }
    public int DaysCompleted { get; set; }
    public int Pleasure { get; set; }
    public bool Expelled { get; set; }
}

internal class DayRow
{
    public Guid SemesterId { get; set; }
    public int Number { get; set; }
    public bool[] Attended { get; set; }
    public bool[] Asked { get; set; }
    public int Pleasure { get; set; }
    public bool Expelled { get; set; }
}
