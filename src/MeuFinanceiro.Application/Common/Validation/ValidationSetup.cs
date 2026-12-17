using System.Text.Json;
using FluentValidation;

namespace MeuFinanceiro.Application.Common.Validation;

internal static class ValidationSetup
{
    public static void Configure()
    {
        ValidatorOptions.Global.PropertyNameResolver = (_, member, _) =>
            member is null ? string.Empty : JsonNamingPolicy.CamelCase.ConvertName(member.Name);
    }
}
