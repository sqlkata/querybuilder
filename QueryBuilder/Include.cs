namespace SqlKata
{
    /// <summary>Describes a relationship to load alongside the query results.</summary>
    public class Include
    {
        /// <summary>Gets or sets the name under which related data appears in each result.</summary>
        public string Name { get; set; }
        /// <summary>Gets or sets the query that retrieves related rows.</summary>
        public Query Query { get; set; }
        /// <summary>Gets or sets the foreign key column on the related rows for a collection or on the main rows for a single relation.</summary>
        public string ForeignKey { get; set; }
        /// <summary>Gets or sets the column matched to the foreign key on the opposite side of the relationship.</summary>
        public string LocalKey { get; set; }
        /// <summary>Gets or sets whether each result receives a collection of related rows.</summary>
        public bool IsMany { get; set; }

        /// <summary>Copies the relationship settings and calls Clone on the related query.</summary>
        public Include Clone()
        {
            return new Include
            {
                Name = Name,
                Query = Query.Clone(),
                ForeignKey = ForeignKey,
                LocalKey = LocalKey,
                IsMany = IsMany,
            };
        }
    }
}
