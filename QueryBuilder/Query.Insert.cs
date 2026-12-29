using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Configures this query to insert one row from object properties.</summary>
        /// <param name="data">An object whose properties supply the values. Column names honor column mappings and ignored properties are skipped.</param>
        /// <param name="returnId">True to request the generated ID where supported.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The object has no mapped properties.</exception>
        public Query AsInsert(object data, bool returnId = false)
        {
            var propertiesKeyValues = BuildKeyValuePairsFromObject(data);

            return AsInsert(propertiesKeyValues, returnId);
        }

        /// <summary>Configures this query to insert one row of ordered values.</summary>
        /// <param name="columns">The destination columns in value order.</param>
        /// <param name="values">One value per destination column.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either sequence is null or empty, or their lengths differ.</exception>
        public Query AsInsert(IEnumerable<string> columns, IEnumerable<object> values)
        {
            var columnsList = columns?.ToList();
            var valuesList = values?.ToList();

            if ((columnsList?.Count ?? 0) == 0 || (valuesList?.Count ?? 0) == 0)
            {
                throw new InvalidOperationException($"{nameof(columns)} and {nameof(values)} cannot be null or empty");
            }

            if (columnsList.Count != valuesList.Count)
            {
                throw new InvalidOperationException($"{nameof(columns)} and {nameof(values)} cannot be null or empty");
            }

            Method = "insert";

            InsertClauses.ClearForEngine(EngineScope);
            InsertClauses.Add(new InsertClause
            {
                Columns = columnsList,
                Values = valuesList,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Configures this query to insert one row of named values.</summary>
        /// <param name="values">Column names paired with their values.</param>
        /// <param name="returnId">True to request the generated ID where supported.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">The sequence is null or empty.</exception>
        public Query AsInsert(IEnumerable<KeyValuePair<string, object>> values, bool returnId = false)
        {
            if (values == null || values.Any() == false)
            {
                throw new InvalidOperationException($"{values} argument cannot be null or empty");
            }

            Method = "insert";

            InsertClauses.ClearForEngine(EngineScope);
            InsertClauses.Add(new InsertClause
            {
                Columns = values.Select(x => x.Key).ToList(),
                Values = values.Select(x => x.Value).ToList(),
                ReturnId = returnId,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Configures this query to insert multiple rows with the same columns.</summary>
        /// <remarks>Rows are added as they are checked. A later invalid row can leave earlier rows on this query.</remarks>
        /// <param name="columns">The destination columns in value order.</param>
        /// <param name="rowsValues">Rows containing one value per column.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either sequence is null or empty, or a row has the wrong number of values.</exception>
        public Query AsInsert(IEnumerable<string> columns, IEnumerable<IEnumerable<object>> rowsValues)
        {
            var columnsList = columns?.ToList();
            var valuesCollectionList = rowsValues?.ToList();

            if ((columnsList?.Count ?? 0) == 0 || (valuesCollectionList?.Count ?? 0) == 0)
            {
                throw new InvalidOperationException($"{nameof(columns)} and {nameof(rowsValues)} cannot be null or empty");
            }

            Method = "insert";

            InsertClauses.ClearForEngine(EngineScope);

            foreach (var values in valuesCollectionList)
            {
                var valuesList = values.ToList();
                if (columnsList.Count != valuesList.Count)
                {
                    throw new InvalidOperationException($"{nameof(columns)} count should be equal to each {nameof(rowsValues)} entry count");
                }

                InsertClauses.Add(new InsertClause
                {
                    Columns = columnsList,
                    Values = valuesList,
                    Engine = EngineScope
                });
            }

            return this;
        }

        /// <summary>Configures this query to insert rows selected by a cloned subquery.</summary>
        /// <param name="columns">The destination columns in the order of the selected expressions.</param>
        /// <param name="query">The source query to clone.</param>
        /// <returns>This query.</returns>
        /// <exception cref="ArgumentNullException">The column sequence is null.</exception>
        public Query AsInsert(IEnumerable<string> columns, Query query)
        {
            Method = "insert";

            InsertClauses.ClearForEngine(EngineScope);
            InsertClauses.Add(new InsertQueryClause
            {
                Columns = columns.ToList(),
                Query = query.Clone(),
                Engine = EngineScope
            });

            return this;
        }
    }
}
