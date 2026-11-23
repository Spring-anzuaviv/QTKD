using QTKD.Api.Entities;

namespace QTKD.Api.DTOs;

public record CustomerResponse(int Id, string Name, CustomerStatus Status);

public record ContractResponse(
    int Id,
    string ContractNo,
    int CustomerId,
    string? CustomerName,
    DateOnly StartDate,
    DateOnly EndDate,
    ContractStatus Status);
