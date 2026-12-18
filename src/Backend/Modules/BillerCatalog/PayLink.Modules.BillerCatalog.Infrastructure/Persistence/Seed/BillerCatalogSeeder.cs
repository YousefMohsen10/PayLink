using Microsoft.EntityFrameworkCore;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent seed data for the 3 mandatory live billers (ElectroCo, AquaCo, TopUpNet), their services, and required fields.
/// </summary>
public static class BillerCatalogSeeder
{
    public static readonly Guid ElectroCoId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101");
    public static readonly Guid ElectroCoServiceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbb101");
    public static readonly Guid ElectroCoMeterFieldId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccc101");

    public static readonly Guid AquaCoId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa102");
    public static readonly Guid AquaCoServiceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbb102");
    public static readonly Guid AquaCoAccountFieldId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccc102");

    public static readonly Guid TopUpNetId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa103");
    public static readonly Guid TopUpNetServiceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbb103");
    public static readonly Guid TopUpNetPhoneFieldId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccc103");

    private static readonly DateTime SeedTimestampUtc = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public static async Task SeedAsync(BillerCatalogDbContext dbContext, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        await EnsureBillerAsync(
            dbContext,
            new Biller(
                ElectroCoId,
                "ELECTROCO",
                "ElectroCo Electricity",
                BillerCategory.Electricity,
                BillerProtocol.RestJson,
                "RestJson",
                "electroco",
                SeedTimestampUtc),
            new BillerService(
                ElectroCoServiceId,
                ElectroCoId,
                "ELEC-BILL",
                "Electricity Bill Payment",
                "Live electricity bill inquiry and payment via ElectroCo REST API.",
                5.00m,
                10000.00m,
                supportsInquiry: true,
                SeedTimestampUtc),
            new BillerRequiredField(
                ElectroCoMeterFieldId,
                ElectroCoServiceId,
                "meterNumber",
                "Meter Number",
                "string",
                isRequired: true,
                @"^[0-9]{6,12}$",
                displayOrder: 1),
            cancellationToken);

        await EnsureBillerAsync(
            dbContext,
            new Biller(
                AquaCoId,
                "AQUACO",
                "AquaCo Water",
                BillerCategory.Water,
                BillerProtocol.SoapXml,
                "SoapXml",
                "aquaco",
                SeedTimestampUtc),
            new BillerService(
                AquaCoServiceId,
                AquaCoId,
                "WATER-BILL",
                "Water Bill Payment",
                "Water bill inquiry and payment via AquaCo SOAP/XML service.",
                5.00m,
                10000.00m,
                supportsInquiry: true,
                SeedTimestampUtc),
            new BillerRequiredField(
                AquaCoAccountFieldId,
                AquaCoServiceId,
                "accountNumber",
                "Water Account Number",
                "string",
                isRequired: true,
                @"^[A-Za-z0-9\-]{5,20}$",
                displayOrder: 1),
            cancellationToken);

        await EnsureBillerAsync(
            dbContext,
            new Biller(
                TopUpNetId,
                "TOPUPNET",
                "TopUpNet Mobile",
                BillerCategory.MobileTopUp,
                BillerProtocol.RestJsonAsyncCallback,
                "RestJsonAsync",
                "topupnet",
                SeedTimestampUtc),
            new BillerService(
                TopUpNetServiceId,
                TopUpNetId,
                "MOBILE-TOPUP",
                "Mobile Recharge & Top-Up",
                "Asynchronous mobile top-up with signed webhook confirmation.",
                5.00m,
                10000.00m,
                supportsInquiry: false,
                SeedTimestampUtc),
            new BillerRequiredField(
                TopUpNetPhoneFieldId,
                TopUpNetServiceId,
                "phoneNumber",
                "Mobile Phone Number",
                "string",
                isRequired: true,
                @"^01[0125][0-9]{8}$",
                displayOrder: 1),
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureBillerAsync(
        BillerCatalogDbContext dbContext,
        Biller biller,
        BillerService service,
        BillerRequiredField requiredField,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Billers.AnyAsync(b => b.BillerCode == biller.BillerCode, cancellationToken))
        {
            return;
        }

        dbContext.Billers.Add(biller);
        dbContext.BillerServices.Add(service);
        dbContext.BillerRequiredFields.Add(requiredField);
    }
}
