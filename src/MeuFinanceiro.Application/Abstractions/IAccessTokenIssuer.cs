namespace MeuFinanceiro.Application.Abstractions;

public interface IAccessTokenIssuer
{
    string Issue(Guid userId, string email, string name, Guid tenantId);
}
