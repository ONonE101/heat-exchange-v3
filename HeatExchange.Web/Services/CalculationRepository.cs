using HeatExchange.Web.Data;
using HeatExchange.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HeatExchange.Web.Services;

public sealed class CalculationRepository(HeatDb db, string ownerId)
{
    private IQueryable<CalculationRow> Mine =>
        db.Calculations.AsNoTracking().Where(x => x.OwnerId == ownerId);

    public async Task<SavedCalculation> SaveAsync(string name, HeatExchangeInput input, HeatExchangeResult result, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80)
            throw new ArgumentException("Название должно содержать от 1 до 80 символов.", nameof(name));
        var item = new SavedCalculation(Guid.NewGuid(), name.Trim(), DateTimeOffset.UtcNow, input, result);
        db.Calculations.Add(CalculationRow.From(item, ownerId));
        await db.SaveChangesAsync(ct);
        return item;
    }

    public async Task<SavedCalculation?> GetAsync(Guid id, CancellationToken ct = default) =>
        (await Mine.Include(x => x.Points).SingleOrDefaultAsync(x => x.Id == id, ct))?.Read();

    public async Task<IReadOnlyList<SavedCalculation>> ListAsync(CancellationToken ct = default)
    {
        // The list needs the outlet temperatures but not every point on the charts.
        var rows = await Mine.OrderByDescending(x => x.CreatedUtc).ToListAsync(ct);
        return rows.Select(x => x.Read()).ToList();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        await Mine.Where(x => x.Id == id).ExecuteDeleteAsync(ct) == 1;
}
