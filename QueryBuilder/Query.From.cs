using System;

namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Sets the source table for the current engine scope.</summary>
        /// <param name="table">The table name, optionally with an alias.</param>
        /// <returns>This query.</returns>
        public Query From(string table)
        {
            return AddOrReplace(FromClauses, new FromClause
            {
                Table = table,
            });
        }

        /// <summary>Sets a cloned subquery as the source for the current engine scope.</summary>
        /// <param name="query">The query to clone.</param>
        /// <param name="alias">An alias for the clone, or null to keep the existing alias.</param>
        /// <returns>This query.</returns>
        public Query From(Query query, string alias = null)
        {
            query = query.Clone();

            if (alias != null)
            {
                query.As(alias);
            }

            return AddOrReplace(FromClauses, new QueryFromClause
            {
                Query = query
            });
        }

        /// <summary>Sets a SQL fragment as the source for the current engine scope.</summary>
        /// <param name="sql">Trusted SQL for the source, without the FROM keyword.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        public Query FromRaw(string sql, params object[] bindings)
        {
            return AddOrReplace(FromClauses, new RawFromClause
            {
                Expression = sql,
                Bindings = bindings,
            });
        }

        /// <summary>Sets a clone of the callback result as the source for the current engine scope.</summary>
        /// <param name="callback">A callback that builds a subquery from a new query.</param>
        /// <param name="alias">An alias for the clone, or null to keep the existing alias.</param>
        /// <returns>This query.</returns>
        public Query From(Func<Query, Query> callback, string alias = null)
        {
            var query = NewQuery();

            return From(callback.Invoke(query), alias);
        }
    }
}
