namespace SqlKata
{
    /// <summary>Specifies the maximum number of rows to return.</summary>
    public class LimitClause : AbstractClause
    {
        private int _limit;

        /// <summary>Gets or sets the maximum number of rows to return. Nonpositive assignments are ignored.</summary>
        public int Limit
        {
            get => _limit;
            set => _limit = value > 0 ? value : _limit;
        }

        /// <summary>Checks whether a limit is set.</summary>
        /// <returns>True when the limit is positive.</returns>
        public bool HasLimit()
        {
            return _limit > 0;
        }

        /// <summary>Resets the limit to zero.</summary>
        /// <returns>This clause.</returns>
        public LimitClause Clear()
        {
            _limit = 0;
            return this;
        }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new LimitClause
            {
                Engine = Engine,
                Limit = Limit,
                Component = Component,
            };
        }
    }
}
