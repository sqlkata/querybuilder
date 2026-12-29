namespace SqlKata
{
    /// <summary>Represents SQL text that can be emitted directly in place of a parameter. Use only trusted input.</summary>
    public class UnsafeLiteral
    {
        /// <summary>Gets or sets the SQL text. Assignments here bypass the constructor's quote handling.</summary>
        public string Value { get; set; }

        /// <summary>Creates a literal without adding surrounding quotes. Never pass untrusted input.</summary>
        /// <param name="value">Trusted SQL text. A null value becomes an empty string.</param>
        /// <param name="replaceQuotes">Whether to double each single quote in the supplied text.</param>
        public UnsafeLiteral(string value, bool replaceQuotes = true)
        {
            if (value == null)
            {
                value = "";
            }

            if (replaceQuotes)
            {
                value = value.Replace("'", "''");
            }

            this.Value = value;
        }

    }
}
