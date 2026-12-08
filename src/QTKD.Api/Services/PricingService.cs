using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.DTOs;
using QTKD.Api.Entities;

namespace QTKD.Api.Services;

public class PricingService(QtkdDbContext db) : IPricingService
{
    private const decimal MaxUnitPrice = 9_999_999_999_999_999.99m;

    public async Task<IReadOnlyList<PriceListResponse>> GetPriceListsAsync(CancellationToken ct = default)
        => await db.PriceLists.AsNoTracking().OrderBy(p => p.Id)
            .Select(p => new PriceListResponse(p.Id, p.Name, p.EffectiveDate))
            .ToListAsync(ct);

    public async Task<PriceListDetailResponse?> GetPriceListAsync(int id, CancellationToken ct = default)
    {
        var p = await db.PriceLists.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
        return p is null
            ? null
            : new PriceListDetailResponse(p.Id, p.Name, p.EffectiveDate,
                p.Items.OrderBy(i => i.ServiceCode).Select(i => new PriceItemResponse(i.PriceListId, i.ServiceCode, i.UnitPrice)).ToList());
    }

    public async Task<Result<PriceListResponse>> CreatePriceListAsync(CreatePriceListRequest request, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name)) errors["name"] = ["Tên bảng giá là bắt buộc."];
        if (request.EffectiveDate == default) errors["effectiveDate"] = ["Ngày hiệu lực là bắt buộc."];
        if (errors.Count > 0)
            return Result<PriceListResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.", errors);

        var list = new PriceList { Name = request.Name.Trim(), EffectiveDate = request.EffectiveDate };
        db.PriceLists.Add(list);
        await db.SaveChangesAsync(ct);
        return Result<PriceListResponse>.Ok(new PriceListResponse(list.Id, list.Name, list.EffectiveDate));
    }

    public async Task<Result<IReadOnlyList<PriceItemResponse>>> GetItemsAsync(int priceListId, CancellationToken ct = default)
    {
        if (!await db.PriceLists.AnyAsync(p => p.Id == priceListId, ct))
            return Result<IReadOnlyList<PriceItemResponse>>.Fail(ErrorKind.NotFound, "PRICE_LIST_NOT_FOUND", $"PriceList with id {priceListId} does not exist.");

        IReadOnlyList<PriceItemResponse> items = await db.PriceItems.AsNoTracking()
            .Where(i => i.PriceListId == priceListId).OrderBy(i => i.ServiceCode)
            .Select(i => new PriceItemResponse(i.PriceListId, i.ServiceCode, i.UnitPrice))
            .ToListAsync(ct);
        return Result<IReadOnlyList<PriceItemResponse>>.Ok(items);
    }

    public async Task<Result<PriceItemResponse>> AddItemAsync(int priceListId, CreatePriceItemRequest request, CancellationToken ct = default)
    {
        // PriceItem phải gắn đúng PriceList: PriceListId lấy từ URL, không nhận từ body.
        if (!await db.PriceLists.AnyAsync(p => p.Id == priceListId, ct))
            return Result<PriceItemResponse>.Fail(ErrorKind.NotFound, "PRICE_LIST_NOT_FOUND", $"PriceList with id {priceListId} does not exist.");

        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.ServiceCode)) errors["serviceCode"] = ["Mã dịch vụ là bắt buộc."];
        if (request.UnitPrice <= 0) errors["unitPrice"] = ["Đơn giá phải lớn hơn 0."];
        // Cột UnitPrice là numeric(18,2): chặn giá trị bị làm tròn âm thầm hoặc tràn số.
        else if (request.UnitPrice > MaxUnitPrice || decimal.Round(request.UnitPrice, 2) != request.UnitPrice)
            errors["unitPrice"] = ["Đơn giá tối đa 16 chữ số phần nguyên và 2 chữ số thập phân."];
        if (errors.Count > 0)
            return Result<PriceItemResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.", errors);

        var code = request.ServiceCode.Trim();
        if (await db.PriceItems.AnyAsync(i => i.PriceListId == priceListId && i.ServiceCode == code, ct))
            return Result<PriceItemResponse>.Fail(ErrorKind.Conflict, "PRICE_ITEM_DUPLICATE", $"Dịch vụ '{code}' đã có trong bảng giá {priceListId}.");

        var item = new PriceItem { PriceListId = priceListId, ServiceCode = code, UnitPrice = request.UnitPrice };
        db.PriceItems.Add(item);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Result<PriceItemResponse>.Fail(ErrorKind.Conflict, "PRICE_ITEM_DUPLICATE", $"Dịch vụ '{code}' đã có trong bảng giá {priceListId}.");
        }
        return Result<PriceItemResponse>.Ok(new PriceItemResponse(item.PriceListId, item.ServiceCode, item.UnitPrice));
    }
}
