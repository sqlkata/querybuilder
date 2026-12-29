using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using SqlKata.Compilers;

namespace SqlKata.Execution
{
    /// <summary>Extends a query with the settings used by the database execution methods.</summary>
    public class XQuery : Query
    {
        /// <summary>Gets or sets the connection used by query execution extensions.</summary>
        public IDbConnection Connection { get; set; }
        /// <summary>Gets or sets the compiler used to generate SQL for execution.</summary>
        public Compiler Compiler { get; set; }
        /// <summary>Receives the compiled SQL and bindings during execution. Defaults to a no-op.</summary>
        public Action<SqlResult> Logger = result => { };
        /// <summary>Gets or sets the factory that supplies the execution timeout and settings for clones.</summary>
        public QueryFactory QueryFactory { get; set; }

        /// <summary>Creates a query and a factory using the supplied connection and compiler.</summary>
        public XQuery(IDbConnection connection, Compiler compiler)
        {
            this.QueryFactory = new QueryFactory(connection, compiler);
            this.Connection = connection;
            this.Compiler = compiler;
        }

        /// <summary>Creates an executable query with cloned clauses and includes and a copy of the variable dictionary.</summary>
        /// <returns>An <see cref="XQuery"/> with a new factory using the original factory's connection, compiler and timeout.</returns>
        /// <remarks>The logger and variable values are shared. Cloning requires a non-null factory.</remarks>
        public override Query Clone()
        {

            var query = new XQuery(this.QueryFactory.Connection, this.QueryFactory.Compiler);

            if (this.QueryFactory?.QueryTimeout != null)
            {
                query.QueryFactory.QueryTimeout = this.QueryFactory?.QueryTimeout ?? 30;
            }

            query.CopyClausesFrom(this);
            query.Logger = this.Logger;

            query.QueryAlias = QueryAlias;
            query.IsDistinct = IsDistinct;
            query.Method = Method;
            query.Includes = Includes.Select(i => i.Clone()).ToList();
            query.Variables = new Dictionary<string, object>(Variables);

            query.SetEngineScope(EngineScope);

            return query;
        }

    }

}
