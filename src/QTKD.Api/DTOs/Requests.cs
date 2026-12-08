using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QTKD.Api.DTOs;

public record CreateCustomerRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(20), RegularExpression(@"^\+?[0-9 .\-]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ.")] string? Phone,
    [MaxLength(200), EmailAddress] string? Email);

public record UpdateCustomerRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(20), RegularExpression(@"^\+?[0-9 .\-]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ.")] string? Phone,
    [MaxLength(200), EmailAddress] string? Email);

/// <summary>Lúc tạo (Draft) chỉ bắt buộc số hợp đồng, khách hàng và ngày; các trường còn lại bổ sung sau, chặn ở bước gửi duyệt.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CreateContractRequest(
    [Required, MaxLength(50)] string ContractNo,
    int CustomerId,
    DateOnly StartDate,
    DateOnly EndDate,
    [MaxLength(200)] string? Name,
    [MaxLength(100)] string? Region,
    [MaxLength(50)] string? ServiceCode);

/// <summary>Cập nhật không đổi được Status/ContractNo/CreatedBy; Status chỉ đổi qua các hành động nghiệp vụ (submit...). Gửi trường lạ (vd "status") bị từ chối 400 (CTR-03).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record UpdateContractRequest(
    int CustomerId,
    DateOnly StartDate,
    DateOnly EndDate,
    [MaxLength(200)] string? Name,
    [MaxLength(100)] string? Region,
    [MaxLength(50)] string? ServiceCode);

/// <summary>Q6: cần xác nhận và comment khi gửi duyệt.</summary>
public record SubmitContractRequest(bool Confirmed, [MaxLength(1000)] string? Comment);

public record CreatePriceListRequest([Required, MaxLength(200)] string Name, DateOnly EffectiveDate);

public record CreatePriceItemRequest([Required, MaxLength(50)] string ServiceCode, decimal UnitPrice);
