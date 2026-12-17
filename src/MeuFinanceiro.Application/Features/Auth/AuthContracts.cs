namespace MeuFinanceiro.Application.Features.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string PasswordConfirmation);

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthResponse(string AccessToken, AuthUserResponse User);

public sealed record AuthUserResponse(Guid Id, string Name, string Email);
