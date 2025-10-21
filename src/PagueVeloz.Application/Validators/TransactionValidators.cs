using FluentValidation;
using PagueVeloz.Application.Commands.TransactionCommands;

namespace PagueVeloz.Application.Validators;

public class CreateTransactionCommandValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionCommandValidator()
    {
        RuleFor(x => x.SenderId)
            .NotEmpty().WithMessage("ID do remetente é obrigatório");

        RuleFor(x => x.ReceiverId)
            .NotEmpty().WithMessage("ID do destinatário é obrigatório");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Valor deve ser maior que zero")
            .LessThanOrEqualTo(1000000).WithMessage("Valor não pode exceder R$ 1.000.000,00");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}

public class DepositCommandValidator : AbstractValidator<DepositCommand>
{
    public DepositCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("ID do usuário é obrigatório");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Valor deve ser maior que zero")
            .LessThanOrEqualTo(100000).WithMessage("Valor do depósito não pode exceder R$ 100.000,00");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}

public class RetryFailedTransactionCommandValidator : AbstractValidator<RetryFailedTransactionCommand>
{
    public RetryFailedTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty().WithMessage("ID da transação é obrigatório");
    }
}

public class CancelTransactionCommandValidator : AbstractValidator<CancelTransactionCommand>
{
    public CancelTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty().WithMessage("ID da transação é obrigatório");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Motivo do cancelamento é obrigatório")
            .MaximumLength(255).WithMessage("Motivo deve ter no máximo 255 caracteres");
    }
}