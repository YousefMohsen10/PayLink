using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application.Contracts;

public interface ISettlementFileParser
{
    IReadOnlyList<SettlementRecord> Parse(Stream content, string fileName, string billerCode);
}
