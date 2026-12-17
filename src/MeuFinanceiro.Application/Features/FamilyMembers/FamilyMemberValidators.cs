using System.Text.RegularExpressions;
using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.FamilyMembers;

public sealed class CreateFamilyMemberRequestValidator : AbstractValidator<CreateFamilyMemberRequest>
{
    public CreateFamilyMemberRequestValidator()
    {
        RuleFor(request => request.Name).ValidFamilyMemberName();
        RuleFor(request => request.Email).ValidFamilyMemberEmail();
        RuleFor(request => request.Password).ValidFamilyMemberPassword();
        RuleFor(request => request.PasswordConfirmation)
            .Equal(request => request.Password)
            .WithMessage("A confirmação da senha não confere.");
        RuleFor(request => request.Relationship).ValidRelationship();
    }
}

public sealed class UpdateFamilyMemberRequestValidator : AbstractValidator<UpdateFamilyMemberRequest>
{
    public UpdateFamilyMemberRequestValidator()
    {
        RuleFor(request => request.Name).ValidFamilyMemberName();
        RuleFor(request => request.Email).ValidFamilyMemberEmail();
        RuleFor(request => request.Relationship).ValidRelationship();
        RuleFor(request => request.Password ?? string.Empty)
            .ValidFamilyMemberPassword()
            .When(request => !string.IsNullOrEmpty(request.Password));
        RuleFor(request => request.PasswordConfirmation)
            .Equal(request => request.Password)
            .WithMessage("A confirmação da senha não confere.")
            .When(request =>
                !string.IsNullOrEmpty(request.Password) || !string.IsNullOrEmpty(request.PasswordConfirmation));
    }
}

public sealed class ListFamilyMembersQueryValidator : AbstractValidator<ListFamilyMembersQuery>
{
    public ListFamilyMembersQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}

internal static class FamilyMemberRules
{
    public static IRuleBuilderOptions<T, string> ValidFamilyMemberName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .WithMessage("Nome completo é obrigatório.")
            .MaximumLength(User.NameMaxLength)
            .WithMessage($"Nome completo deve ter no máximo {User.NameMaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string> ValidFamilyMemberEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .WithMessage("E-mail é obrigatório.")
            .MaximumLength(User.EmailMaxLength)
            .WithMessage($"E-mail deve ter no máximo {User.EmailMaxLength} caracteres.")
            .EmailAddress()
            .WithMessage("E-mail inválido.");

    public static IRuleBuilderOptions<T, string> ValidFamilyMemberPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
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

    public static IRuleBuilderOptions<T, Relationship> ValidRelationship<T>(this IRuleBuilder<T, Relationship> rule) =>
        rule.IsInEnum().WithMessage("Parentesco é inválido.");
}
