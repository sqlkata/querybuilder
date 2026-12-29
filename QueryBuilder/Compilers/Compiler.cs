using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SqlKata.Compilers
{
    /// <summary>Translates queries into SQL and parameter bindings for a database dialect.</summary>
    public partial class Compiler
    {
        /// <summary>Marker for a positional binding before parameter names are assigned.</summary>
        protected virtual string parameterPlaceholder { get; set; } = "?";
        /// <summary>Prefix for zero-based parameter names in SQL and named bindings.</summary>
        protected virtual string parameterPrefix { get; set; } = "@p";
        /// <summary>Opening delimiter for a quoted identifier.</summary>
        protected virtual string OpeningIdentifier { get; set; } = "\"";
        /// <summary>Closing delimiter, doubled when it occurs inside an identifier.</summary>
        protected virtual string ClosingIdentifier { get; set; } = "\"";
        /// <summary>Text before a column alias, including any trailing space.</summary>
        protected virtual string ColumnAsKeyword { get; set; } = "AS ";
        /// <summary>Text before a derived table alias, including any trailing space.</summary>
        protected virtual string TableAsKeyword { get; set; } = "AS ";
        /// <summary>SQL appended when a single-row VALUES insert requests the generated ID, or empty to omit it.</summary>
        protected virtual string LastId { get; set; } = "";
        /// <summary>Character used to escape placeholders and identifier markers in raw SQL.</summary>
        protected virtual string EscapeCharacter { get; set; } = "\\";

        /// <summary>Opening keywords for a single VALUES row or an INSERT from a query.</summary>
        protected virtual string SingleInsertStartClause { get; set; } = "INSERT INTO";
        /// <summary>Opening keywords for an insert with multiple VALUES rows.</summary>
        protected virtual string MultiInsertStartClause { get; set; } = "INSERT INTO";

        /// <summary>Initializes the default SQL syntax for a derived compiler.</summary>
        protected Compiler()
        {
        }

        /// <summary>Identifies the dialect when selecting engine-specific query clauses.</summary>
        public virtual string EngineCode { get; }

        /// <summary>Use FILTER (WHERE ...) for aggregate filters. When disabled, the compiler uses CASE WHEN.</summary>
        public virtual bool SupportsFilterClause { get; set; } = false;

        /// <summary>Replace the select list on a copy of an EXISTS subquery with <c>1</c>. Enabled by default.</summary>
        public virtual bool OmitSelectInsideExists { get; set; } = true;

        /// <summary>Single-row table used by ad hoc SELECT statements, or null to omit FROM.</summary>
        protected virtual string SingleRowDummyTableName => null;

        /// <summary>Built-in operators accepted by <see cref="checkOperator"/>.</summary>
        protected readonly HashSet<string> operators =
        [
            "=", "<", ">", "<=", ">=", "<>", "!=", "<=>",
            "like", "not like",
            "ilike", "not ilike",
            "like binary", "not like binary",
            "rlike", "not rlike",
            "regexp", "not regexp",
            "similar to", "not similar to"
        ];

        /// <summary>Additional operators registered on this compiler by <see cref="Whitelist"/>.</summary>
        protected HashSet<string> userOperators = [];

        /// <summary>Maps flattened binding values to parameter names in positional order.</summary>
        protected Dictionary<string, object> generateNamedBindings(object[] bindings)
        {
            return Helper.Flatten(bindings).Select((v, i) => new { i, v })
                .ToDictionary(x => parameterPrefix + x.i, x => x.v);
        }

        /// <summary>Replaces unescaped placeholders with numbered names and collects their binding values.</summary>
        protected SqlResult PrepareResult(CompileContext ctx)
        {
            return new SqlResult(parameterPlaceholder, EscapeCharacter)
            {
                Query = ctx.Query,
                RawSql = ctx.RawSql,
                Bindings = ctx.Bindings,
                NamedBindings = generateNamedBindings(ctx.Bindings.ToArray()),
                Sql = Helper.ReplaceAll(ctx.RawSql, parameterPlaceholder, EscapeCharacter, i => parameterPrefix + i)
            };
        }

        private Query TransformAggregateQuery(Query query)
        {
            var clause = query.AggregateClauses.ForEngineOrDefault(EngineCode);

            // Case 1: Simple single-column aggregate without DISTINCT.
            if (clause.Columns.Count == 1 && !query.IsDistinct)
            {
                var single = query.Clone();
                single.LimitClauses.Clear();
                single.OrderByClauses.Clear();
                single.GroupByClauses.Clear();
                return single;
            }

            // Case 2 & 3: Multi-column aggregates or DISTINCT aggregates require wrapping the query in a subquery:
            var transformed = query.Clone();
            transformed.LimitClauses.Clear();
            transformed.OrderByClauses.Clear();
            transformed.GroupByClauses.Clear();

            if (transformed.IsDistinct)
            {
                transformed.AggregateClauses.ClearForEngine(EngineCode);
                transformed.SelectClauses.ClearForEngine(EngineCode);
                transformed.Select(clause.Columns.ToArray());
            }
            else
            {
                foreach (var column in clause.Columns)
                {
                    transformed.WhereNotNull(column);
                }
            }

            var outerClause = new AggregateClause()
            {
                Columns = new List<string> { "*" },
                Type = clause.Type,
                Engine = EngineCode
            };

            var outerQuery = new Query()
                .From(transformed, $"{clause.Type}Query");
            outerQuery.AggregateClauses.Add(outerClause);
            return outerQuery;
        }

        /// <summary>Compiles a query in a fresh context before assigning parameter names.</summary>
        protected virtual CompileContext CompileRaw(Query query)
        {
            var ctx = new CompileContext(query, parameterPlaceholder, EscapeCharacter);
            return CompileRaw(ctx);
        }

        /// <summary>Writes the current query and expands collection placeholders in the resulting raw SQL.</summary>
        protected virtual CompileContext CompileRaw(CompileContext ctx)
        {
            VisitQuery(ctx, ctx.Query);
            ctx.RawSql = Helper.ExpandParameters(ctx.Buffer.ToString(), parameterPlaceholder, EscapeCharacter, ctx.Bindings.ToArray());
            return ctx;
        }

        /// <summary>Allows additional comparison operators on this compiler. Only register trusted SQL.</summary>
        /// <param name="operators">Lowercase operator names, as validation lowercases each comparison operator.</param>
        /// <returns>This compiler for chaining.</returns>
        public Compiler Whitelist(params string[] operators)
        {
            foreach (var op in operators)
            {
                this.userOperators.Add(op);
            }

            return this;
        }

        /// <summary>Builds a parameterized statement without executing it.</summary>
        /// <param name="query">The query to compile for this dialect.</param>
        /// <returns>A result containing <see cref="SqlResult.Sql"/> and the corresponding <see cref="SqlResult.NamedBindings"/>.</returns>
        /// <example>
        /// <code>
        /// var query = new Query("Posts").Select("Title").Where("AuthorId", 42);
        /// var result = new SqlServerCompiler().Compile(query);
        /// // result.Sql: SELECT [Title] FROM [Posts] WHERE [AuthorId] = @p0
        /// // result.NamedBindings["@p0"]: 42
        /// </code>
        /// </example>
        public virtual SqlResult Compile(Query query)
        {
            var ctx = CompileRaw(query);

            return PrepareResult(ctx);
        }

        /// <summary>Compiles a batch of statements with a single set of parameter names.</summary>
        /// <param name="queries">One or more queries in execution order.</param>
        /// <returns>Semicolon-separated SQL with bindings numbered across the entire batch.</returns>
        /// <exception cref="InvalidOperationException">The sequence is empty.</exception>
        public virtual SqlResult Compile(IEnumerable<Query> queries)
        {
            var compiled = queries.Select(CompileRaw).ToArray();
            var bindings = compiled.Select(r => r.Bindings).ToArray();
            var totalBindingsCount = bindings.Select(b => b.Count).Aggregate((a, b) => a + b);

            var combinedBindings = new List<object>(totalBindingsCount);
            foreach (var cb in bindings)
            {
                combinedBindings.AddRange(cb);
            }

            var ctx = new CompileContext(null, parameterPlaceholder, EscapeCharacter)
            {
                RawSql = compiled.Select(r => r.RawSql).Aggregate((a, b) => a + ";\n" + b),
                Bindings = combinedBindings,
            };

            return PrepareResult(ctx);
        }

        /// <summary>Writes a nested SELECT in its own variable scope and restores the enclosing scope afterward.</summary>
        public virtual void CompileSubQuery(CompileContext ctx, Query query)
        {
            ctx.PushQuery(query);
            try
            {
                VisitSelectQuery(ctx, query);
            }
            finally
            {
                ctx.PopQuery();
            }
        }

        // ==========================================
        // Visitor Methods: Queries / Statements
        // ==========================================

        /// <summary>Writes common table expressions, then dispatches the statement by query method.</summary>
        public virtual void VisitQuery(CompileContext ctx, Query query)
        {
            if (query.CteClauses.ForEngine(EngineCode).Any())
            {
                VisitCteQuery(ctx, query);
            }

            if (query.Method == "insert")
            {
                VisitInsertQuery(ctx, query);
            }
            else if (query.Method == "update")
            {
                VisitUpdateQuery(ctx, query);
            }
            else if (query.Method == "delete")
            {
                VisitDeleteQuery(ctx, query);
            }
            else
            {
                if (query.Method == "aggregate")
                {
                    query = TransformAggregateQuery(query);
                    ctx.Query = query;
                }

                VisitSelectQuery(ctx, query);
            }
        }

        /// <summary>Writes a SELECT from its projection through pagination and set operations.</summary>
        public virtual void VisitSelectQuery(CompileContext ctx, Query query)
        {
            VisitColumns(ctx, query);
            VisitFrom(ctx, query);
            VisitJoins(ctx, query);
            VisitWheres(ctx, query);
            VisitGroups(ctx, query);
            VisitHaving(ctx, query);
            VisitOrders(ctx, query);
            VisitLimit(ctx, query);
            VisitUnions(ctx, query);
        }

        /// <summary>Writes a DELETE with the target, joins and row filters that apply to this engine.</summary>
        public virtual void VisitDeleteQuery(CompileContext ctx, Query query)
        {
            var fromClause = query.FromClauses.ForEngineOrDefault(EngineCode);
            if (fromClause is null)
            {
                throw new InvalidOperationException("No table set to delete");
            }

            string table = null;

            if (fromClause is FromClause fromClauseCast)
            {
                table = Wrap(fromClauseCast.Table);
            }

            if (fromClause is RawFromClause rawFromClause)
            {
                table = WrapIdentifiers(rawFromClause.Expression);
                ctx.Bindings.AddRange(rawFromClause.Bindings);
            }

            if (table is null)
            {
                throw new InvalidOperationException("Invalid table expression");
            }

            var hasJoins = query.Joins.ForEngine(EngineCode).Any();

            if (!hasJoins)
            {
                ctx.Write($"DELETE FROM {table}");
                VisitWheres(ctx, query);
                return;
            }

            var target = GetJoinTargetTable(fromClause, table);
            ctx.Write($"DELETE {target} FROM {table}");

            VisitJoins(ctx, query);
            VisitWheres(ctx, query);
        }

        /// <summary>Writes an UPDATE with column assignments or an increment, followed by any row filters.</summary>
        public virtual void VisitUpdateQuery(CompileContext ctx, Query query)
        {
            var fromClause = query.FromClauses.ForEngineOrDefault(EngineCode);
            if (fromClause is null)
            {
                throw new InvalidOperationException("No table set to update");
            }

            string table = null;

            if (fromClause is FromClause fromClauseCast)
            {
                table = Wrap(fromClauseCast.Table);
            }

            RawFromClause rawFrom = null;
            if (fromClause is RawFromClause rawFromClause)
            {
                rawFrom = rawFromClause;
                table = WrapIdentifiers(rawFromClause.Expression);
            }

            if (table is null)
            {
                throw new InvalidOperationException("Invalid table expression");
            }

            var hasJoins = query.Joins.ForEngine(EngineCode).Any();
            var target = hasJoins ? GetJoinTargetTable(fromClause, table) : table;

            if (!hasJoins && rawFrom != null)
            {
                ctx.Bindings.AddRange(rawFrom.Bindings);
            }

            var clause = query.UpdateClauses.ForEngineOrDefault(EngineCode);

            if (clause != null && clause is IncrementClause increment)
            {
                var column = Wrap(increment.Column);
                var value = Parameter(ctx, Math.Abs(increment.Value));
                var sign = increment.Value >= 0 ? "+" : "-";

                if (hasJoins)
                {
                    ctx.Write($"UPDATE {target} SET {column} = {column} {sign} {value} FROM {table}");
                    if (rawFrom != null)
                    {
                        ctx.Bindings.AddRange(rawFrom.Bindings);
                    }
                    VisitJoins(ctx, query);
                }
                else
                {
                    ctx.Write($"UPDATE {table} SET {column} = {column} {sign} {value}");
                }

                VisitWheres(ctx, query);
                return;
            }

            var toUpdate = clause as InsertClause;
            var parts = new List<string>();

            for (var i = 0; i < toUpdate.Columns.Count; i++)
            {
                parts.Add(Wrap(toUpdate.Columns[i]) + " = " + Parameter(ctx, toUpdate.Values[i]));
            }

            var sets = string.Join(", ", parts);

            if (hasJoins)
            {
                ctx.Write($"UPDATE {target} SET {sets} FROM {table}");
                if (rawFrom != null)
                {
                    ctx.Bindings.AddRange(rawFrom.Bindings);
                }
                VisitJoins(ctx, query);
            }
            else
            {
                ctx.Write($"UPDATE {table} SET {sets}");
            }

            VisitWheres(ctx, query);
        }

        /// <summary>Resolves a joined UPDATE or DELETE target, preferring the table alias when available.</summary>
        protected virtual string GetJoinTargetTable(AbstractFrom fromClause, string table)
        {
            if (fromClause is FromClause from)
            {
                var (_, alias) = SplitAlias(from.Table);
                if (!string.IsNullOrEmpty(alias))
                {
                    return WrapValue(alias);
                }

                var tableName = from.Table;
                if (tableName.Contains('.'))
                {
                    tableName = tableName.Substring(tableName.LastIndexOf('.') + 1);
                }

                return WrapValue(tableName);
            }

            if (!string.IsNullOrEmpty(fromClause.Alias))
            {
                return WrapValue(fromClause.Alias);
            }

            if (fromClause is RawFromClause raw)
            {
                var (_, alias) = SplitAlias(raw.Expression);
                if (!string.IsNullOrEmpty(alias))
                {
                    var cleanAlias = alias.Trim().Trim('[', ']', '"', '`');
                    return WrapValue(cleanAlias);
                }
            }

            return table;
        }

        /// <summary>Resolves the target table and selects the insert visitor for values or a source query.</summary>
        public virtual void VisitInsertQuery(CompileContext ctx, Query query)
        {
            var fromClause = query.FromClauses.ForEngineOrDefault(EngineCode);
            if (fromClause is null)
                throw new InvalidOperationException("No table set to insert");

            string table = null;
            if (fromClause is FromClause fromClauseCast)
                table = Wrap(fromClauseCast.Table);
            if (fromClause is RawFromClause rawFromClause)
            {
                table = WrapIdentifiers(rawFromClause.Expression);
                ctx.Bindings.AddRange(rawFromClause.Bindings);
            }

            if (table is null)
                throw new InvalidOperationException("Invalid table expression");

            var inserts = query.InsertClauses.ForEngine(EngineCode).ToList();
            if (inserts[0] is InsertQueryClause insertQueryClause)
                VisitInsertQueryClause(ctx, table, insertQueryClause);
            else
                VisitValueInsertClauses(ctx, table, inserts.Cast<InsertClause>());
        }

        /// <summary>Writes an INSERT with a SELECT as its row source.</summary>
        public virtual void VisitInsertQueryClause(
            CompileContext ctx, string table, InsertQueryClause clause)
        {
            string columns = GetInsertColumnsList(clause.Columns);

            ctx.Write($"{SingleInsertStartClause} {table}{columns} ");
            CompileSubQuery(ctx, clause.Query);
        }

        /// <summary>Writes a VALUES insert and appends the ID query when requested for a single row.</summary>
        public virtual void VisitValueInsertClauses(
            CompileContext ctx, string table, IEnumerable<InsertClause> insertClauses)
        {
            var list = insertClauses.ToList();
            bool isMultiValueInsert = list.Skip(1).Any();

            var insertInto = isMultiValueInsert ? MultiInsertStartClause : SingleInsertStartClause;

            var firstInsert = list.First();
            string columns = GetInsertColumnsList(firstInsert.Columns);
            var values = string.Join(", ", Parameterize(ctx, firstInsert.Values));

            ctx.Write($"{insertInto} {table}{columns} VALUES ({values})");

            if (isMultiValueInsert)
            {
                VisitRemainingInsertClauses(ctx, table, list);
                return;
            }

            if (firstInsert.ReturnId && !string.IsNullOrEmpty(LastId))
            {
                ctx.Write(";" + LastId);
            }
        }

        /// <summary>Appends the value tuples after the first row of a multi-row insert.</summary>
        public virtual void VisitRemainingInsertClauses(CompileContext ctx, string table, IEnumerable<InsertClause> inserts)
        {
            foreach (var insert in inserts.Skip(1))
            {
                string values = string.Join(", ", Parameterize(ctx, insert.Values));
                ctx.Write($", ({values})");
            }
        }

        /// <summary>Writes the WITH clause, including nested common table expressions.</summary>
        public virtual void VisitCteQuery(CompileContext ctx, Query query)
        {
            var cteFinder = new CteFinder(query, EngineCode);
            var cteSearchResult = cteFinder.Find();

            ctx.Write("WITH ");

            for (var i = 0; i < cteSearchResult.Count; i++)
            {
                if (i > 0)
                {
                    ctx.Write(",\n");
                }
                VisitCte(ctx, cteSearchResult[i]);
            }

            ctx.Write("\n");
        }

        /// <summary>Writes one named common table expression from raw SQL, a query or inline rows.</summary>
        public virtual void VisitCte(CompileContext ctx, AbstractFrom cte)
        {
            if (cte == null) return;

            if (cte is RawFromClause raw)
            {
                ctx.Bindings.AddRange(raw.Bindings);
                ctx.Write($"{WrapValue(raw.Alias)} AS ({WrapIdentifiers(raw.Expression)})");
            }
            else if (cte is QueryFromClause queryFromClause)
            {
                ctx.Write($"{WrapValue(queryFromClause.Alias)} AS (");
                CompileSubQuery(ctx, queryFromClause.Query);
                ctx.Write(")");
            }
            else if (cte is AdHocTableFromClause adHoc)
            {
                ctx.Write($"{WrapValue(adHoc.Alias)} AS (");
                VisitAdHocTableFromClause(ctx, adHoc);
                ctx.Write(")");
            }
        }

        // ==========================================
        // Visitor Methods: Select Clauses & Elements
        // ==========================================

        /// <summary>Writes the SELECT prefix and the expressions in its projection.</summary>
        public virtual void VisitColumns(CompileContext ctx, Query query)
        {
            VisitSelectPrefix(ctx, query);
            VisitColumnExpressions(ctx, query);
        }

        /// <summary>Writes SELECT and any DISTINCT modifier that applies to the whole projection.</summary>
        public virtual void VisitSelectPrefix(CompileContext ctx, Query query)
        {
            var aggregate = query.AggregateClauses.ForEngineOrDefault(EngineCode);
            if (aggregate != null)
            {
                ctx.Write("SELECT ");
                return;
            }

            var distinct = query.IsDistinct ? "DISTINCT " : "";
            ctx.Write($"SELECT {distinct}");
        }

        /// <summary>Writes the aggregate or selected expressions, defaulting to <c>*</c> for an empty select list.</summary>
        public virtual void VisitColumnExpressions(CompileContext ctx, Query query)
        {
            var aggregate = query.AggregateClauses.ForEngineOrDefault(EngineCode);
            if (aggregate != null)
            {
                if (aggregate.Columns.Count == 1)
                {
                    ctx.Write(aggregate.Type.ToUpperInvariant()).Write("(");
                    if (query.IsDistinct)
                    {
                        ctx.Write("DISTINCT ");
                    }
                    VisitColumn(ctx, new Column { Name = aggregate.Columns[0] });
                    ctx.Write($") {ColumnAsKeyword}").Write(WrapValue(aggregate.Type));
                    return;
                }

                ctx.Write("1");
                return;
            }

            var selectClauses = query.SelectClauses.ForEngine(EngineCode).ToList();
            if (!selectClauses.Any())
            {
                ctx.Write("*");
                return;
            }

            for (var i = 0; i < selectClauses.Count; i++)
            {
                if (i > 0) ctx.Write(", ");
                VisitColumn(ctx, selectClauses[i]);
            }
        }

        /// <summary>Dispatches a column to the visitor for its expression type.</summary>
        public virtual void VisitColumn(CompileContext ctx, AbstractColumn column)
        {
            switch (column)
            {
                case RawColumn raw:
                    VisitRawColumn(ctx, raw);
                    break;
                case QueryColumn queryColumn:
                    VisitQueryColumn(ctx, queryColumn);
                    break;
                case AggregatedColumn aggregatedColumn:
                    VisitAggregatedColumn(ctx, aggregatedColumn);
                    break;
                case Column col:
                    VisitBasicColumn(ctx, col);
                    break;
                default:
                    throw InvalidClauseException("Column", column);
            }
        }

        /// <summary>Writes a quoted column name with any qualifiers and alias.</summary>
        public virtual void VisitBasicColumn(CompileContext ctx, Column column)
        {
            ctx.Write(Wrap(column.Name));
        }

        /// <summary>Writes a raw column expression with dialect-specific delimiters and collects its bindings.</summary>
        public virtual void VisitRawColumn(CompileContext ctx, RawColumn raw)
        {
            ctx.Bindings.AddRange(raw.Bindings);
            ctx.Write(WrapIdentifiers(raw.Expression));
        }

        /// <summary>Writes a parenthesized SELECT as a column, followed by its optional alias.</summary>
        public virtual void VisitQueryColumn(CompileContext ctx, QueryColumn queryColumn)
        {
            ctx.Write("(");
            CompileSubQuery(ctx, queryColumn.Query);
            ctx.Write(")");

            if (!string.IsNullOrWhiteSpace(queryColumn.Query.QueryAlias))
            {
                ctx.Write($" {ColumnAsKeyword}").Write(WrapValue(queryColumn.Query.QueryAlias));
            }
        }

        /// <summary>Writes an aggregate with its optional filter and alias.</summary>
        public virtual void VisitAggregatedColumn(CompileContext ctx, AggregatedColumn aggregatedColumn)
        {
            string agg = aggregatedColumn.Aggregate.ToUpperInvariant();

            var tempCtx = new CompileContext(ctx);
            VisitColumn(tempCtx, aggregatedColumn.Column);
            ctx.Bindings.AddRange(tempCtx.Bindings);

            var (col, alias) = SplitAlias(tempCtx.Buffer.ToString());
            alias = string.IsNullOrEmpty(alias) ? "" : $" {ColumnAsKeyword}{alias}";

            var filterCtx = new CompileContext(ctx);
            VisitFilterConditions(filterCtx, aggregatedColumn);

            if (filterCtx.Buffer.Length == 0)
            {
                ctx.Write($"{agg}({col}){alias}");
                return;
            }

            ctx.Bindings.AddRange(filterCtx.Bindings);

            if (SupportsFilterClause)
            {
                ctx.Write($"{agg}({col}) FILTER (WHERE {filterCtx.Buffer}){alias}");
            }
            else
            {
                ctx.Write($"{agg}(CASE WHEN {filterCtx.Buffer} THEN {col} END){alias}");
            }
        }

        /// <summary>Writes the predicates from an aggregate filter without a WHERE keyword.</summary>
        public virtual void VisitFilterConditions(CompileContext ctx, AggregatedColumn aggregatedColumn)
        {
            if (aggregatedColumn.Filter == null)
            {
                return;
            }

            var wheres = aggregatedColumn.Filter.Wheres.Clauses
                .ForEngine(EngineCode)
                .Cast<AbstractCondition>()
                .ToList();

            VisitConditions(ctx, wheres);
        }

        /// <summary>Writes FROM and the table expression if this engine has a source.</summary>
        public virtual void VisitFrom(CompileContext ctx, Query query)
        {
            var from = query.FromClauses.ForEngineOrDefault(EngineCode);
            if (from != null)
            {
                ctx.EnsureSpace().Write("FROM ");
                VisitTableExpression(ctx, from);
            }
        }

        /// <summary>Dispatches a table name, raw expression, derived table or inline row set to its visitor.</summary>
        public virtual void VisitTableExpression(CompileContext ctx, AbstractFrom from)
        {
            switch (from)
            {
                case RawFromClause raw:
                    VisitRawFromClause(ctx, raw);
                    break;
                case QueryFromClause queryFromClause:
                    VisitQueryFromClause(ctx, queryFromClause);
                    break;
                case FromClause fromClause:
                    VisitFromClause(ctx, fromClause);
                    break;
                case AdHocTableFromClause adHoc:
                    VisitAdHocTableFromClause(ctx, adHoc);
                    break;
                default:
                    throw InvalidClauseException("TableExpression", from);
            }
        }

        /// <summary>Writes a quoted table name with any qualifiers and alias.</summary>
        public virtual void VisitFromClause(CompileContext ctx, FromClause fromClause)
        {
            ctx.Write(Wrap(fromClause.Table));
        }

        /// <summary>Writes a raw table expression with dialect-specific delimiters and collects its bindings.</summary>
        public virtual void VisitRawFromClause(CompileContext ctx, RawFromClause raw)
        {
            ctx.Bindings.AddRange(raw.Bindings);
            ctx.Write(WrapIdentifiers(raw.Expression));
        }

        /// <summary>Writes a derived table as a parenthesized SELECT with an optional alias.</summary>
        public virtual void VisitQueryFromClause(CompileContext ctx, QueryFromClause queryFromClause)
        {
            var fromQuery = queryFromClause.Query;
            var alias = string.IsNullOrEmpty(fromQuery.QueryAlias) ? "" : $" {TableAsKeyword}" + WrapValue(fromQuery.QueryAlias);
            ctx.Write("(");
            CompileSubQuery(ctx, fromQuery);
            ctx.Write(")").Write(alias);
        }

        /// <summary>Writes inline rows as parameterized SELECT statements joined by UNION ALL.</summary>
        public virtual void VisitAdHocTableFromClause(CompileContext ctx, AdHocTableFromClause adHoc)
        {
            var row = "SELECT " + string.Join(", ", adHoc.Columns.Select(col => $"{parameterPlaceholder} AS {Wrap(col)}"));

            var fromTable = SingleRowDummyTableName;
            if (fromTable != null)
            {
                row += $" FROM {fromTable}";
            }

            var rows = string.Join(" UNION ALL ", Enumerable.Repeat(row, adHoc.Values.Count / adHoc.Columns.Count));
            ctx.Bindings.AddRange(adHoc.Values);
            ctx.Write(rows);
        }

        /// <summary>Writes the joins that apply to this engine in query order.</summary>
        public virtual void VisitJoins(CompileContext ctx, Query query)
        {
            var joins = query.Joins.ForEngine(EngineCode).ToList();
            if (!joins.Any()) return;

            ctx.EnsureSpace();
            for (var i = 0; i < joins.Count; i++)
            {
                if (i > 0)
                {
                    ctx.Write("\n");
                }
                else if (ctx.Buffer.Length > 0 && ctx.Buffer[ctx.Buffer.Length - 1] == ' ')
                {
                    ctx.Write("\n");
                }
                VisitJoin(ctx, joins[i].Join);
            }
        }

        /// <summary>Writes the join type, table expression and any ON conditions.</summary>
        public virtual void VisitJoin(CompileContext ctx, Join join, bool isNested = false)
        {
            var from = join.FromClause;
            var conditions = join.Conditions.GetConditions(EngineCode);

            ctx.Write(join.Type).Write(" ");
            VisitTableExpression(ctx, from);

            if (conditions.Any())
            {
                ctx.Write(" ON ");
                VisitConditions(ctx, conditions);
            }
        }

        /// <summary>Writes WHERE if any row predicates produce SQL.</summary>
        public virtual void VisitWheres(CompileContext ctx, Query query) =>
            VisitConditionsClause(ctx, "WHERE", query.Wheres);

        /// <summary>Writes HAVING if any group predicates produce SQL.</summary>
        public virtual void VisitHaving(CompileContext ctx, Query query) =>
            VisitConditionsClause(ctx, "HAVING", query.Havings);

        /// <summary>Writes the clause keyword and predicates, omitting the keyword if no predicate produces SQL.</summary>
        protected virtual void VisitConditionsClause(CompileContext ctx, string keyword, ConditionGroup group)
        {
            if (!group.HasConditions(EngineCode))
            {
                return;
            }

            var before = ctx.Buffer.Length;
            ctx.EnsureSpace();
            ctx.Write(keyword).Write(" ");
            var beforeConds = ctx.Buffer.Length;

            var conditions = group.Clauses
                .ForEngine(EngineCode)
                .Cast<AbstractCondition>()
                .ToList();

            VisitConditions(ctx, conditions);

            if (ctx.Buffer.Length == beforeConds)
            {
                ctx.Buffer.Length = before;
            }
        }

        /// <summary>Writes GROUP BY with the grouping expressions for this engine.</summary>
        public virtual void VisitGroups(CompileContext ctx, Query query)
        {
            var columns = query.GroupByClauses.ForEngine(EngineCode).ToList();
            if (!columns.Any())
            {
                return;
            }

            ctx.EnsureSpace().Write("GROUP BY ");
            for (var i = 0; i < columns.Count; i++)
            {
                if (i > 0) ctx.Write(", ");
                VisitColumn(ctx, columns[i]);
            }
        }

        /// <summary>Writes ORDER BY for named columns, raw expressions and random ordering.</summary>
        public virtual void VisitOrders(CompileContext ctx, Query query)
        {
            var columns = query.OrderByClauses.ForEngine(EngineCode).ToList();
            if (!columns.Any())
            {
                return;
            }

            ctx.EnsureSpace().Write("ORDER BY ");
            for (var i = 0; i < columns.Count; i++)
            {
                if (i > 0) ctx.Write(", ");
                var x = columns[i];
                if (x is RawOrderBy raw)
                {
                    ctx.Bindings.AddRange(raw.Bindings);
                    ctx.Write(WrapIdentifiers(raw.Expression));
                }
                else if (x is OrderBy orderBy)
                {
                    var direction = orderBy.Ascending ? "" : " DESC";
                    ctx.Write(Wrap(orderBy.Column)).Write(direction);
                }
                else if (x is OrderByRandom random)
                {
                    VisitOrderByRandom(ctx, random);
                }
            }
        }

        /// <summary>Writes the dialect's random sort expression with the requested seed where supported.</summary>
        public virtual void VisitOrderByRandom(CompileContext ctx, OrderByRandom random)
        {
            ctx.Write(CompileRandom(random.Seed));
        }

        /// <summary>Writes LIMIT and OFFSET for the requested page and records their bindings.</summary>
        public virtual void VisitLimit(CompileContext ctx, Query query)
        {
            var limit = query.GetLimit(EngineCode);
            var offset = query.GetOffset(EngineCode);

            if (limit == 0 && offset == 0)
            {
                return;
            }

            ctx.EnsureSpace();

            if (offset == 0)
            {
                ctx.Bindings.Add(limit);
                ctx.Write($"LIMIT {parameterPlaceholder}");
                return;
            }

            if (limit == 0)
            {
                ctx.Bindings.Add(offset);
                ctx.Write($"OFFSET {parameterPlaceholder}");
                return;
            }

            ctx.Bindings.Add(limit);
            ctx.Bindings.Add(offset);
            ctx.Write($"LIMIT {parameterPlaceholder} OFFSET {parameterPlaceholder}");
        }

        /// <summary>Appends set operations and their queries or raw SQL fragments in order.</summary>
        public virtual void VisitUnions(CompileContext ctx, Query query)
        {
            var clauses = query.CombineClauses.ForEngine(EngineCode).ToList();
            if (!clauses.Any())
            {
                return;
            }

            foreach (var clause in clauses)
            {
                ctx.EnsureSpace();
                if (clause is Combine combineClause)
                {
                    var combineOperator = combineClause.Operation.ToUpperInvariant() + " " + (combineClause.All ? "ALL " : "");
                    ctx.Write(combineOperator);
                    CompileSubQuery(ctx, combineClause.Query);
                }
                else if (clause is RawCombine rawCombine)
                {
                    ctx.Bindings.AddRange(rawCombine.Bindings);
                    ctx.Write(WrapIdentifiers(rawCombine.Expression));
                }
            }
        }

        // ==========================================
        // Backward Compatibility Wrappers
        // ==========================================

        /// <summary>Returns the context unchanged for compatibility. The SELECT visitor does not call this method.</summary>
        protected virtual CompileContext OnBeforeSelect(CompileContext ctx) => ctx;

        /// <summary>Returns the pagination suffix or null, retaining any new bindings and restoring the SQL buffer.</summary>
        public virtual string CompileLimit(CompileContext ctx)
        {
            var prevLen = ctx.Buffer.Length;
            VisitLimit(ctx, ctx.Query);
            if (ctx.Buffer.Length > prevLen)
            {
                var result = ctx.Buffer.ToString(prevLen, ctx.Buffer.Length - prevLen).Trim();
                ctx.Buffer.Length = prevLen;
                return result;
            }
            return null;
        }

        /// <summary>Returns the ORDER BY clause or null, retaining any new bindings and restoring the SQL buffer.</summary>
        public virtual string CompileOrders(CompileContext ctx)
        {
            var prevLen = ctx.Buffer.Length;
            VisitOrders(ctx, ctx.Query);
            if (ctx.Buffer.Length > prevLen)
            {
                var result = ctx.Buffer.ToString(prevLen, ctx.Buffer.Length - prevLen).Trim();
                ctx.Buffer.Length = prevLen;
                return result;
            }
            return null;
        }

        // ==========================================
        // Helper / Formatting Methods
        // ==========================================

        /// <summary>Formats quoted insert columns in parentheses, or returns an empty string for no columns.</summary>
        protected string GetInsertColumnsList(List<string> columnList)
        {
            var columns = "";
            if (columnList.Any())
                columns = $" ({string.Join(", ", WrapArray(columnList))})";

            return columns;
        }

        /// <summary>Returns the random ordering expression. The default <c>RANDOM()</c> ignores the seed.</summary>
        public virtual string CompileRandom(int? seed)
        {
            return "RANDOM()";
        }

        /// <summary>Wraps a SQL expression in LOWER without quoting or binding it.</summary>
        public virtual string CompileLower(string value)
        {
            return $"LOWER({value})";
        }

        /// <summary>Wraps a SQL expression in UPPER without quoting or binding it.</summary>
        public virtual string CompileUpper(string value)
        {
            return $"UPPER({value})";
        }

        /// <summary>Returns the SQL expression for Boolean true.</summary>
        public virtual string CompileTrue()
        {
            return "true";
        }

        /// <summary>Returns the SQL expression for Boolean false.</summary>
        public virtual string CompileFalse()
        {
            return "false";
        }

        private InvalidCastException InvalidClauseException(string section, AbstractClause clause)
        {
            return new InvalidCastException($"Invalid type \"{clause.GetType().Name}\" provided for the \"{section}\" clause.");
        }

        /// <summary>Returns the lowercase operator or throws if it is absent from both operator sets.</summary>
        protected string checkOperator(string op)
        {
            op = op.ToLowerInvariant();

            var valid = operators.Contains(op) || userOperators.Contains(op);

            if (!valid)
            {
                throw new InvalidOperationException($"The operator '{op}' cannot be used. Please consider white listing it before using it.");
            }

            return op;
        }

        /// <summary>Quotes each part of a qualified identifier and any explicit AS alias.</summary>
        public virtual string Wrap(string value)
        {
            if (value.ToLowerInvariant().Contains(" as "))
            {
                var (before, after) = SplitAlias(value);

                return Wrap(before) + $" {ColumnAsKeyword}" + WrapValue(after);
            }

            if (value.Contains("."))
            {
                return string.Join(".", value.Split('.').Select((x, index) =>
                {
                    return WrapValue(x);
                }));
            }

            return WrapValue(value);
        }

        /// <summary>Splits at the last case-insensitive <c> AS </c> separator, returning a null alias if absent.</summary>
        public virtual (string, string) SplitAlias(string value)
        {
            var index = value.LastIndexOf(" as ", StringComparison.OrdinalIgnoreCase);

            if (index > 0)
            {
                var before = value.Substring(0, index);
                var after = value.Substring(index + 4);
                return (before, after);
            }

            return (value, null);
        }

        /// <summary>Quotes one identifier, doubling embedded closing delimiters and preserving <c>*</c>.</summary>
        public virtual string WrapValue(string value)
        {
            if (value == "*") return value;

            var opening = this.OpeningIdentifier;
            var closing = this.ClosingIdentifier;

            if (string.IsNullOrWhiteSpace(opening) && string.IsNullOrWhiteSpace(closing)) return value;

            return opening + value.Replace(closing, closing + closing) + closing;
        }

        /// <summary>Resolves a variable or unwraps an unsafe literal without adding a binding.</summary>
        public virtual object Resolve(CompileContext ctx, object parameter)
        {
            if (parameter is UnsafeLiteral literal)
            {
                return literal.Value;
            }

            if (parameter is Variable variable)
            {
                var value = ctx.FindVariable(variable.Name);
                return value;
            }

            return parameter;
        }

        /// <summary>Binds a value or resolved variable and returns its placeholder. Unsafe literals pass through as SQL.</summary>
        public virtual string Parameter(CompileContext ctx, object parameter)
        {
            if (parameter is UnsafeLiteral literal)
            {
                return literal.Value;
            }

            if (parameter is Variable variable)
            {
                var value = ctx.FindVariable(variable.Name);
                ctx.Bindings.Add(value);
                return parameterPlaceholder;
            }

            ctx.Bindings.Add(parameter);
            return parameterPlaceholder;
        }

        /// <summary>Formats values as a comma-separated SQL list, collecting bindings in input order.</summary>
        public virtual string Parameterize<T>(CompileContext ctx, IEnumerable<T> values)
        {
            return string.Join(", ", values.Select(x => Parameter(ctx, x)));
        }

        /// <summary>Quotes each identifier in the list, preserving its position.</summary>
        public virtual List<string> WrapArray(List<string> values)
        {
            return values.Select(x => Wrap(x)).ToList();
        }

        /// <summary>Replaces unescaped braces and square brackets in raw SQL with this dialect's identifier delimiters.</summary>
        public virtual string WrapIdentifiers(string input)
        {
            return input
                .ReplaceIdentifierUnlessEscaped(this.EscapeCharacter, "{", this.OpeningIdentifier)
                .ReplaceIdentifierUnlessEscaped(this.EscapeCharacter, "}", this.ClosingIdentifier)
                .ReplaceIdentifierUnlessEscaped(this.EscapeCharacter, "[", this.OpeningIdentifier)
                .ReplaceIdentifierUnlessEscaped(this.EscapeCharacter, "]", this.ClosingIdentifier);
        }
    }
}
