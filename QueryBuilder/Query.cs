using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SqlKata
{
    /// <summary>Builds a SQL statement. Fluent clause methods modify this query in place.</summary>
    public partial class Query
    {
        private ConditionGroup _wheres;
        /// <summary>Gets or sets the WHERE conditions that filter rows before grouping.</summary>
        public ConditionGroup Wheres
        {
            get => _wheres;
            set
            {
                _wheres = value;
                if (_wheres != null)
                {
                    _wheres.OnGetOr = () => Havings?.SetOr(false);
                    _wheres.OnGetNot = () => Havings?.SetNot(false);
                }
            }
        }

        private ConditionGroup _havings;
        /// <summary>Gets or sets the HAVING conditions that filter groups.</summary>
        public ConditionGroup Havings
        {
            get => _havings;
            set
            {
                _havings = value;
                if (_havings != null)
                {
                    _havings.OnGetOr = () => Wheres?.SetOr(false);
                    _havings.OnGetNot = () => Wheres?.SetNot(false);
                }
            }
        }

        /// <summary>Gets or sets the joins in the order they were added.</summary>
        public List<BaseJoin> Joins { get; set; } = [];
        /// <summary>Gets or sets the default and engine-specific FROM sources.</summary>
        public List<AbstractFrom> FromClauses { get; set; } = [];
        /// <summary>Gets or sets the columns and expressions in the SELECT list.</summary>
        public List<AbstractColumn> SelectClauses { get; set; } = [];
        /// <summary>Gets or sets the common table expressions in the WITH clause.</summary>
        public List<AbstractFrom> CteClauses { get; set; } = [];
        /// <summary>Gets or sets the sort expressions in order of precedence.</summary>
        public List<AbstractOrderBy> OrderByClauses { get; set; } = [];
        /// <summary>Gets or sets the expressions used to group rows.</summary>
        public List<AbstractColumn> GroupByClauses { get; set; } = [];
        /// <summary>Gets or sets the row limits for the default and engine-specific scopes.</summary>
        public List<LimitClause> LimitClauses { get; set; } = [];
        /// <summary>Gets or sets the numbers of rows to skip for each engine scope.</summary>
        public List<OffsetClause> OffsetClauses { get; set; } = [];
        /// <summary>Gets or sets the aggregate operations used for aggregate queries.</summary>
        public List<AggregateClause> AggregateClauses { get; set; } = [];
        /// <summary>Gets or sets the set operations appended to the SELECT statement.</summary>
        public List<AbstractCombine> CombineClauses { get; set; } = [];
        /// <summary>Gets or sets the rows or source queries for an INSERT statement.</summary>
        public List<AbstractInsertClause> InsertClauses { get; set; } = [];
        /// <summary>Gets or sets the assignments or arithmetic changes for an UPDATE statement.</summary>
        public List<AbstractClause> UpdateClauses { get; set; } = [];

        private string _engineScope = null;
        /// <summary>Gets or sets the engine for subsequent clauses and both condition groups. Null selects the shared scope.</summary>
        public string EngineScope
        {
            get => _engineScope;
            set
            {
                _engineScope = value;
                if (Wheres != null) Wheres.EngineScope = value;
                if (Havings != null) Havings.EngineScope = value;
            }
        }

        /// <summary>Sets the engine scope of this query and its condition groups.</summary>
        /// <param name="engine">The engine code, or null for clauses shared by all engines.</param>
        /// <returns>This query.</returns>
        public Query SetEngineScope(string engine)
        {
            this.EngineScope = engine;
            return this;
        }


        private string comment;

        /// <summary>Gets or sets whether the query requests distinct results.</summary>
        public bool IsDistinct { get; set; } = false;
        /// <summary>Gets or sets the alias used when embedding this query in another statement.</summary>
        public string QueryAlias { get; set; }
        /// <summary>Gets or sets the operation to compile, initially <c>select</c>.</summary>
        public string Method { get; set; } = "select";
        /// <summary>The related queries to load with the results.</summary>
        public List<Include> Includes = [];
        /// <summary>Named values available for variable references in this query.</summary>
        public Dictionary<string, object> Variables = [];

        /// <summary>Initializes a SELECT query without a source table.</summary>
        public Query()
        {
            Wheres = new ConditionGroup();
            Havings = new ConditionGroup();
        }

        /// <summary>Initializes a SELECT query for a table.</summary>
        /// <param name="table">The source table, optionally with an alias.</param>
        /// <param name="comment">An optional comment to store on the query.</param>
        public Query(string table, string comment = null) : this()
        {
            From(table);
            Comment(comment);
        }

        /// <summary>Replaces the clause lists and condition groups with clones of the source clauses.</summary>
        /// <param name="source">The query to copy clauses from. Its method, alias, variables and includes are not copied.</param>
        /// <returns>This query.</returns>
        public Query CopyClausesFrom(Query source)
        {
            this.Wheres = new ConditionGroup { Clauses = source.Wheres.Clauses.Select(x => x.Clone()).ToList() };
            this.Havings = new ConditionGroup { Clauses = source.Havings.Clauses.Select(x => x.Clone()).ToList() };
            this.Joins = source.Joins.Select(x => (BaseJoin)x.Clone()).ToList();
            this.FromClauses = source.FromClauses.Select(x => (AbstractFrom)x.Clone()).ToList();
            this.SelectClauses = source.SelectClauses.Select(x => (AbstractColumn)x.Clone()).ToList();
            this.CteClauses = source.CteClauses.Select(x => (AbstractFrom)x.Clone()).ToList();
            this.OrderByClauses = source.OrderByClauses.Select(x => (AbstractOrderBy)x.Clone()).ToList();
            this.GroupByClauses = source.GroupByClauses.Select(x => (AbstractColumn)x.Clone()).ToList();
            this.LimitClauses = source.LimitClauses.Select(x => (LimitClause)x.Clone()).ToList();
            this.OffsetClauses = source.OffsetClauses.Select(x => (OffsetClause)x.Clone()).ToList();
            this.AggregateClauses = source.AggregateClauses.Select(x => (AggregateClause)x.Clone()).ToList();
            this.CombineClauses = source.CombineClauses.Select(x => (AbstractCombine)x.Clone()).ToList();
            this.InsertClauses = source.InsertClauses.Select(x => (AbstractInsertClause)x.Clone()).ToList();
            this.UpdateClauses = source.UpdateClauses.Select(x => x.Clone()).ToList();
            return this;
        }

        /// <summary>Copies the query settings, clauses, includes and variable dictionary.</summary>
        /// <returns>A new query that shares the variable values and omits the comment.</returns>
        public virtual Query Clone()
        {
            var clone = new Query();
            clone.CopyClausesFrom(this);
            clone.EngineScope = EngineScope;
            clone.QueryAlias = QueryAlias;
            clone.IsDistinct = IsDistinct;
            clone.Method = Method;
            clone.Includes = Includes.Select(i => i.Clone()).ToList();
            clone.Variables = new Dictionary<string, object>(Variables);
            return clone;
        }

        internal Query AddOrReplace<T>(List<T> list, T clause, string engineCode = null) where T : AbstractClause
        {
            engineCode ??= EngineScope;
            clause.Engine = engineCode;
            var current = list.SingleOrDefault(c => c.Engine == engineCode);
            if (current != null)
                list.Remove(current);
            list.Add(clause);
            return this;
        }

        /// <summary>Connects the next WHERE or HAVING condition to the preceding condition with OR.</summary>
        /// <returns>This query.</returns>
        public Query Or()
        {
            Wheres.Or();
            Havings.Or();
            return this;
        }

        /// <summary>Sets the negation flag for the next WHERE or HAVING condition.</summary>
        /// <param name="flag">True to negate the condition; false to clear pending negation.</param>
        /// <returns>This query.</returns>
        public Query Not(bool flag = true)
        {
            Wheres.Not(flag);
            Havings.Not(flag);
            return this;
        }

        /// <summary>Reads the stored query comment.</summary>
        /// <returns>The comment, or an empty string if none was set.</returns>
        public string GetComment() => comment ?? "";

        /// <summary>Checks for a positive row offset.</summary>
        /// <param name="engineCode">The engine to check, or null to use the current scope.</param>
        /// <returns>True if the engine-specific offset or its shared fallback is positive.</returns>
        public bool HasOffset(string engineCode = null) => GetOffset(engineCode) > 0;

        /// <summary>Checks for a positive row limit.</summary>
        /// <param name="engineCode">The engine to check, or null to use the current scope.</param>
        /// <returns>True if the engine-specific limit or its shared fallback is positive.</returns>
        public bool HasLimit(string engineCode = null) => GetLimit(engineCode) > 0;

        internal long GetOffset(string engineCode = null)
        {
            engineCode ??= EngineScope;
            var offset = OffsetClauses.ForEngineOrDefault(engineCode);

            return offset?.Offset ?? 0;
        }

        internal int GetLimit(string engineCode = null)
        {
            engineCode ??= EngineScope;
            var limit = LimitClauses.ForEngineOrDefault(engineCode);

            return limit?.Limit ?? 0;
        }

        /// <summary>Sets the alias for this query.</summary>
        /// <param name="alias">The name to use when referencing this query as a source.</param>
        /// <returns>This query.</returns>
        public Query As(string alias)
        {
            QueryAlias = alias;
            return this;
        }

        /// <summary>Replaces the stored query comment.</summary>
        /// <param name="comment">The new comment, or null to clear it.</param>
        /// <returns>This query.</returns>
        public Query Comment(string comment)
        {
            this.comment = comment;
            return this;
        }

        /// <summary>Runs a callback on this query in the specified engine scope.</summary>
        /// <remarks>The scope resets to null on normal return. If the callback throws, the reset is skipped.</remarks>
        /// <param name="engine">The engine code, or null for clauses shared by all engines.</param>
        /// <param name="fn">The callback that configures this query.</param>
        /// <returns>The query returned by the callback.</returns>
        public Query For(string engine, Func<Query, Query> fn)
        {
            EngineScope = engine;

            var result = fn.Invoke(this);

            // reset the engine
            EngineScope = null;

            return result;
        }

        /// <summary>Adds a clone of an aliased query as a common table expression.</summary>
        /// <param name="query">The query whose trimmed alias names the expression.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The common table expression name is null, empty or whitespace.</exception>
        public Query With(Query query)
        {
            // Clear query alias and add it to the containing clause
            if (string.IsNullOrWhiteSpace(query.QueryAlias))
            {
                throw new InvalidOperationException("No Alias found for the CTE query");
            }

            query = query.Clone();

            var alias = query.QueryAlias.Trim();

            // clear the query alias
            query.QueryAlias = null;

            CteClauses.Add(new QueryFromClause
            {
                Query = query,
                Alias = alias,
                Engine = EngineScope
            });
            return this;
        }

        /// <summary>Adds a common table expression built from a new query.</summary>
        /// <param name="fn">A callback that returns an aliased query to clone.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The common table expression name is null, empty or whitespace.</exception>
        public Query With(Func<Query, Query> fn)
        {
            return With(fn.Invoke(new Query()));
        }

        /// <summary>Sets the supplied query’s alias, then adds a clone as a common table expression.</summary>
        /// <param name="alias">The common table expression name.</param>
        /// <param name="query">The query whose alias will be overwritten.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The common table expression name is null, empty or whitespace.</exception>
        public Query With(string alias, Query query)
        {
            return With(query.As(alias));
        }

        /// <summary>Names and clones the callback result as a common table expression.</summary>
        /// <param name="alias">The common table expression name.</param>
        /// <param name="fn">A callback that receives a new query and returns the query to alias.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The common table expression name is null, empty or whitespace.</exception>
        public Query With(string alias, Func<Query, Query> fn)
        {
            return With(alias, fn.Invoke(new Query()));
        }

        /// <summary>Adds a common table expression containing the supplied rows.</summary>
        /// <param name="alias">The common table expression name.</param>
        /// <param name="columns">The column names in row order.</param>
        /// <param name="valuesCollection">Rows containing one value per column.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either sequence is null or empty, or a row has the wrong number of values.</exception>
        public Query With(string alias, IEnumerable<string> columns, IEnumerable<IEnumerable<object>> valuesCollection)
        {
            var columnsList = columns?.ToList();
            var valuesCollectionList = valuesCollection?.ToList();

            if ((columnsList?.Count ?? 0) == 0 || (valuesCollectionList?.Count ?? 0) == 0)
            {
                throw new InvalidOperationException("Columns and valuesCollection cannot be null or empty");
            }

            var clause = new AdHocTableFromClause()
            {
                Alias = alias,
                Columns = columnsList,
                Values = new List<object>(),
                Engine = EngineScope
            };

            foreach (var values in valuesCollectionList)
            {
                var valuesList = values.ToList();
                if (columnsList.Count != valuesList.Count)
                {
                    throw new InvalidOperationException("Columns count should be equal to each Values count");
                }

                clause.Values.AddRange(valuesList);
            }

            CteClauses.Add(clause);
            return this;
        }

        /// <summary>Adds a common table expression defined by a SQL fragment.</summary>
        /// <param name="alias">The common table expression name.</param>
        /// <param name="sql">Trusted SQL for the expression body. Pass data separately as bindings.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        public Query WithRaw(string alias, string sql, params object[] bindings)
        {
            CteClauses.Add(new RawFromClause
            {
                Alias = alias,
                Expression = sql,
                Bindings = bindings,
                Engine = EngineScope
            });
            return this;
        }

        /// <summary>Sets the row limit for the current engine scope.</summary>
        /// <param name="value">The maximum number of rows to return.</param>
        /// <returns>This query.</returns>
        public Query Limit(int value)
        {
            return AddOrReplace(LimitClauses, new LimitClause
            {
                Limit = value
            });
        }

        /// <summary>Sets the row offset for the current engine scope.</summary>
        /// <param name="value">The number of rows to skip.</param>
        /// <returns>This query.</returns>
        public Query Offset(long value)
        {
            return AddOrReplace(OffsetClauses, new OffsetClause
            {
                Offset = value
            });
        }

        /// <summary>Sets the row offset for the current engine scope.</summary>
        /// <param name="value">The number of rows to skip.</param>
        /// <returns>This query.</returns>
        public Query Offset(int value)
        {
            return Offset((long)value);
        }

        /// <summary>Sets the row limit for the current engine scope.</summary>
        /// <param name="limit">The maximum number of rows to return.</param>
        /// <returns>This query.</returns>
        public Query Take(int limit)
        {
            return Limit(limit);
        }

        /// <summary>Sets the row offset for the current engine scope.</summary>
        /// <param name="offset">The number of rows to skip.</param>
        /// <returns>This query.</returns>
        public Query Skip(int offset)
        {
            return Offset(offset);
        }

        /// <summary>Sets the offset and limit for a page of results.</summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="perPage">The page size, which defaults to 15 rows.</param>
        /// <returns>This query.</returns>
        public Query ForPage(int page, int perPage = 15)
        {
            return Skip((page - 1) * perPage).Take(perPage);
        }

        /// <summary>Requests distinct results for this query.</summary>
        /// <returns>This query.</returns>
        public Query Distinct()
        {
            IsDistinct = true;
            return this;
        }

        /// <summary>Passes this query to the callback selected by the condition.</summary>
        /// <param name="condition">The value that selects the callback.</param>
        /// <param name="whenTrue">The callback to run when true.</param>
        /// <param name="whenFalse">The optional callback to run when false.</param>
        /// <returns>The callback result, or this query if no callback runs.</returns>
        public Query When(bool condition, Func<Query, Query> whenTrue, Func<Query, Query> whenFalse = null)
        {
            if (condition && whenTrue != null)
            {
                return whenTrue.Invoke(this);
            }

            if (!condition && whenFalse != null)
            {
                return whenFalse.Invoke(this);
            }

            return this;
        }

        /// <summary>Passes this query to a callback when the condition is false.</summary>
        /// <param name="condition">True to skip the callback.</param>
        /// <param name="callback">The callback to run when false.</param>
        /// <returns>The callback result, or this query if no callback runs.</returns>
        public Query WhenNot(bool condition, Func<Query, Query> callback)
        {
            if (!condition)
            {
                return callback.Invoke(this);
            }

            return this;
        }

        /// <summary>Appends ascending sort keys.</summary>
        /// <param name="columns">The column names in order of precedence.</param>
        /// <returns>This query.</returns>
        public Query OrderBy(params string[] columns)
        {
            foreach (var column in columns)
            {
                OrderByClauses.Add(new OrderBy
                {
                    Column = column,
                    Ascending = true,
                    Engine = EngineScope
                });
            }

            return this;
        }

        /// <summary>Appends descending sort keys.</summary>
        /// <param name="columns">The column names in order of precedence.</param>
        /// <returns>This query.</returns>
        public Query OrderByDesc(params string[] columns)
        {
            foreach (var column in columns)
            {
                OrderByClauses.Add(new OrderBy
                {
                    Column = column,
                    Ascending = false,
                    Engine = EngineScope
                });
            }

            return this;
        }

        /// <summary>Appends an expression to the ORDER BY clause.</summary>
        /// <param name="expression">Trusted SQL without the ORDER BY keywords.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        public Query OrderByRaw(string expression, params object[] bindings)
        {
            OrderByClauses.Add(new RawOrderBy
            {
                Expression = expression,
                Bindings = Helper.Flatten(bindings).ToArray(),
                Engine = EngineScope
            });
            return this;
        }

        /// <summary>Appends an unseeded random sort expression.</summary>
        /// <returns>This query.</returns>
        public Query OrderByRandom()
        {
            return OrderByRandom(null);
        }

        /// <summary>Appends a random sort expression.</summary>
        /// <param name="seed">An optional seed for compilers that support seeded ordering.</param>
        /// <returns>This query.</returns>
        public Query OrderByRandom(int? seed)
        {
            OrderByClauses.Add(new OrderByRandom
            {
                Engine = EngineScope,
                Seed = seed,
            });
            return this;
        }

        /// <summary>Appends columns to the GROUP BY clause.</summary>
        /// <param name="columns">The column names that define each group.</param>
        /// <returns>This query.</returns>
        public Query GroupBy(params string[] columns)
        {
            foreach (var column in columns)
            {
                GroupByClauses.Add(new Column
                {
                    Name = column,
                    Engine = EngineScope
                });
            }

            return this;
        }

        /// <summary>Appends an expression to the GROUP BY clause.</summary>
        /// <param name="expression">Trusted SQL without the GROUP BY keywords.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        public Query GroupByRaw(string expression, params object[] bindings)
        {
            GroupByClauses.Add(new RawColumn
            {
                Expression = expression,
                Bindings = bindings,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Creates a query for building a nested statement.</summary>
        /// <returns>A new query without the current clauses.</returns>
        public virtual Query NewQuery()
        {
            return new Query();
        }

        /// <summary>Registers a related row or collection to load with each result.</summary>
        /// <param name="relationName">The result member that receives the related data.</param>
        /// <param name="query">
        /// An executable <c>XQuery</c>, retained by reference. Loading related rows adds a
        /// <c>WhereIn</c> filter to this query. Pass a clone to keep the original reusable.
        /// </param>
        /// <param name="foreignKey">The referencing column on the result for a single row or on the related rows for a collection. Inferred if omitted.</param>
        /// <param name="localKey">The referenced column, defaulting to <c>Id</c>.</param>
        /// <param name="isMany">True to load a collection; false to load one related row.</param>
        /// <returns>This query.</returns>
        public Query Include(string relationName, Query query, string foreignKey = null, string localKey = "Id", bool isMany = false)
        {

            Includes.Add(new Include
            {
                Name = relationName,
                LocalKey = localKey,
                ForeignKey = foreignKey,
                Query = query,
                IsMany = isMany,
            });

            return this;
        }

        /// <summary>Registers a collection of related rows to load with each result.</summary>
        /// <param name="relationName">The result member that receives the related data.</param>
        /// <param name="query">
        /// An executable <c>XQuery</c>, retained by reference. Loading related rows adds a
        /// <c>WhereIn</c> filter to this query. Pass a clone to keep the original reusable.
        /// </param>
        /// <param name="foreignKey">The column on the related rows that references the result, inferred if omitted.</param>
        /// <param name="localKey">The result column referenced by the related rows.</param>
        /// <returns>This query.</returns>
        public Query IncludeMany(string relationName, Query query, string foreignKey = null, string localKey = "Id")
        {
            return Include(relationName, query, foreignKey, localKey, isMany: true);
        }

        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> CacheDictionaryProperties = new ConcurrentDictionary<Type, PropertyInfo[]>();

        /// <summary>Adds a named value to this query.</summary>
        /// <param name="variable">A new variable name.</param>
        /// <param name="value">The value to bind when the variable is referenced.</param>
        /// <returns>This query.</returns>
        /// <exception cref="ArgumentNullException">The variable name is null.</exception>
        /// <exception cref="ArgumentException">The variable name is already defined.</exception>
        public Query Define(string variable, object value)
        {
            Variables.Add(variable, value);

            return this;
        }

        /// <summary>Looks up a variable in this query.</summary>
        /// <param name="variable">The variable name to find.</param>
        /// <returns>The stored value, which may be null.</returns>
        /// <exception cref="ArgumentNullException">The variable name is null.</exception>
        /// <exception cref="Exception">The variable is undefined.</exception>
        public object FindVariable(string variable)
        {
            var found = Variables.ContainsKey(variable);

            if (found)
            {
                return Variables[variable];
            }

            throw new Exception($"Variable '{variable}' not found");
        }

        /// <summary>Maps non-ignored properties to column names and values.</summary>
        /// <param name="data">The object to read.</param>
        /// <param name="considerKeys">True to also add WHERE conditions for key properties.</param>
        /// <returns>The mapped column names and values, including keys.</returns>
        private IEnumerable<KeyValuePair<string, object>> BuildKeyValuePairsFromObject(object data, bool considerKeys = false)
        {
            var dictionary = new Dictionary<string, object>();
            var props = CacheDictionaryProperties.GetOrAdd(data.GetType(), type => type.GetRuntimeProperties().ToArray());

            foreach (var property in props)
            {
                if (property.GetCustomAttribute(typeof(IgnoreAttribute)) != null)
                {
                    continue;
                }

                var value = property.GetValue(data);

                var colAttr = property.GetCustomAttribute(typeof(ColumnAttribute)) as ColumnAttribute;

                var name = colAttr?.Name ?? property.Name;

                dictionary.Add(name, value);

                if (considerKeys && colAttr != null)
                {
                    if ((colAttr as KeyAttribute) != null)
                    {
                        this.Where(name, value);
                    }
                }
            }

            return dictionary;
        }
    }
}
