using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public class CustomerService(QtkdDbContext db) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken ct = default)
        => await db.Customers.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Status))
            .ToListAsync(ct);
}
