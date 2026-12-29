namespace SqlKata.Execution
{
    /// <summary>Maps the result row of an insert that returns a generated identifier.</summary>
    /// <typeparam name="T">The type of the generated identifier.</typeparam>
    public class InsertGetIdRow<T>
    {
        /// <summary>Gets or sets the identifier returned by the database.</summary>
        public T Id { get; set; }
    }
}
