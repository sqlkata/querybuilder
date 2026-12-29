using System;

namespace SqlKata
{
    /// <summary>Excludes a property when building an INSERT or UPDATE from an object.</summary>
    /// <example>
    /// <code>
    /// public class Person
    /// {
    ///     public string Name { get; set; }
    ///
    ///     [Ignore]
    ///     public string PhoneNumber { get; set; }
    /// }
    /// </code>
    /// Only the Name column is included in this insert:
    /// <code>
    /// new Query("People").AsInsert(new Person { Name = "Ali", PhoneNumber = "555-0100" });
    /// </code>
    /// </example>
    public class IgnoreAttribute : Attribute
    {
    }
}
