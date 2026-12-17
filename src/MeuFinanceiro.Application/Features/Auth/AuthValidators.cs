using System.Text.RegularExpressions;
using FluentValidation;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Auth;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.FullName)
            .NotEmpty()
            .WithMessage("Nome completo é obrigatório.")
            .MaximumLength(User.NameMaxLength)
            .WithMessage($"Nome completo deve ter no máximo {User.NameMaxLength} caracteres.");

        RuleFor(request => request.Email)
            .NotEmpty()
            .WithMessage("E-mail é obrigatório.")
            .MaximumLength(User.EmailMaxLength)
            .WithMessage($"E-mail deve ter no máximo {User.EmailMaxLength} caracteres.")
            .EmailAddress()
            .WithMessage("E-mail inválido.");

        RuleFor(request => request.Password)
            .NotEmpty()
            .WithMessage("Senha é obrigatória.")
            .MinimumLength(8)
            .WithMessage("Senha deve ter no mínimo 8 caracteres.")
            .MaximumLength(128)
            .WithMessage("Senha deve ter no máximo 128 caracteres.")
            .Matches("[a-z]", RegexOptions.None)
            .WithMessage("Senha deve ter pelo menos uma letra minúscula.")
            .Matches("[A-Z]", RegexOptions.None)
            .WithMessage("Senha deve ter pelo menos uma letra maiúscula.")
            .Matches("[0-9]", RegexOptions.None)
            .WithMessage("Senha deve ter pelo menos um número.")
            .Matches("[^a-zA-Z0-9]", RegexOptions.None)
            .WithMessage("Senha deve ter pelo menos um símbolo.");

        RuleFor(request => request.PasswordConfirmation)
            .Equal(request => request.Password)
            .WithMessage("A confirmação da senha não confere.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty()
            .WithMessage("E-mail é obrigatório.")
            .EmailAddress()
            .WithMessage("E-mail inválido.");

        RuleFor(request => request.Password)
            .NotEmpty()
            .WithMessage("Senha é obrigatória.");
    }
}
