namespace SqlKata
{
    /// <summary>Base class for column references and expressions.</summary>
    public abstract class AbstractColumn : AbstractClause
    {
    }

    /// <summary>
    /// Represents a column name with an optional alias.
    /// </summary>
    /// <seealso cref="AbstractColumn" />
    public class Column : AbstractColumn
    {
        /// <summary>
        /// Gets or sets the column name. Can be "columnName" or "columnName as columnAlias".
        /// </summary>
        /// <value>
        /// The column name.
        /// </value>
        public string Name { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new Column
            {
                Engine = Engine,
                Name = Name,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Represents a column whose value comes from a scalar subquery.
    /// </summary>
    /// <seealso cref="AbstractColumn" />
    public class QueryColumn : AbstractColumn
    {
        /// <summary>
        /// Gets or sets the subquery that supplies the column value.
        /// </summary>
        /// <value>
        /// The query for column value calculation.
        /// </value>
        public Query Query { get; set; }
        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new QueryColumn
            {
                Engine = Engine,
                Query = Query.Clone(),
                Component = Component,
            };
        }
    }

    /// <summary>Represents a column specified by a raw SQL expression.</summary>
    public class RawColumn : AbstractColumn
    {
        /// <summary>
        /// Gets or sets the RAW expression.
        /// </summary>
        /// <value>
        /// The RAW expression.
        /// </value>
        public string Expression { get; set; }
        /// <summary>Gets or sets the values for the placeholders in the raw SQL expression.</summary>
        public object[] Bindings { set; get; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new RawColumn
            {
                Engine = Engine,
                Expression = Expression,
                Bindings = Bindings,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Represents an aggregated column with an optional filter.
    /// </summary>
    /// <seealso cref="AbstractColumn" />
    public class AggregatedColumn : AbstractColumn
    {
        /// <summary>
        /// Gets or sets the query whose WHERE conditions filter the aggregate input.
        /// </summary>
        /// <value>
        /// The filter query.
        /// </value>
        public Query Filter { get; set; } = null;
        /// <summary>Gets or sets the aggregate function name, such as SUM.</summary>
        public string Aggregate { get; set; }
        /// <summary>Gets or sets the column expression passed to the aggregate function.</summary>
        public AbstractColumn Column { get; set; }
        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new AggregatedColumn
            {
                Engine = Engine,
                Filter = Filter?.Clone(),
                Column = Column.Clone() as AbstractColumn,
                Aggregate = Aggregate,
                Component = Component,
            };
        }
    }
}
