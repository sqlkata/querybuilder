using System.Collections.Generic;

namespace SqlKata
{
    /// <summary>
    /// Represents an aggregate function such as COUNT or MAX and its input columns.
    /// </summary>
    /// <seealso cref="AbstractClause" />
    public class AggregateClause : AbstractClause
    {
        /// <summary>
        /// Gets or sets the columns passed to the aggregate function.
        /// </summary>
        /// <value>
        /// The columns to be aggregated.
        /// </value>
        public List<string> Columns { get; set; }

        /// <summary>
        /// Gets or sets the type of aggregate function.
        /// </summary>
        /// <value>
        /// The function name, such as MAX or MIN.
        /// </value>
        public string Type { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new AggregateClause
            {
                Engine = Engine,
                Type = Type,
                Columns = new List<string>(Columns),
                Component = Component,
            };
        }
    }
}
