using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Auth;

public sealed class AuthService(
    IUserRepository users,
    ICategoryRepository categories,
    IPasswordHasher passwords,
    IAccessTokenIssuer tokens,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await users.GetByEmailAsync(email, cancellationToken) is not null)
            throw new ConflictException("Já existe uma conta com esse e-mail.");

        var user = User.Create(request.FullName, email, passwords.Hash(request.Password));
        await users.AddAsync(user, cancellationToken);
        await categories.AddRangeAsync(DefaultCategories.CreateForUser(user.Id), cancellationToken);
        return Issue(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);
        if (user is null || !passwords.Matches(user.PasswordHash, request.Password))
            throw new UnauthorizedException("E-mail ou senha inválidos.");

        if (user.PrincipalUserId is Guid principalId)
        {
            var principal = await users.GetByIdAsync(principalId, cancellationToken);
            if (principal is null || principal.PrincipalUserId is not null)
                throw new UnauthorizedException("E-mail ou senha inválidos.");
        }

        return Issue(user);
    }

    private AuthResponse Issue(User user)
    {
        var tenantId = user.PrincipalUserId ?? user.Id;
        var accessToken = tokens.Issue(user.Id, user.Email, user.Name, tenantId);
        return new AuthResponse(accessToken, new AuthUserResponse(tenantId, user.Name, user.Email));
    }
}
