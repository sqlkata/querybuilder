using System.Linq;

namespace SqlKata
{
    /// <summary>Base class for set operations that combine query results.</summary>
    public abstract class AbstractCombine : AbstractClause
    {

    }

    /// <summary>Combines the current query with another query using a set operator.</summary>
    public class Combine : AbstractCombine
    {
        /// <summary>
        /// Gets or sets the query on the right side of the set operation.
        /// </summary>
        /// <value>
        /// The query that will be combined.
        /// </value>
        public Query Query { get; set; }

        /// <summary>
        /// Gets or sets the SQL set operator, such as UNION.
        /// </summary>
        /// <value>
        /// The combine operation.
        /// </value>
        public string Operation { get; set; }

        /// <summary>
        /// Gets or sets whether to append ALL to the set operator.
        /// </summary>
        /// <value>
        ///   <c>true</c> if all; otherwise, <c>false</c>.
        /// </value>
        public bool All { get; set; } = false;

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new Combine
            {
                Engine = Engine,
                Operation = Operation,
                Component = Component,
                Query = Query,
                All = All,
            };
        }
    }

    /// <summary>Represents a set operation specified as raw SQL.</summary>
    public class RawCombine : AbstractCombine
    {
        /// <summary>Gets or sets the raw SQL for the set operation.</summary>
        public string Expression { get; set; }

        /// <summary>Gets or sets the values for the placeholders in the raw SQL expression.</summary>
        public object[] Bindings { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new RawCombine
            {
                Engine = Engine,
                Component = Component,
                Expression = Expression,
                Bindings = Bindings,
            };
        }
    }
}
