namespace SqlKata
{
    /// <summary>References a named query variable resolved during compilation.</summary>
    public class Variable
    {
        /// <summary>Gets or sets the variable name to look up.</summary>
        public string Name { get; set; }

        /// <summary>Creates a reference to a query variable.</summary>
        /// <param name="name">The name used to define the variable.</param>
        public Variable(string name)
        {
            this.Name = name;
        }

    }
}
