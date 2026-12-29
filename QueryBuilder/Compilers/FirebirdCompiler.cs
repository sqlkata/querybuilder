using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SqlKata.Compilers
{
    /// <summary>Compiles queries for Firebird, using uppercase identifiers and Firebird row limits.</summary>
    public class FirebirdCompiler : Compiler
    {
        /// <summary>Initializes a Firebird compiler with the default SQL delimiters.</summary>
        public FirebirdCompiler()
        {
        }

        /// <inheritdoc/>
        public override string EngineCode { get; } = EngineCodes.Firebird;
        /// <summary>Uses <c>RDB$DATABASE</c> as the single-row source for inline data.</summary>
        protected override string SingleRowDummyTableName => "RDB$DATABASE";

        /// <summary>Writes an UPDATE, rejecting queries with joins for this engine.</summary>
        public override void VisitUpdateQuery(CompileContext ctx, Query query)
        {
            if (query.Joins.ForEngine(EngineCode).Any())
            {
                throw new NotSupportedException("Firebird does not support UPDATE with JOIN clauses");
            }

            base.VisitUpdateQuery(ctx, query);
        }

        /// <summary>Writes a DELETE, rejecting queries with joins for this engine.</summary>
        public override void VisitDeleteQuery(CompileContext ctx, Query query)
        {
            if (query.Joins.ForEngine(EngineCode).Any())
            {
                throw new NotSupportedException("Firebird does not support DELETE with JOIN clauses");
            }

            base.VisitDeleteQuery(ctx, query);
        }

        /// <summary>Rewrites multi-row inserts as a UNION ALL of SELECT statements from RDB$DATABASE.</summary>
        public override void VisitInsertQuery(CompileContext ctx, Query query)
        {
            var before = ctx.Buffer.Length;
            base.VisitInsertQuery(ctx, query);
            var sql = ctx.Buffer.ToString(before, ctx.Buffer.Length - before);
            ctx.Buffer.Length = before;

            var inserts = query.InsertClauses.ForEngine(EngineCode).ToList();

            if (inserts.Count > 1)
            {
                sql = Regex.Replace(sql, @"\)\s+VALUES\s+\(", ") SELECT ");
                sql = Regex.Replace(sql, @"\),\s*\(", " FROM RDB$DATABASE UNION ALL SELECT ");
                sql = Regex.Replace(sql, @"\)$", " FROM RDB$DATABASE");
            }

            ctx.Write(sql);
        }

        /// <summary>Writes an inclusive ROWS range when both a limit and an offset are set.</summary>
        public override void VisitLimit(CompileContext ctx, Query query)
        {
            var limit = query.GetLimit(EngineCode);
            var offset = query.GetOffset(EngineCode);

            if (limit > 0 && offset > 0)
            {
                ctx.EnsureSpace();
                ctx.Bindings.Add(offset + 1);
                ctx.Bindings.Add(limit + offset);

                ctx.Write($"ROWS {parameterPlaceholder} TO {parameterPlaceholder}");
            }
        }

        /// <summary>Adds FIRST for a limit alone or SKIP for an offset alone.</summary>
        public override void VisitSelectPrefix(CompileContext ctx, Query query)
        {
            var limit = query.GetLimit(EngineCode);
            var offset = query.GetOffset(EngineCode);
            var distinct = query.IsDistinct ? "DISTINCT " : "";

            if (limit > 0 && offset == 0)
            {
                ctx.Bindings.Add(limit);
                ctx.Write($"SELECT FIRST {parameterPlaceholder} {distinct}");
                return;
            }

            if (limit == 0 && offset > 0)
            {
                ctx.Bindings.Add(offset);
                ctx.Write($"SELECT SKIP {parameterPlaceholder} {distinct}");
                return;
            }

            base.VisitSelectPrefix(ctx, query);
        }

        /// <summary>Casts the column to DATE or TIME, or uses EXTRACT for individual parts.</summary>
        protected override void VisitBasicDateCondition(CompileContext ctx, BasicDateCondition condition)
        {
            var column = Wrap(condition.Column);

            string left;

            if (condition.Part == "time")
            {
                left = $"CAST({column} as TIME)";
            }
            else if (condition.Part == "date")
            {
                left = $"CAST({column} as DATE)";
            }
            else
            {
                left = $"EXTRACT({condition.Part.ToUpperInvariant()} FROM {column})";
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

        /// <summary>Converts the quoted identifier to uppercase.</summary>
        public override string WrapValue(string value)
        {
            return base.WrapValue(value).ToUpperInvariant();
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

        /// <summary>Returns <c>RAND()</c> and ignores the seed.</summary>
        public override string CompileRandom(int? seed)
        {
            return "RAND()";
        }
    }
}
