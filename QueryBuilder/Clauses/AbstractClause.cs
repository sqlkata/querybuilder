namespace SqlKata
{
    /// <summary>Base class for the clauses that make up a query.</summary>
    public abstract class AbstractClause
    {
        /// <summary>
        /// Gets or sets the SQL engine.
        /// </summary>
        /// <value>
        /// The SQL engine.
        /// </value>
        public string Engine { get; set; } = null;

        /// <summary>
        /// Gets or sets the component name.
        /// </summary>
        /// <value>
        /// The component name.
        /// </value>
        public string Component { get; set; }
        /// <summary>Creates a copy of this clause. Referenced objects may be shared with the original.</summary>
        public abstract AbstractClause Clone();
    }
}
