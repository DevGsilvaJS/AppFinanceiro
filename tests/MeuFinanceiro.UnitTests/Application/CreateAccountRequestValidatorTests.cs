using FluentValidation.TestHelper;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Application;

public class CreateAccountRequestValidatorTests
{
    private readonly CreateAccountRequestValidator _validator = new();

    [Fact]
    public void Rejects_empty_name()
    {
        var result = _validator.TestValidate(new CreateAccountRequest("", AccountType.Wallet, 10m));
        result.ShouldHaveValidationErrorFor(request => request.Name);
    }

    [Fact]
    public void Accepts_a_complete_request()
    {
        var result = _validator.TestValidate(new CreateAccountRequest(
            "Carteira",
            AccountType.Wallet,
            10.5m));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Checking_account_requires_agency_and_number()
    {
        var result = _validator.TestValidate(new CreateAccountRequest("Corrente", AccountType.Checking, 0m));
        result.ShouldHaveValidationErrorFor(request => request.Agency)
            .WithErrorMessage("Agência é obrigatória.");
        result.ShouldHaveValidationErrorFor(request => request.AccountNumber)
            .WithErrorMessage("Conta é obrigatória.");
    }

    [Fact]
    public void Checking_account_accepts_agency_and_number()
    {
        var result = _validator.TestValidate(new CreateAccountRequest(
            "Corrente",
            AccountType.Checking,
            0m,
            "1234",
            "56789-0"));

        result.ShouldNotHaveAnyValidationErrors();
    }

}
