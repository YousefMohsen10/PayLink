using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.DTOs;

public sealed record BillerListItem(Guid BillerId, string BillerCode, string Name, BillerCategory Category, bool HasActiveServices);

public sealed record BillerServiceListItem(Guid BillerServiceId, string ServiceCode, string Name, string? Description, decimal MinimumAmount, decimal MaximumAmount, bool SupportsInquiry);

public sealed record BillerServiceDetails(BillerServiceDefinition Definition, bool SupportsInquiry, string? Description);
