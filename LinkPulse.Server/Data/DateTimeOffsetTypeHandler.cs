using Dapper;
using System.Data;
namespace LinkPulse.Server.Data;

/// <summary>
/// Faz a adaptação entre as datas UTC retornadas pelo Npgsql e o DateTimeOffset
/// usado pela aplicação. Sem este handler, o Dapper pode receber um DateTime ao
/// tentar preencher uma propriedade DateTimeOffset.
/// </summary>
public sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    // O PostgreSQL/Npgsql normalmente devolve timestamptz como DateTime UTC.
    public override DateTimeOffset Parse(object value) => value switch
    {
        DateTimeOffset data => data,
        DateTime data => new DateTimeOffset(DateTime.SpecifyKind(data, DateTimeKind.Utc)),
        _ => throw new DataException("O banco retornou uma data em formato inesperado.")
    };

    // Garante que qualquer offset recebido pela API seja persistido normalizado em UTC.
    public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
    {
        parameter.Value = value.UtcDateTime;
    }
}