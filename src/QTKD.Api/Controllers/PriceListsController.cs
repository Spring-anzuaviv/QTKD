using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/price-lists")]
public class PriceListsController(IPricingService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PriceListResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await service.GetPriceListsAsync(ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<PriceListDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var list = await service.GetPriceListAsync(id, ct);
        return list is null
            ? this.NotFoundProblem("PriceList not found", $"PriceList with id {id} does not exist.", "PRICE_LIST_NOT_FOUND")
            : Ok(list);
    }

    [HttpPost]
    [ProducesResponseType<PriceListResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreatePriceListRequest request, CancellationToken ct)
        => this.ToResult(await service.CreatePriceListAsync(request, ct),
            p => CreatedAtAction(nameof(GetById), new { id = p.Id }, p));

    [HttpGet("{id:int}/items")]
    [ProducesResponseType<IReadOnlyList<PriceItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetItems(int id, CancellationToken ct)
        => this.ToResult(await service.GetItemsAsync(id, ct), Ok);

    [HttpPost("{id:int}/items")]
    [ProducesResponseType<PriceItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddItem(int id, CreatePriceItemRequest request, CancellationToken ct)
        => this.ToResult(await service.AddItemAsync(id, request, ct),
            i => CreatedAtAction(nameof(GetItems), new { id }, i));
}
