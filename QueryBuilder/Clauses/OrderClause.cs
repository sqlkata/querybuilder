namespace SqlKata
{
    /// <summary>Base class for expressions that order query results.</summary>
    public abstract class AbstractOrderBy : AbstractClause
    {

    }

    /// <summary>Orders rows by a named column.</summary>
    public class OrderBy : AbstractOrderBy
    {
        /// <summary>Gets or sets the name of the sort column.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets whether the sort direction is ascending instead of descending.</summary>
        public bool Ascending { get; set; } = true;

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new OrderBy
            {
                Engine = Engine,
                Component = Component,
                Column = Column,
                Ascending = Ascending
            };
        }
    }

    /// <summary>Represents a sort expression specified as raw SQL.</summary>
    public class RawOrderBy : AbstractOrderBy
    {
        /// <summary>Gets or sets the raw SQL sort expression.</summary>
        public string Expression { get; set; }
        /// <summary>Gets or sets the values for the placeholders in the raw SQL expression.</summary>
        public object[] Bindings { set; get; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new RawOrderBy
            {
                Engine = Engine,
                Component = Component,
                Expression = Expression,
                Bindings = Bindings,
            };
        }
    }

    /// <summary>Requests a random ordering of the rows.</summary>
    public class OrderByRandom : AbstractOrderBy
    {
        /// <summary>Gets or sets the optional seed for dialects that support seeded random ordering.</summary>
        public int? Seed { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new OrderByRandom
            {
                Engine = Engine,
                Component = Component,
                Seed = Seed,
            };
        }
    }
}
