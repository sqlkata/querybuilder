using System;

namespace SqlKata
{
    /// <summary>Overrides the database column name for a property in an object-based insert or update.</summary>
    public class ColumnAttribute : Attribute
    {
        /// <summary>Gets the column name mapped to the property.</summary>
        public string Name { get; private set; }
        /// <summary>Maps a property to a database column.</summary>
        /// <param name="name">The column name.</param>
        /// <exception cref="ArgumentNullException">The name is null or empty.</exception>
        public ColumnAttribute(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            Name = name;
        }
    }

    /// <summary>Uses the property in both the SET and WHERE clauses of an object-based update.</summary>
    public class KeyAttribute : ColumnAttribute
    {
        /// <summary>Marks a property as a key for the WHERE clause of an object-based update.</summary>
        /// <param name="name">The key column name. Defaults to the caller member name when available.</param>
        /// <exception cref="ArgumentNullException">The name is null or empty.</exception>
        public KeyAttribute([System.Runtime.CompilerServices.CallerMemberName] string name = "")
        : base(name)
        {

        }

    }
}
