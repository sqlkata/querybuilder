namespace SqlKata
{
    /// <summary>Creates references to query variables and literal SQL expressions.</summary>
    public static class Expressions
    {
        /// <summary>
        /// References a variable in the current query or an enclosing query.
        /// </summary>
        /// <param name="name">The variable name to look up.</param>
        /// <returns>A reference resolved during compilation.</returns>
        public static Variable Variable(string name)
        {
            return new Variable(name);
        }

        /// <summary>
        /// Creates a SQL literal without adding surrounding quotes.
        /// WARNING: don't pass user data directly to this method.
        /// </summary>
        /// <param name="value">Trusted SQL text. A null value becomes an empty string.</param>
        /// <param name="replaceQuotes">Whether to double each single quote in the supplied text.</param>
        /// <returns>A literal for direct inclusion in SQL.</returns>
        public static UnsafeLiteral UnsafeLiteral(string value, bool replaceQuotes = true)
        {
            return new UnsafeLiteral(value, replaceQuotes);
        }
    }
}
