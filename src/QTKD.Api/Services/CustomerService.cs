using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.DTOs;
using QTKD.Api.Entities;

namespace QTKD.Api.Services;

public class CustomerService(QtkdDbContext db) : ICustomerService
{
    private static CustomerResponse ToResponse(Customer c) => new(c.Id, c.Name, c.Phone, c.Email, c.Status);

    public async Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken ct = default)
        => await db.Customers.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Phone, c.Email, c.Status))
            .ToListAsync(ct);

    public Task<CustomerResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        => db.Customers.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Phone, c.Email, c.Status))
            .FirstOrDefaultAsync(ct);

    public async Task<Result<CustomerResponse>> CreateAsync(CreateCustomerRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<CustomerResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.",
                new Dictionary<string, string[]> { ["name"] = ["Tên khách hàng là bắt buộc."] });

        var customer = new Customer
        {
            Name = request.Name.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Status = CustomerStatus.Active
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return Result<CustomerResponse>.Ok(ToResponse(customer));
    }

    public async Task<Result<CustomerResponse>> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken ct = default)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (customer is null)
            return Result<CustomerResponse>.Fail(ErrorKind.NotFound, "CUSTOMER_NOT_FOUND", $"Customer with id {id} does not exist.");
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<CustomerResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.",
                new Dictionary<string, string[]> { ["name"] = ["Tên khách hàng là bắt buộc."] });

        customer.Name = request.Name.Trim();
        customer.Phone = request.Phone?.Trim();
        customer.Email = request.Email?.Trim();
        await db.SaveChangesAsync(ct);
        return Result<CustomerResponse>.Ok(ToResponse(customer));
    }
}
