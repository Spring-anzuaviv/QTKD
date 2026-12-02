using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken ct = default);
    Task<CustomerResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Result<CustomerResponse>> CreateAsync(CreateCustomerRequest request, CancellationToken ct = default);
    Task<Result<CustomerResponse>> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken ct = default);
}

public interface IContractService
{
    Task<IReadOnlyList<ContractResponse>> GetAllAsync(CancellationToken ct = default);
    Task<ContractResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Result<ContractResponse>> CreateAsync(string? userId, CreateContractRequest request, CancellationToken ct = default);
    Task<Result<ContractResponse>> UpdateAsync(int id, UpdateContractRequest request, CancellationToken ct = default);
    Task<Result<SubmitContractResponse>> SubmitAsync(int id, string? userId, string? idempotencyKey, SubmitContractRequest request, CancellationToken ct = default);
}

public interface IPricingService
{
    Task<IReadOnlyList<PriceListResponse>> GetPriceListsAsync(CancellationToken ct = default);
    Task<PriceListDetailResponse?> GetPriceListAsync(int id, CancellationToken ct = default);
    Task<Result<PriceListResponse>> CreatePriceListAsync(CreatePriceListRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PriceItemResponse>>> GetItemsAsync(int priceListId, CancellationToken ct = default);
    Task<Result<PriceItemResponse>> AddItemAsync(int priceListId, CreatePriceItemRequest request, CancellationToken ct = default);
}
