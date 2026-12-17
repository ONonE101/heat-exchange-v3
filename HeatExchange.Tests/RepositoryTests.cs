using HeatExchange.Web.Data;
using HeatExchange.Web.Models;
using HeatExchange.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HeatExchange.Tests;

public sealed class RepositoryTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"heat-{Guid.NewGuid():N}.db");
    private readonly HeatExchangeCalculator calculator = new();
    private HeatDb Open() => new(new DbContextOptionsBuilder<HeatDb>()
        .UseSqlite($"Data Source={path};Pooling=False;Foreign Keys=True").Options);

    public RepositoryTests()
    {
        using var db = Open();
        db.Database.EnsureCreated();
        db.Users.AddRange(new IdentityUser("A") { Id = "A" }, new IdentityUser("B") { Id = "B" });
        db.SaveChanges();
    }

    private async Task<SavedCalculation> Save(string name = "Вариант 3")
    {
        await using var db = Open();
        var input = new HeatExchangeInput();
        return await new CalculationRepository(db, "A").SaveAsync(name, input, calculator.Calculate(input));
    }

    [Fact]
    public async Task ReopenWithAllTemperatures()
    {
        var item = await Save();
        await using var db = Open();
        var restored = await new CalculationRepository(db, "A").GetAsync(item.Id);
        Assert.NotNull(restored);
        Assert.Equal(item.Result.Points, restored.Result.Points);
        Assert.Equal(51, restored.Result.Points.Count);
        Assert.Equal(item.Input.Height, restored.Input.Height);
        Assert.Equal(item.Result.MaterialOutlet, restored.Result.MaterialOutlet);
    }

    [Fact]
    public async Task OtherOwnerCannotReadOrDelete()
    {
        var item = await Save();
        await using var db = Open();
        var other = new CalculationRepository(db, "B");
        Assert.Empty(await other.ListAsync());
        Assert.Null(await other.GetAsync(item.Id));
        Assert.False(await other.DeleteAsync(item.Id));
        Assert.NotNull(await new CalculationRepository(db, "A").GetAsync(item.Id));
    }

    [Fact]
    public async Task ParallelSaves()
    {
        await Task.WhenAll(Enumerable.Range(1,10).Select(i => Task.Run(() => Save($"Тест {i}"))));
        await using var db = Open();
        Assert.Equal(10, (await new CalculationRepository(db, "A").ListAsync()).Count);
        Assert.Equal(510, await db.Set<PointRow>().CountAsync());
    }

    [Fact]
    public async Task DeleteCascadesOnlyToOwnPoints()
    {
        var a = await Save();
        var b = await Save();
        await using var db = Open();
        var repo = new CalculationRepository(db, "A");
        Assert.True(await repo.DeleteAsync(a.Id));
        Assert.Null(await repo.GetAsync(a.Id));
        Assert.NotNull(await repo.GetAsync(b.Id));
        Assert.Equal(51, await db.Set<PointRow>().CountAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("012345678901234567890123456789012345678901234567890123456789012345678901234567890")]
    public async Task InvalidNameRejected(string name) =>
        await Assert.ThrowsAsync<ArgumentException>(() => Save(name));

    public void Dispose() => File.Delete(path);
}
