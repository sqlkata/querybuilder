namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Configures this query to delete matching rows. Without a filter, all rows are targeted.</summary>
        /// <returns>This query.</returns>
        public Query AsDelete()
        {
            Method = "delete";
            return this;
        }

    }
}
