using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Divider.DTOs.Auth;
using Divider.DTOs.Common;
using Divider.DTOs.Expense;
using Divider.DTOs.Group;
using Divider.DTOs.Member;
using Divider.Models;

namespace Divider.Tests.Validation;

public class DtoValidationTests
{
    #region RegisterUserDto

    private static RegisterUserDto ValidRegister() => new()
    {
        Name = "Ana",
        Email = "ana@email.com",
        Password = "senha123",
    };

    [Fact]
    public void RegisterUserDto_Valido_NaoTemErros()
    {
        Assert.Empty(Validate(ValidRegister()));
    }

    [Theory]
    [InlineData("", "Informe o seu nome.")]
    [InlineData("   ", "Informe o seu nome.")]
    public void RegisterUserDto_NomeVazio_Invalido(string name, string expectedMessage)
    {
        Assert.Contains(expectedMessage, Validate(ValidRegister() with { Name = name }));
    }

    [Fact]
    public void RegisterUserDto_NomeLongoDemais_Invalido()
    {
        var errors = Validate(ValidRegister() with { Name = new string('a', 101) });

        Assert.Contains("O nome deve ter no máximo 100 caracteres.", errors);
    }

    [Theory]
    [InlineData("ana")]
    [InlineData("ana@")]
    public void RegisterUserDto_EmailInvalido_Invalido(string email)
    {
        Assert.Contains("Informe um e-mail válido.", Validate(ValidRegister() with { Email = email }));
    }

    [Theory]
    [InlineData(5, "A senha deve ter ao menos 6 caracteres.")]
    [InlineData(65, "A senha deve ter no máximo 64 caracteres.")]
    public void RegisterUserDto_SenhaForaDoTamanho_Invalido(int length, string expectedMessage)
    {
        Assert.Contains(expectedMessage, Validate(ValidRegister() with { Password = new string('a', length) }));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(64)]
    public void RegisterUserDto_SenhaNosLimites_Valido(int length)
    {
        Assert.Empty(Validate(ValidRegister() with { Password = new string('a', length) }));
    }

    #endregion

    #region CreateExpenseDto

    private static CreateExpenseDto ValidExpense() => new()
    {
        Description = "Mercado",
        Amount = 10m,
        PaidByMemberId = Guid.NewGuid(),
        SplitType = SplitType.Equal,
    };

    [Theory]
    [InlineData("0.01")]
    [InlineData("1000000")]
    [InlineData("123.45")]
    public void CreateExpenseDto_ValorDentroDosLimites_Valido(string amount)
    {
        var dto = ValidExpense() with { Amount = decimal.Parse(amount, CultureInfo.InvariantCulture) };

        Assert.Empty(Validate(dto));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("1000000.01")]
    public void CreateExpenseDto_ValorForaDosLimites_Invalido(string amount)
    {
        var dto = ValidExpense() with { Amount = decimal.Parse(amount, CultureInfo.InvariantCulture) };

        Assert.Contains("O valor deve ser maior que zero e de no máximo 1.000.000.", Validate(dto));
    }

    [Fact]
    public void CreateExpenseDto_ValorComMaisDeDuasCasasDecimais_Invalido()
    {
        var errors = Validate(ValidExpense() with { Amount = 10.005m });

        Assert.Contains("O valor deve ter no máximo 2 casas decimais.", errors);
    }

    [Fact]
    public void CreateExpenseDto_CulturaPtBr_LimitesDoValorNaoMudam()
    {
        // Em pt-BR, "0.01" seria lido como 1 se o limite dependesse da cultura atual.
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("pt-BR");

        try
        {
            Assert.Empty(Validate(ValidExpense() with { Amount = 0.5m }));
            Assert.NotEmpty(Validate(ValidExpense() with { Amount = 1000000.01m }));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void CreateExpenseDto_DescricaoVazia_Invalido()
    {
        Assert.Contains("Informe a descrição da despesa.", Validate(ValidExpense() with { Description = " " }));
    }

    [Fact]
    public void CreateExpenseDto_TipoDeDivisaoInexistente_Invalido()
    {
        Assert.Contains("Tipo de divisão inválido.", Validate(ValidExpense() with { SplitType = (SplitType)99 }));
    }

    #endregion

    #region CreateGroupDto e CreateMemberDto

    [Fact]
    public void CreateGroupDto_SemMembros_Invalido()
    {
        var errors = Validate(new CreateGroupDto { Name = "Viagem", Members = [] });

        Assert.Contains("Informe ao menos 1 membro convidado.", errors);
    }

    [Fact]
    public void CreateGroupDto_NomeVazio_Invalido()
    {
        var errors = Validate(new CreateGroupDto
        {
            Name = "  ",
            Members = [new CreateMemberDto { InviteEmail = "bruno@email.com" }],
        });

        Assert.Contains("Informe um nome de grupo.", errors);
    }

    [Theory]
    [InlineData("", "Informe o e-mail do convidado.")]
    [InlineData("bruno", "Informe um e-mail válido para o convidado.")]
    public void CreateMemberDto_EmailInvalido_Invalido(string email, string expectedMessage)
    {
        Assert.Contains(expectedMessage, Validate(new CreateMemberDto { InviteEmail = email }));
    }

    #endregion

    #region PaginationQuery

    [Theory]
    [InlineData(null, null)]
    [InlineData(1, 1)]
    [InlineData(5, 100)]
    public void PaginationQuery_Valida_NaoTemErros(int? page, int? pageSize)
    {
        Assert.Empty(Validate(new PaginationQuery { Page = page, PageSize = pageSize }));
    }

    [Theory]
    [InlineData(0, null, "A página deve ser maior que zero.")]
    [InlineData(null, 0, "O tamanho da página deve estar entre 1 e 100.")]
    [InlineData(null, 101, "O tamanho da página deve estar entre 1 e 100.")]
    public void PaginationQuery_ForaDosLimites_Invalida(int? page, int? pageSize, string expectedMessage)
    {
        Assert.Contains(expectedMessage, Validate(new PaginationQuery { Page = page, PageSize = pageSize }));
    }

    [Fact]
    public void PaginationQuery_PaginaMuitoAlta_NaoEstouraOSkip()
    {
        var (skip, take) = new PaginationQuery { Page = int.MaxValue, PageSize = 100 }.ToSkipTake();

        Assert.Equal(int.MaxValue, skip);
        Assert.Equal(100, take);
    }

    #endregion

    /// <summary>
    /// Valida as propriedades do objeto (sem descer em listas, o que o MVC faz nas requisições).
    /// </summary>
    private static List<string> Validate(object dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results.Select(r => r.ErrorMessage!).ToList();
    }
}
