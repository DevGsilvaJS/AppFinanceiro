namespace MeuFinanceiro.API.Contracts;

public sealed record HealthResponse(string Status, string Database, DateTime Timestamp);
