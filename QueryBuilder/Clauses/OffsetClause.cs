namespace SqlKata
{
    /// <summary>Specifies the number of rows to skip.</summary>
    public class OffsetClause : AbstractClause
    {
        private long _offset;

        /// <summary>Gets or sets the number of rows to skip. Nonpositive assignments are ignored.</summary>
        public long Offset
        {
            get => _offset;
            set => _offset = value > 0 ? value : _offset;
        }

        /// <summary>Checks whether an offset is set.</summary>
        /// <returns>True when the offset is positive.</returns>
        public bool HasOffset()
        {
            return _offset > 0;
        }

        /// <summary>Resets the offset to zero.</summary>
        /// <returns>This clause.</returns>
        public OffsetClause Clear()
        {
            _offset = 0;
            return this;
        }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new OffsetClause
            {
                Engine = Engine,
                Offset = Offset,
                Component = Component,
            };
        }
    }
}
