using System;
using System.Linq;

namespace SqlKata
{
    public partial class Query
    {

        /// <summary>Appends a set operation to this SELECT query.</summary>
        /// <param name="operation">A trusted SQL set operator such as <c>UNION</c>.</param>
        /// <param name="all">True to append the ALL modifier to the operator.</param>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Combine(string operation, bool all, Query query)
        {
            if (this.Method != "select" || query.Method != "select")
            {
                throw new InvalidOperationException("Only select queries can be combined.");
            }

            CombineClauses.Add(new Combine
            {
                Query = query,
                Operation = operation,
                All = all,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Appends a complete SQL set operation to this SELECT query.</summary>
        /// <param name="sql">Trusted SQL including the operator and the second query.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">This query is not a SELECT query.</exception>
        public Query CombineRaw(string sql, params object[] bindings)
        {
            if (this.Method != "select")
            {
                throw new InvalidOperationException("Only select queries can be combined.");
            }

            CombineClauses.Add(new RawCombine
            {
                Expression = sql,
                Bindings = bindings,
                Engine = EngineScope
            });

            return this;
        }

        /// <summary>Combines rows from both queries using UNION.</summary>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <param name="all">True to use UNION ALL; false for distinct results.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Union(Query query, bool all = false)
        {
            return Combine("union", all, query);
        }

        /// <summary>Combines rows from both queries using UNION ALL.</summary>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query UnionAll(Query query)
        {
            return Union(query, true);
        }

        /// <summary>Combines rows from both queries using UNION.</summary>
        /// <param name="callback">A callback that receives a new query and returns the second SELECT query.</param>
        /// <param name="all">True to use UNION ALL; false for distinct results.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Union(Func<Query, Query> callback, bool all = false)
        {
            var query = callback.Invoke(new Query());
            return Union(query, all);
        }

        /// <summary>Combines rows from both queries using UNION ALL.</summary>
        /// <param name="callback">A callback that receives a new query and returns the second SELECT query.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query UnionAll(Func<Query, Query> callback)
        {
            return Union(callback, true);
        }

        /// <summary>Appends a complete SQL set operation to this SELECT query.</summary>
        /// <param name="sql">Trusted SQL including the UNION keyword and the second query.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">This query is not a SELECT query.</exception>
        public Query UnionRaw(string sql, params object[] bindings) => CombineRaw(sql, bindings);

        /// <summary>Subtracts matching rows from this query using EXCEPT.</summary>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <param name="all">True to use EXCEPT ALL; false for distinct results.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Except(Query query, bool all = false)
        {
            return Combine("except", all, query);
        }

        /// <summary>Subtracts matching rows from this query using EXCEPT ALL.</summary>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query ExceptAll(Query query)
        {
            return Except(query, true);
        }

        /// <summary>Subtracts matching rows from this query using EXCEPT.</summary>
        /// <param name="callback">A callback that receives a new query and returns the second SELECT query.</param>
        /// <param name="all">True to use EXCEPT ALL; false for distinct results.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Except(Func<Query, Query> callback, bool all = false)
        {
            var query = callback.Invoke(new Query());
            return Except(query, all);
        }

        /// <summary>Subtracts matching rows from this query using EXCEPT ALL.</summary>
        /// <param name="callback">A callback that receives a new query and returns the second SELECT query.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query ExceptAll(Func<Query, Query> callback)
        {
            return Except(callback, true);
        }
        /// <summary>Appends a complete SQL set operation to this SELECT query.</summary>
        /// <param name="sql">Trusted SQL including the EXCEPT keyword and the second query.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">This query is not a SELECT query.</exception>
        public Query ExceptRaw(string sql, params object[] bindings) => CombineRaw(sql, bindings);

        /// <summary>Keeps rows common to both queries using INTERSECT.</summary>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <param name="all">True to use INTERSECT ALL; false for distinct results.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Intersect(Query query, bool all = false)
        {
            return Combine("intersect", all, query);
        }

        /// <summary>Keeps rows common to both queries using INTERSECT ALL.</summary>
        /// <param name="query">The second SELECT query, retained by reference.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query IntersectAll(Query query)
        {
            return Intersect(query, true);
        }

        /// <summary>Keeps rows common to both queries using INTERSECT.</summary>
        /// <param name="callback">A callback that receives a new query and returns the second SELECT query.</param>
        /// <param name="all">True to use INTERSECT ALL; false for distinct results.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query Intersect(Func<Query, Query> callback, bool all = false)
        {
            var query = callback.Invoke(new Query());
            return Intersect(query, all);
        }

        /// <summary>Keeps rows common to both queries using INTERSECT ALL.</summary>
        /// <param name="callback">A callback that receives a new query and returns the second SELECT query.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">Either query is not a SELECT query.</exception>
        public Query IntersectAll(Func<Query, Query> callback)
        {
            return Intersect(callback, true);
        }
        /// <summary>Appends a complete SQL set operation to this SELECT query.</summary>
        /// <param name="sql">Trusted SQL including the INTERSECT keyword and the second query.</param>
        /// <param name="bindings">Values for the SQL placeholders, in order.</param>
        /// <returns>This query.</returns>
        /// <exception cref="InvalidOperationException">This query is not a SELECT query.</exception>
        public Query IntersectRaw(string sql, params object[] bindings) => CombineRaw(sql, bindings);

    }
}
