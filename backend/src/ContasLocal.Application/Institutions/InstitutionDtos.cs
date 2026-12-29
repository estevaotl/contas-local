namespace ContasLocal.Application.Institutions;

public sealed record InstitutionAccountDto(int Id, string Name, string Kind);

public sealed record InstitutionDto(
    string Bank,
    string Provider,
    IReadOnlyList<InstitutionAccountDto> Accounts);

public interface IInstitutionQuery
{
    Task<IReadOnlyList<InstitutionDto>> GetAllAsync(CancellationToken cancellationToken);
}
