using System;
using System.Collections.Generic;

namespace SqlKata
{
    /// <summary>Base class for table sources in a query.</summary>
    public abstract class AbstractFrom : AbstractClause
    {
        /// <summary>Stores the explicitly assigned alias for the source.</summary>
        protected string _alias;

        /// <summary>
        /// Gets or sets the alias for this table source.
        /// </summary>
        /// <value>The alias associated with the source, if any.</value>
        public virtual string Alias { get => _alias; set => _alias = value; }
    }

    /// <summary>
    /// Represents a "from" clause.
    /// </summary>
    public class FromClause : AbstractFrom
    {
        /// <summary>Gets or sets the table name with an optional AS alias.</summary>
        public string Table { get; set; }

        /// <summary>Gets the alias from a <c>table AS alias</c> expression, or the table name otherwise.</summary>
        public override string Alias
        {
            get
            {
                if (Table.IndexOf(" as ", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var segments = Table.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                    return segments[2];
                }

                return Table;
            }
        }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new FromClause
            {
                Engine = Engine,
                Alias = Alias,
                Table = Table,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Represents a "from subquery" clause.
    /// </summary>
    public class QueryFromClause : AbstractFrom
    {
        /// <summary>Gets or sets the subquery used as the table source.</summary>
        public Query Query { get; set; }

        /// <summary>Gets the explicitly assigned alias, falling back to the subquery alias when empty.</summary>
        public override string Alias
        {
            get
            {
                return string.IsNullOrEmpty(_alias) ? Query.QueryAlias : _alias;
            }
        }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new QueryFromClause
            {
                Engine = Engine,
                Alias = Alias,
                Query = Query.Clone(),
                Component = Component,
            };
        }
    }

    /// <summary>Represents a table source specified as raw SQL.</summary>
    public class RawFromClause : AbstractFrom
    {
        /// <summary>Gets or sets the raw SQL for the table source.</summary>
        public string Expression { get; set; }
        /// <summary>Gets or sets the values for the placeholders in the raw SQL expression.</summary>
        public object[] Bindings { set; get; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new RawFromClause
            {
                Engine = Engine,
                Alias = Alias,
                Expression = Expression,
                Bindings = Bindings,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Represents a FROM clause that is an ad-hoc table built with predefined values.
    /// </summary>
    public class AdHocTableFromClause : AbstractFrom
    {
        /// <summary>Gets or sets the column names in the order they appear in each row.</summary>
        public List<string> Columns { get; set; }
        /// <summary>Gets or sets the row values flattened in column order, one row at a time.</summary>
        public List<object> Values { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new AdHocTableFromClause
            {
                Engine = Engine,
                Alias = Alias,
                Columns = Columns,
                Values = Values,
                Component = Component,
            };
        }
    }
}