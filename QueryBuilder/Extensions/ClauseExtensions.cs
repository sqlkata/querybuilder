using System.Collections.Generic;
using System.Linq;

namespace SqlKata
{
    /// <summary>Selects or removes clauses by database engine.</summary>
    public static class ClauseExtensions
    {
        /// <summary>Includes shared clauses and those for the specified engine, or all clauses for a null engine.</summary>
        /// <returns>The matching sequence, or an empty sequence if the source is null.</returns>
        public static IEnumerable<T> ForEngine<T>(this IEnumerable<T> clauses, string engineCode) where T : AbstractClause
        {
            if (clauses == null)
            {
                return Enumerable.Empty<T>();
            }

            return clauses.Where(x => engineCode == null || x.Engine == null || engineCode == x.Engine);
        }

        /// <summary>Returns the first exact engine match, then falls back to the first shared clause or null.</summary>
        /// <remarks>A null engine selects only shared clauses.</remarks>
        public static T ForEngineOrDefault<T>(this IEnumerable<T> clauses, string engineCode) where T : AbstractClause
        {
            if (clauses == null)
            {
                return null;
            }

            var list = clauses as IList<T> ?? clauses.ToList();
            return list.FirstOrDefault(c => c.Engine == engineCode) ?? list.FirstOrDefault(c => c.Engine == null);
        }

        /// <summary>Removes shared and matching engine clauses in place. A null engine clears the entire list.</summary>
        public static void ClearForEngine<T>(this List<T> clauses, string engineCode = null) where T : AbstractClause
        {
            if (clauses == null) return;
            if (engineCode == null)
            {
                clauses.Clear();
            }
            else
            {
                clauses.RemoveAll(x => x.Engine == null || x.Engine == engineCode);
            }
        }
    }
}
