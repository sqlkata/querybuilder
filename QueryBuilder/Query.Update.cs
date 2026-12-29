using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Configures an update from object properties. Key properties also add WHERE conditions.</summary>
        /// <remarks>Key columns remain in the assignments. Without a filter, the update targets every row.</remarks>
        /// <param name="data">An object whose properties supply the values. Column names honor column mappings and ignored properties are skipped.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The object has no mapped properties.</exception>
        public Query AsUpdate(object data)
        {
            var dictionary = BuildKeyValuePairsFromObject(data, considerKeys: true);

            return AsUpdate(dictionary);
        }

        /// <summary>Configures this query to update columns with corresponding values.</summary>
        /// <param name="columns">The destination columns in value order.</param>
        /// <param name="values">One new value per column.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either sequence is null or empty, or their lengths differ.</exception>
        public Query AsUpdate(IEnumerable<string> columns, IEnumerable<object> values)
        {
            if ((columns?.Any() ?? false) == false || (values?.Any() ?? false) == false)
            {
                throw new InvalidOperationException($"{columns} and {values} cannot be null or empty");
            }

            if (columns.Count() != values.Count())
            {
                throw new InvalidOperationException($"{columns} count should be equal to {values} count");
            }

            Method = "update";

            UpdateClauses.ClearForEngine(EngineScope);
            UpdateClauses.Add(new InsertClause
            {
                Columns = columns.ToList(),
                Values = values.ToList(),
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Configures this query to update the named columns.</summary>
        /// <param name="values">Column names paired with their new values.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The sequence is null or empty.</exception>
        public Query AsUpdate(IEnumerable<KeyValuePair<string, object>> values)
        {
            if (values == null || values.Any() == false)
            {
                throw new InvalidOperationException($"{values} cannot be null or empty");
            }

            Method = "update";

            UpdateClauses.ClearForEngine(EngineScope);
            UpdateClauses.Add(new InsertClause
            {
                Columns = values.Select(x => x.Key).ToList(),
                Values = values.Select(x => x.Value).ToList(),
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Replaces the update for this scope with an addition to a column.</summary>
        /// <param name="column">The column to increment.</param>
        /// <param name="value">The amount to add, defaulting to one.</param>
        /// <returns>This query.</returns>
        public Query AsIncrement(string column, int value = 1)
        {
            Method = "update";
            return AddOrReplace(UpdateClauses, new IncrementClause
            {
                Column = column,
                Value = value
            });
        }

        /// <summary>Replaces the update for this scope with a subtraction from a column.</summary>
        /// <param name="column">The column to decrement.</param>
        /// <param name="value">The amount to subtract, defaulting to one.</param>
        /// <returns>This query.</returns>
        public Query AsDecrement(string column, int value = 1)
        {
            return AsIncrement(column, -value);
        }
    }
}
