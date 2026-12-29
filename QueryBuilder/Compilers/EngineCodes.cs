namespace SqlKata.Compilers
{
    /// <summary>Identifiers used to associate query clauses with database dialects.</summary>
    public static class EngineCodes
    {
        /// <summary>Engine code for Firebird.</summary>
        public const string Firebird = "firebird";
        /// <summary>Engine code for the generic dialect.</summary>
        public const string Generic = "generic";
        /// <summary>Engine code for MySQL.</summary>
        public const string MySql = "mysql";
        /// <summary>Engine code for Oracle.</summary>
        public const string Oracle = "oracle";
        /// <summary>Engine code for PostgreSQL.</summary>
        public const string PostgreSql = "postgres";
        /// <summary>Engine code for SQLite.</summary>
        public const string Sqlite = "sqlite";
        /// <summary>Engine code for SQL Server.</summary>
        public const string SqlServer = "sqlsrv";
    }
}
