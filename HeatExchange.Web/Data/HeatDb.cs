using HeatExchange.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace HeatExchange.Web.Data;

public sealed class HeatDb(DbContextOptions<HeatDb> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<CalculationRow> Calculations => Set<CalculationRow>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        var c = builder.Entity<CalculationRow>();
        c.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        c.HasIndex(x => new { x.OwnerId, x.CreatedUtc });
        c.ComplexProperty(x => x.Input);
        var p = builder.Entity<PointRow>();
        p.ToTable("TemperaturePoints");
        p.HasKey(x => new { x.CalculationId, x.Position });
        c.HasMany(x => x.Points).WithOne().HasForeignKey(x => x.CalculationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CalculationRow
{
    public Guid Id { get; set; }
    public required string OwnerId { get; set; }
    public required string Name { get; set; }
    public DateTime CreatedUtc { get; set; }
    public int ModelVersion { get; set; }
    public required HeatExchangeInput Input { get; set; }
    public required string Summary { get; set; }
    public List<PointRow> Points { get; set; } = [];

    public static CalculationRow From(SavedCalculation item, string owner) => new()
    {
        Id = item.Id, OwnerId = owner, Name = item.Name, CreatedUtc = item.CreatedUtc.UtcDateTime,
        ModelVersion = item.ModelVersion, Input = item.Input,
        Summary = JsonSerializer.Serialize(item.Result with { Points = [] }),
        Points = item.Result.Points.Select((p, index) => new PointRow
        {
            Position = index, Height = p.Height, Material = p.Material, Gas = p.Gas
        }).ToList()
    };

    public SavedCalculation Read()
    {
        var summary = JsonSerializer.Deserialize<HeatExchangeResult>(Summary)
            ?? throw new InvalidDataException("Нет результатов расчёта.");
        var result = summary with { Points = Points.OrderBy(p => p.Position)
            .Select(p => new TemperaturePoint(p.Height, p.Material, p.Gas)).ToList() };
        return new(Id, Name, DateTime.SpecifyKind(CreatedUtc, DateTimeKind.Utc), Input, result, ModelVersion);
    }
}

public sealed class PointRow
{
    public Guid CalculationId { get; set; }
    public int Position { get; set; }
    public double Height { get; set; }
    public double Material { get; set; }
    public double Gas { get; set; }
}
