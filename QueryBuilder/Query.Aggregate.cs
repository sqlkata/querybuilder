using System.Collections.Generic;
using System.Linq;

namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Replaces all aggregate clauses with one for the current engine and switches this query to aggregate mode.</summary>
        /// <param name="type">A trusted SQL aggregate function name.</param>
        /// <param name="columns">The columns to aggregate, or null for an empty column list.</param>
        /// <returns>This query.</returns>
        public Query AsAggregate(string type, string[] columns = null)
        {

            Method = "aggregate";

            AggregateClauses.Clear();
            AggregateClauses.Add(new AggregateClause
            {
                Type = type,
                Columns = columns?.ToList() ?? [],
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Replaces the current aggregate with a count.</summary>
        /// <param name="columns">The columns to count. Null or an empty array requests <c>COUNT(*)</c>.</param>
        /// <returns>This query.</returns>
        public Query AsCount(string[] columns = null)
        {
            var cols = columns?.ToList() ?? [];

            if (cols.Count == 0)
            {
                cols.Add("*");
            }

            return AsAggregate("count", [.. cols]);
        }

        /// <summary>Configures this query to calculate the average of a column.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <returns>This query.</returns>
        public Query AsAvg(string column)
        {
            return AsAggregate("avg", [column]);
        }
        /// <summary>Configures this query to calculate the average of a column.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <returns>This query.</returns>
        public Query AsAverage(string column)
        {
            return AsAvg(column);
        }

        /// <summary>Configures this query to calculate the sum of a column.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <returns>This query.</returns>
        public Query AsSum(string column)
        {
            return AsAggregate("sum", [column]);
        }

        /// <summary>Configures this query to calculate the maximum of a column.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <returns>This query.</returns>
        public Query AsMax(string column)
        {
            return AsAggregate("max", [column]);
        }

        /// <summary>Configures this query to calculate the minimum of a column.</summary>
        /// <param name="column">The column to aggregate.</param>
        /// <returns>This query.</returns>
        public Query AsMin(string column)
        {
            return AsAggregate("min", [column]);
        }
    }
}
