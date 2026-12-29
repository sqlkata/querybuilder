using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SqlKata.Compilers
{
    /// <summary>Accumulates SQL and bindings while tracking variable scopes for nested queries.</summary>
    public class CompileContext
    {
        /// <summary>SQL text being assembled by the compiler's visitors.</summary>
        public StringBuilder Buffer { get; } = new();
        /// <summary>Values collected in placeholder order, before collection bindings are flattened.</summary>
        public List<object> Bindings { get; set; } = [];
        /// <summary>SQL after placeholder expansion and before parameters receive names.</summary>
        public string RawSql { get; set; } = "";
        /// <summary>Positional parameter marker associated with this context.</summary>
        public string ParameterPlaceholder { get; set; } = "?";
        /// <summary>Escape character associated with this context's SQL syntax.</summary>
        public string EscapeCharacter { get; set; } = "\\";

        private readonly Stack<Query> _queryStack = new();

        /// <summary>Innermost active query, or null when the stack is empty.</summary>
        public Query CurrentQuery => _queryStack.Count > 0 ? _queryStack.Peek() : null;

        /// <summary>Gets or replaces the current query. Assigning null removes the top scope.</summary>
        public Query Query
        {
            get => CurrentQuery;
            set
            {
                if (_queryStack.Count > 0)
                {
                    _queryStack.Pop();
                }

                if (value != null)
                {
                    _queryStack.Push(value);
                }
            }
        }

        /// <summary>Active query scopes in variable lookup order, innermost first.</summary>
        public IReadOnlyCollection<Query> QueryStack => _queryStack;

        /// <summary>Starts an empty context with the default placeholder and escape character.</summary>
        public CompileContext() : this(null, "?", "\\")
        {
        }

        /// <summary>Starts a context with the specified SQL markers and an optional initial query scope.</summary>
        public CompileContext(Query query, string parameterPlaceholder = "?", string escapeCharacter = "\\")
        {
            ParameterPlaceholder = parameterPlaceholder;
            EscapeCharacter = escapeCharacter;
            if (query != null)
            {
                _queryStack.Push(query);
            }
        }

        /// <summary>Copies the SQL markers and query scopes into a context with an empty buffer and bindings.</summary>
        public CompileContext(CompileContext other)
        {
            if (other != null)
            {
                ParameterPlaceholder = other.ParameterPlaceholder;
                EscapeCharacter = other.EscapeCharacter;
                CopyQueryStackFrom(other);
            }
        }

        /// <summary>Replaces the stack with the source's query references in the same nesting order.</summary>
        public void CopyQueryStackFrom(CompileContext source)
        {
            if (source?.QueryStack == null) return;
            _queryStack.Clear();
            foreach (var q in source.QueryStack.Reverse())
            {
                if (q != null)
                {
                    _queryStack.Push(q);
                }
            }
        }

        /// <summary>Enters a nested query scope, ignoring a null query.</summary>
        public void PushQuery(Query query)
        {
            if (query != null)
            {
                _queryStack.Push(query);
            }
        }

        /// <summary>Removes and returns the innermost query, or returns null for an empty stack.</summary>
        public Query PopQuery()
        {
            return _queryStack.Count > 0 ? _queryStack.Pop() : null;
        }

        /// <summary>Searches from the current query outward and throws if no scope defines the variable.</summary>
        public object FindVariable(string name)
        {
            foreach (var q in _queryStack)
            {
                if (q?.Variables != null && q.Variables.TryGetValue(name, out var value))
                {
                    return value;
                }
            }

            throw new Exception($"Variable '{name}' not found");
        }

        /// <summary>Appends SQL text and returns this context for chaining.</summary>
        public CompileContext Write(string value)
        {
            Buffer.Append(value);
            return this;
        }

        /// <summary>Appends one character and returns this context for chaining.</summary>
        public CompileContext Write(char value)
        {
            Buffer.Append(value);
            return this;
        }

        /// <summary>Appends a space unless the buffer is empty or ends in a space or line feed.</summary>
        public CompileContext EnsureSpace()
        {
            if (Buffer.Length > 0)
            {
                var lastChar = Buffer[Buffer.Length - 1];
                if (lastChar != ' ' && lastChar != '\n')
                {
                    Buffer.Append(' ');
                }
            }
            return this;
        }

        /// <summary>Returns the current contents of the SQL buffer.</summary>
        public override string ToString() => Buffer.ToString();
    }
}
