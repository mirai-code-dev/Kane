using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Kane.Database.Extensions;

public static class DbUpdateExceptionExtensions
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    /// <summary>Só o índice único do banco barra duas requisições simultâneas; o handler checa antes apenas para dar mensagem melhor.</summary>
    public static bool IsUniqueViolation(this DbUpdateException ex) =>
        ex.GetBaseException() is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation };
}
