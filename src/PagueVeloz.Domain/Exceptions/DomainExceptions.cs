namespace PagueVeloz.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public class InsufficientBalanceException : DomainException
{
    public InsufficientBalanceException(string message) : base(message)
    {
    }
}

public class UserNotFoundException : DomainException
{
    public UserNotFoundException(Guid userId) : base($"Usuário com ID {userId} não foi encontrado")
    {
    }

    public UserNotFoundException(string email) : base($"Usuário com email {email} não foi encontrado")
    {
    }
}

public class TransactionNotFoundException : DomainException
{
    public TransactionNotFoundException(Guid transactionId) : base($"Transação com ID {transactionId} não foi encontrada")
    {
    }
}

public class DuplicateEmailException : DomainException
{
    public DuplicateEmailException(string email) : base($"Email {email} já está em uso")
    {
    }
}