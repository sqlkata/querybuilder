namespace SqlKata
{
    /// <summary>Represents an update that adds a signed amount to a column.</summary>
    public class IncrementClause : InsertClause
    {
        /// <summary>Gets or sets the name of the column to update.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets the amount to add. Negative amounts decrement the column.</summary>
        public int Value { get; set; } = 1;

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new IncrementClause
            {
                Engine = Engine,
                Component = Component,
                Column = Column,
                Value = Value
            };
        }
    }
}