using System.Collections.Generic;

namespace SqlKata
{
    /// <summary>Base class for clauses that supply data for an insert.</summary>
    public abstract class AbstractInsertClause : AbstractClause
    {

    }

    /// <summary>Pairs target columns with values for an insert or update.</summary>
    public class InsertClause : AbstractInsertClause
    {
        /// <summary>Gets or sets the target column names.</summary>
        public List<string> Columns { get; set; }
        /// <summary>Gets or sets the values in the same order as the target columns.</summary>
        public List<object> Values { get; set; }
        /// <summary>Gets or sets whether to request the last inserted ID when the compiler supports it.</summary>
        public bool ReturnId { get; set; } = false;

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new InsertClause
            {
                Engine = Engine,
                Component = Component,
                Columns = Columns,
                Values = Values,
                ReturnId = ReturnId,
            };
        }
    }

    /// <summary>Represents an insert that takes its rows from a query.</summary>
    public class InsertQueryClause : AbstractInsertClause
    {
        /// <summary>Gets or sets the target columns in the order of the query output.</summary>
        public List<string> Columns { get; set; }
        /// <summary>Gets or sets the query that supplies the rows to insert.</summary>
        public Query Query { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new InsertQueryClause
            {
                Engine = Engine,
                Component = Component,
                Columns = Columns,
                Query = Query.Clone(),
            };
        }
    }
}
