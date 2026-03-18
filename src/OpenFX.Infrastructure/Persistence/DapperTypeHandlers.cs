using System.Data;
using Dapper;

namespace OpenFX.Infrastructure.Persistence;

public static class DapperTypeHandlers
{
    private static int _initialized;

    public static void Register()
    {
        if (Interlocked.Exchange(ref _initialized, 1) == 1)
        {
            return;
        }

        SqlMapper.AddTypeHandler(new GuidTypeHandler());
        SqlMapper.AddTypeHandler(new NullableGuidTypeHandler());
        SqlMapper.AddTypeHandler(new DateTimeOffsetTypeHandler());
        SqlMapper.AddTypeHandler(new NullableDateTimeOffsetTypeHandler());
    }

    private sealed class GuidTypeHandler : SqlMapper.TypeHandler<Guid>
    {
        public override void SetValue(IDbDataParameter parameter, Guid value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = value.ToString();
        }

        public override Guid Parse(object value) => value switch
        {
            Guid guid => guid,
            string text => Guid.Parse(text),
            byte[] bytes => new Guid(bytes),
            _ => throw new DataException($"No se pudo convertir '{value}' a Guid.")
        };
    }

    private sealed class NullableGuidTypeHandler : SqlMapper.TypeHandler<Guid?>
    {
        public override void SetValue(IDbDataParameter parameter, Guid? value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = value?.ToString() ?? (object)DBNull.Value;
        }

        public override Guid? Parse(object value) => value switch
        {
            null or DBNull => null,
            Guid guid => guid,
            string text when string.IsNullOrWhiteSpace(text) => null,
            string text => Guid.Parse(text),
            byte[] bytes => new Guid(bytes),
            _ => throw new DataException($"No se pudo convertir '{value}' a Guid?.")
        };
    }

    private sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
    {
        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = value.ToString("O");
        }

        public override DateTimeOffset Parse(object value) => value switch
        {
            DateTimeOffset dto => dto,
            DateTime dateTime => new DateTimeOffset(dateTime),
            string text => DateTimeOffset.Parse(text),
            _ => throw new DataException($"No se pudo convertir '{value}' a DateTimeOffset.")
        };
    }

    private sealed class NullableDateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset?>
    {
        public override void SetValue(IDbDataParameter parameter, DateTimeOffset? value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = value?.ToString("O") ?? (object)DBNull.Value;
        }

        public override DateTimeOffset? Parse(object value) => value switch
        {
            null or DBNull => null,
            DateTimeOffset dto => dto,
            DateTime dateTime => new DateTimeOffset(dateTime),
            string text when string.IsNullOrWhiteSpace(text) => null,
            string text => DateTimeOffset.Parse(text),
            _ => throw new DataException($"No se pudo convertir '{value}' a DateTimeOffset?.")
        };
    }
}
