namespace MeuFinanceiro.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Matches(string passwordHash, string password);
}
