using EsgAgua.Api.ViewModels.Autenticacao;
using FluentValidation;

namespace EsgAgua.Api.ViewModels.Validadores;

public class LoginViewModelValidator : AbstractValidator<LoginViewModel>
{
    public LoginViewModelValidator()
    {
        RuleFor(l => l.Email)
            .NotEmpty().WithMessage("email é obrigatório.")
            .MaximumLength(150).WithMessage("email pode ter no máximo 150 caracteres.")
            .EmailAddress().WithMessage("email em formato inválido.");

        RuleFor(l => l.Senha)
            .NotEmpty().WithMessage("senha é obrigatória.")
            .MaximumLength(100).WithMessage("senha pode ter no máximo 100 caracteres.");
    }
}
