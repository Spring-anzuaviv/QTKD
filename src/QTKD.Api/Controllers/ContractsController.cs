using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractsController(IContractService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ContractResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var contract = await service.GetByIdAsync(id, ct);
        return contract is null
            ? this.NotFoundProblem("Contract not found", $"Contract with id {id} does not exist.", "CONTRACT_NOT_FOUND")
            : Ok(contract);
    }

    /// <summary>Tạo hợp đồng ở trạng thái Draft. Cần header X-User-Id (người tạo).</summary>
    [HttpPost]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        CreateContractRequest request,
        [FromHeader(Name = "X-User-Id"), MaxLength(100)] string? userId,
        CancellationToken ct)
        => this.ToResult(await service.CreateAsync(userId, request, ct),
            c => CreatedAtAction(nameof(GetById), new { id = c.Id }, c));

    /// <summary>Cập nhật hợp đồng. CTR-01: chỉ khi Draft hoặc RevisionRequested, ngược lại 409.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateContractRequest request, CancellationToken ct)
        => this.ToResult(await service.UpdateAsync(id, request, ct), Ok);

    /// <summary>
    /// US03: gửi hợp đồng trình duyệt (Draft -> PendingApproval).
    /// Header bắt buộc: X-User-Id (người gửi), Idempotency-Key (chống gửi lặp).
    /// </summary>
    [HttpPost("{id:int}/submit")]
    [ProducesResponseType<SubmitContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(
        int id,
        SubmitContractRequest request,
        [FromHeader(Name = "X-User-Id"), MaxLength(100)] string? userId,
        [FromHeader(Name = "Idempotency-Key"), MaxLength(100)] string? idempotencyKey,
        CancellationToken ct)
        => this.ToResult(await service.SubmitAsync(id, userId, idempotencyKey, request, ct), Ok);
}
