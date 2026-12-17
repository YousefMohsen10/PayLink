using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.DTOs;

public sealed record CreateBillerCommand(string BillerCode, string Name, BillerCategory Category, BillerProtocol Protocol, string IntegrationType, string AdapterKey);
public sealed record UpdateBillerCommand(string Name, BillerCategory Category, BillerProtocol Protocol, string IntegrationType, string AdapterKey);
public sealed record CreateBillerServiceCommand(string ServiceCode, string Name, string? Description, decimal MinimumAmount, decimal MaximumAmount, bool SupportsInquiry, IReadOnlyList<RequiredFieldCommand> RequiredFields);
public sealed record UpdateBillerServiceCommand(string Name, string? Description, decimal MinimumAmount, decimal MaximumAmount, bool SupportsInquiry);
public sealed record RequiredFieldCommand(string FieldName, string DisplayName, string DataType, bool IsRequired, string? ValidationRegex, int DisplayOrder);
public sealed record AdminBillerDetails(Guid BillerId, string BillerCode, string Name, BillerCategory Category, BillerProtocol Protocol, string IntegrationType, string AdapterKey, BillerStatus Status);
public sealed record AdminBillerServiceDetails(Guid BillerServiceId, Guid BillerId, string ServiceCode, string Name, string? Description, decimal MinimumAmount, decimal MaximumAmount, bool SupportsInquiry, BillerServiceStatus Status);
