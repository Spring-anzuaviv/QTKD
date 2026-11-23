using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public class ContractService(QtkdDbContext db) : IContractService
{
    public Task<ContractResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        => db.Contracts.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ContractResponse(
                c.Id, c.ContractNo, c.CustomerId, c.Customer!.Name,
                c.StartDate, c.EndDate, c.Status))
            .FirstOrDefaultAsync(ct);
}
