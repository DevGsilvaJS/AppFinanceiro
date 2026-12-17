namespace MeuFinanceiro.Application.Abstractions;

/// <summary>
/// Cliente autenticado. No banco compartilhado, esse identificador isola os dados do tenant.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Conta principal dona dos dados.</summary>
    Guid Id { get; }

    /// <summary>Pessoa que entrou. Pode ser o titular ou um familiar dessa conta.</summary>
    Guid PersonId { get; }
}
