using System;
using System.Linq;

namespace SqlKata.Compilers
{
    /// <summary>Compiles queries for PostgreSQL with native aggregate filters enabled by default.</summary>
    public class PostgresCompiler : Compiler
    {
        /// <summary>Configures <c>lastval()</c> for inserts that request the generated ID.</summary>
        public PostgresCompiler()
        {
            LastId = "SELECT lastval() AS id";
        }

        /// <inheritdoc/>
        public override string EngineCode { get; } = EngineCodes.PostgreSql;
        /// <summary>Use FILTER for aggregate predicates. Enabled by default for this dialect.</summary>
        public override bool SupportsFilterClause { get; set; } = true;

        /// <summary>Writes an UPDATE, rejecting queries with joins for this engine.</summary>
        public override void VisitUpdateQuery(CompileContext ctx, Query query)
        {
            if (query.Joins.ForEngine(EngineCode).Any())
            {
                throw new NotSupportedException("PostgreSql does not support UPDATE with JOIN clauses");
            }

            base.VisitUpdateQuery(ctx, query);
        }

        /// <summary>Writes a DELETE, rejecting queries with joins for this engine.</summary>
        public override void VisitDeleteQuery(CompileContext ctx, Query query)
        {
            if (query.Joins.ForEngine(EngineCode).Any())
            {
                throw new NotSupportedException("PostgreSql does not support DELETE with JOIN clauses");
            }

            base.VisitDeleteQuery(ctx, query);
        }

        /// <summary>Uses PostgreSQL date and time casts or DATE_PART for individual components.</summary>
        protected override void VisitBasicDateCondition(CompileContext ctx, BasicDateCondition condition)
        {
            var column = Wrap(condition.Column);

            string left;

            if (condition.Part == "time")
            {
                left = $"{column}::time";
            }
            else if (condition.Part == "date")
            {
                left = $"{column}::date";
            }
            else
            {
                left = $"DATE_PART('{condition.Part.ToUpperInvariant()}', {column})";
            }

            if (condition.IsNot)
            {
                ctx.Write("NOT (");
            }

            ctx.Write(left).Write(" ").Write(condition.Operator).Write(" ").Write(Parameter(ctx, condition.Value));

            if (condition.IsNot)
            {
                ctx.Write(")");
            }
        }
    }
}
