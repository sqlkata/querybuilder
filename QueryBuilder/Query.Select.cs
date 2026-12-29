using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlKata
{
    public partial class Query
    {

        /// <summary>Switches this query to SELECT and appends columns to the projection.</summary>
        /// <param name="columns">Column names, optionally grouped as <c>Users.{Id,Name}</c>.</param>
        /// <returns>This query.</returns>
        public Query Select(params string[] columns)
        {
            return Select(columns.AsEnumerable());
        }

        /// <summary>Switches this query to SELECT and appends columns to the projection.</summary>
        /// <param name="columns">Column names, optionally grouped as <c>Users.{Id,Name}</c>.</param>
        /// <returns>This query.</returns>
        public Query Select(IEnumerable<string> columns)
        {
            Method = "select";

            columns = columns
                .Select(x => Helper.ExpandExpression(x))
                .SelectMany(x => x)
                .ToArray();


            foreach (var column in columns)
            {
                SelectClauses.Add(new Column
                {
                    Name = column,
                    Engine = EngineScope
                });
            }

            return this;
        }

        /// <summary>Switches this query to SELECT and appends a SQL expression.</summary>
        /// <param name="sql">Trusted SQL for the expression. Pass data separately as bindings.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        public Query SelectRaw(string sql, params object[] bindings)
        {
            Method = "select";

            SelectClauses.Add(new RawColumn
            {
                Expression = sql,
                Bindings = bindings,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Appends an aliased scalar subquery to the SELECT list.</summary>
        /// <param name="query">The scalar subquery to clone.</param>
        /// <param name="alias">The result column name assigned to the clone.</param>
        /// <returns>This query.</returns>
        public Query Select(Query query, string alias)
        {
            Method = "select";

            query = query.Clone();

            SelectClauses.Add(new QueryColumn
            {
                Query = query.As(alias),
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Appends an aliased scalar subquery to the SELECT list.</summary>
        /// <param name="callback">A callback that receives a new query and returns the scalar subquery to clone.</param>
        /// <param name="alias">The result column name assigned to the clone.</param>
        /// <returns>This query.</returns>
        public Query Select(Func<Query, Query> callback, string alias)
        {
            return Select(callback.Invoke(NewQuery()), alias);
        }

        /// <summary>Appends an aggregate expression to the SELECT list.</summary>
        /// <param name="aggregate">A trusted SQL aggregate function name.</param>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">A query retained by reference whose WHERE conditions filter only this aggregate.</param>
        /// <returns>This query.</returns>
        public Query SelectAggregate(string aggregate, string column, Query filter = null)
        {
            Method = "select";

            SelectClauses.Add(new AggregatedColumn
            {
                Column = new Column { Name = column },
                Aggregate = aggregate,
                Filter = filter,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Appends an aggregate expression to the SELECT list.</summary>
        /// <param name="aggregate">A trusted SQL aggregate function name.</param>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">An optional callback that builds WHERE conditions on a new query for this aggregate only.</param>
        /// <returns>This query.</returns>
        public Query SelectAggregate(string aggregate, string column, Func<Query, Query> filter)
        {
            if (filter == null)
            {
                return SelectAggregate(aggregate, column);
            }

            return SelectAggregate(aggregate, column, filter.Invoke(NewQuery()));
        }

        /// <summary>Appends a SUM expression to the SELECT list.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">An optional callback that builds WHERE conditions on a new query for this aggregate only.</param>
        /// <returns>This query.</returns>
        public Query SelectSum(string column, Func<Query, Query> filter = null)
        {
            return SelectAggregate("sum", column, filter);
        }

        /// <summary>Appends a COUNT expression to the SELECT list.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">An optional callback that builds WHERE conditions on a new query for this aggregate only.</param>
        /// <returns>This query.</returns>
        public Query SelectCount(string column, Func<Query, Query> filter = null)
        {
            return SelectAggregate("count", column, filter);
        }

        /// <summary>Appends a AVG expression to the SELECT list.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">An optional callback that builds WHERE conditions on a new query for this aggregate only.</param>
        /// <returns>This query.</returns>
        public Query SelectAvg(string column, Func<Query, Query> filter = null)
        {
            return SelectAggregate("avg", column, filter);
        }

        /// <summary>Appends a MIN expression to the SELECT list.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">An optional callback that builds WHERE conditions on a new query for this aggregate only.</param>
        /// <returns>This query.</returns>
        public Query SelectMin(string column, Func<Query, Query> filter = null)
        {
            return SelectAggregate("min", column, filter);
        }

        /// <summary>Appends a MAX expression to the SELECT list.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <param name="filter">An optional callback that builds WHERE conditions on a new query for this aggregate only.</param>
        /// <returns>This query.</returns>
        public Query SelectMax(string column, Func<Query, Query> filter = null)
        {
            return SelectAggregate("max", column, filter);
        }
    }
}
