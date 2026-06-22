using FIFA.Api.Data.Configurations;
using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FIFA.Api.Data;

public class FifaDbContext : DbContext
{
    public FifaDbContext(DbContextOptions<FifaDbContext> options) : base(options) { }

    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MatchVote> MatchVotes => Set<MatchVote>();
    public DbSet<CategoryVote> CategoryVotes => Set<CategoryVote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new TeamConfiguration());
        modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
        modelBuilder.ApplyConfiguration(new MatchConfiguration());
        modelBuilder.ApplyConfiguration(new CategoryConfiguration());
        modelBuilder.ApplyConfiguration(new MatchVoteConfiguration());
        modelBuilder.ApplyConfiguration(new CategoryVoteConfiguration());
    }
}
