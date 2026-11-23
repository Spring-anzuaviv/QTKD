using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractsController(IContractService service) : ControllerBase
{
    [HttpGet("{id:int}")]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var contract = await service.GetByIdAsync(id, ct);
        return contract is null
            ? NotFound(new ProblemDetails
            {
                Title = "Contract not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Contract with id {id} does not exist."
            })
            : Ok(contract);
    }
}
