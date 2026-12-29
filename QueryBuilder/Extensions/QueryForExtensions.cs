using System;
using SqlKata.Compilers;

namespace SqlKata.Extensions
{
    /// <summary>Runs callbacks on the source query under a database-specific engine scope.</summary>
    /// <remarks>Each callback runs immediately. Normal completion clears the source scope to null,
    /// even if a previous scope was set. An exception skips this cleanup.</remarks>
    public static class QueryForExtensions
    {
        /// <summary>Invokes the callback on the source query in the Firebird scope.</summary>
        /// <returns>The query returned by the callback.</returns>
        public static Query ForFirebird(this Query src, Func<Query, Query> fn)
        {
            return src.For(EngineCodes.Firebird, fn);
        }

        /// <summary>Invokes the callback on the source query in the MySQL scope.</summary>
        /// <returns>The query returned by the callback.</returns>
        public static Query ForMySql(this Query src, Func<Query, Query> fn)
        {
            return src.For(EngineCodes.MySql, fn);
        }

        /// <summary>Invokes the callback on the source query in the Oracle scope.</summary>
        /// <returns>The query returned by the callback.</returns>
        public static Query ForOracle(this Query src, Func<Query, Query> fn)
        {
            return src.For(EngineCodes.Oracle, fn);
        }

        /// <summary>Invokes the callback on the source query in the PostgreSQL scope.</summary>
        /// <returns>The query returned by the callback.</returns>
        public static Query ForPostgreSql(this Query src, Func<Query, Query> fn)
        {
            return src.For(EngineCodes.PostgreSql, fn);
        }

        /// <summary>Invokes the callback on the source query in the SQLite scope.</summary>
        /// <returns>The query returned by the callback.</returns>
        public static Query ForSqlite(this Query src, Func<Query, Query> fn)
        {
            return src.For(EngineCodes.Sqlite, fn);
        }

        /// <summary>Invokes the callback on the source query in the SQL Server scope.</summary>
        /// <returns>The query returned by the callback.</returns>
        public static Query ForSqlServer(this Query src, Func<Query, Query> fn)
        {
            return src.For(EngineCodes.SqlServer, fn);
        }

    }
}
