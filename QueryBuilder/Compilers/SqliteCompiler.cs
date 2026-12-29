using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlKata.Compilers
{
    /// <summary>Compiles queries for SQLite with native aggregate filters enabled by default.</summary>
    public class SqliteCompiler : Compiler
    {
        /// <inheritdoc/>
        public override string EngineCode { get; } = EngineCodes.Sqlite;
        /// <inheritdoc/>
        protected override string OpeningIdentifier { get; set; } = "\"";
        /// <inheritdoc/>
        protected override string ClosingIdentifier { get; set; } = "\"";
        /// <summary>Reads the generated row ID using <c>last_insert_rowid()</c>.</summary>
        protected override string LastId { get; set; } = "select last_insert_rowid() as id";
        /// <summary>Use FILTER for aggregate predicates. Enabled by default for this dialect.</summary>
        public override bool SupportsFilterClause { get; set; } = true;

        /// <summary>Writes an UPDATE, rejecting queries with joins for this engine.</summary>
        public override void VisitUpdateQuery(CompileContext ctx, Query query)
        {
            if (query.Joins.ForEngine(EngineCode).Any())
            {
                throw new NotSupportedException("Sqlite does not support UPDATE with JOIN clauses");
            }

            base.VisitUpdateQuery(ctx, query);
        }

        /// <summary>Writes a DELETE, rejecting queries with joins for this engine.</summary>
        public override void VisitDeleteQuery(CompileContext ctx, Query query)
        {
            if (query.Joins.ForEngine(EngineCode).Any())
            {
                throw new NotSupportedException("Sqlite does not support DELETE with JOIN clauses");
            }

            base.VisitDeleteQuery(ctx, query);
        }

        /// <summary>Returns <c>1</c> for true.</summary>
        public override string CompileTrue()
        {
            return "1";
        }

        /// <summary>Returns <c>0</c> for false.</summary>
        public override string CompileFalse()
        {
            return "0";
        }

        /// <summary>Adds <c>LIMIT -1</c> when an offset is requested without a limit.</summary>
        public override void VisitLimit(CompileContext ctx, Query query)
        {
            var limit = query.GetLimit(EngineCode);
            var offset = query.GetOffset(EngineCode);

            if (limit == 0 && offset > 0)
            {
                ctx.EnsureSpace();
                ctx.Bindings.Add(offset);
                ctx.Write($"LIMIT -1 OFFSET {parameterPlaceholder}");
                return;
            }

            base.VisitLimit(ctx, query);
        }

        /// <summary>Uses strftime for recognized date parts and compares the column directly for other parts.</summary>
        protected override void VisitBasicDateCondition(CompileContext ctx, BasicDateCondition condition)
        {
            var column = Wrap(condition.Column);
            var value = Parameter(ctx, condition.Value);

            var formatMap = new Dictionary<string, string> {
                { "date", "%Y-%m-%d" },
                { "time", "%H:%M:%S" },
                { "year", "%Y" },
                { "month", "%m" },
                { "day", "%d" },
                { "hour", "%H" },
                { "minute", "%M" },
            };

            if (!formatMap.ContainsKey(condition.Part))
            {
                if (condition.IsNot)
                {
                    ctx.Write("NOT (");
                }

                ctx.Write(column).Write(" ").Write(condition.Operator).Write(" ").Write(value);

                if (condition.IsNot)
                {
                    ctx.Write(")");
                }

                return;
            }

            var sql = $"strftime('{formatMap[condition.Part]}', {column}) {condition.Operator} cast({value} as text)";

            if (condition.IsNot)
            {
                ctx.Write($"NOT ({sql})");
            }
            else
            {
                ctx.Write(sql);
            }
        }
    }
}
