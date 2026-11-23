using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken ct = default);
}

public interface IContractService
{
    Task<ContractResponse?> GetByIdAsync(int id, CancellationToken ct = default);
}
