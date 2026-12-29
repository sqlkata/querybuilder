using System;
using System.Collections.Generic;
using System.Data;
using System.Dynamic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Humanizer;
using SqlKata.Compilers;
using SqlKata.Extensions;

namespace SqlKata.Execution
{
    /// <summary>Creates executable queries and runs them through a database connection.</summary>
    /// <remarks>
    /// Disposing the factory also disposes its connection.
    /// First-row, scalar and aggregate methods modify the supplied query.
    /// Pass a clone to preserve the original clauses for reuse.
    /// </remarks>
    public class QueryFactory : IDisposable
    {
        /// <summary>The connection used to execute commands.</summary>
        public IDbConnection Connection { get; set; }
        /// <summary>Translates queries to the SQL dialect expected by the connection.</summary>
        public Compiler Compiler { get; set; }
        /// <summary>Receives the compiled statement and its bindings before single-query execution.</summary>
        /// <remarks>
        /// New executable queries copy this callback. Batch and direct SQL methods bypass it.
        /// Bindings may contain sensitive data.
        /// </remarks>
        public Action<SqlResult> Logger = result => { };
        private bool disposedValue;

        /// <summary>Default command timeout in seconds when no per-call timeout is supplied.</summary>
        public int QueryTimeout { get; set; } = 30;

        /// <summary>Creates a factory for which the caller must supply a connection and compiler.</summary>
        public QueryFactory() { }

        /// <summary>Creates a factory for a database connection and its SQL dialect.</summary>
        /// <param name="connection">The connection to use and dispose with this factory.</param>
        /// <param name="compiler">The compiler for the target database.</param>
        /// <param name="timeout">Default command timeout in seconds.</param>
        public QueryFactory(IDbConnection connection, Compiler compiler, int timeout = 30)
        {
            Connection = connection;
            Compiler = compiler;
            QueryTimeout = timeout;
        }

        /// <summary>Creates an executable query with no source table.</summary>
        /// <returns>A new <see cref="XQuery"/> bound to this factory.</returns>
        public Query Query()
        {
            var query = new XQuery(this.Connection, this.Compiler);

            query.QueryFactory = this;

            query.Logger = Logger;

            return query;
        }

        /// <summary>Creates an executable query with a FROM clause for the specified table.</summary>
        /// <param name="table">Table name, optionally with an alias such as <c>Books as b</c>.</param>
        /// <returns>A new <see cref="XQuery"/> bound to this factory.</returns>
        public Query Query(string table)
        {
            return Query().From(table);
        }

        /// <summary>
        /// Makes a query built without a connection executable through this factory.
        /// </summary>
        /// <param name="query">The query whose clauses and settings to copy.</param>
        /// <returns>A new <see cref="XQuery"/> that shares the source query's includes and variables.</returns>
        public Query FromQuery(Query query)
        {
            var xQuery = new XQuery(this.Connection, this.Compiler);

            xQuery.QueryFactory = this;

            xQuery.CopyClausesFrom(query);

            xQuery.QueryAlias = query.QueryAlias;
            xQuery.IsDistinct = query.IsDistinct;
            xQuery.Method = query.Method;
            xQuery.Includes = query.Includes;
            xQuery.Variables = query.Variables;

            xQuery.SetEngineScope(query.EngineScope);

            xQuery.Logger = Logger;

            return xQuery;
        }

        /// <summary>Executes the query and buffers the rows as instances of <typeparamref name="T"/>.</summary>
        /// <remarks>Includes require dynamic rows with matching keys. Their queries run separately without this call's transaction or timeout.</remarks>
        /// <typeparam name="T">The type to map each result row to.</typeparam>
        /// <param name="query">The query to compile and execute.</param>
        /// <param name="transaction">Optional transaction on this factory's connection.</param>
        /// <param name="timeout">Command timeout in seconds, or <see langword="null"/> to use <see cref="QueryTimeout"/>.</param>
        public IEnumerable<T> Get<T>(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            var compiled = CompileAndLog(query);

            var result = this.Connection.Query<T>(
                compiled.Sql,
                compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout
            ).ToList();

            result = handleIncludes<T>(query, result).ToList();

            return result;
        }

        /// <summary>Asynchronously executes the query and buffers the rows as instances of <typeparamref name="T"/>.</summary>
        /// <remarks>Includes require dynamic rows with matching keys. Their queries run separately without this call's transaction or timeout.</remarks>
        /// <typeparam name="T">The type to map each result row to.</typeparam>
        /// <param name="query">The query to compile and execute.</param>
        /// <param name="transaction">Optional transaction on this factory's connection.</param>
        /// <param name="timeout">Command timeout in seconds, or <see langword="null"/> to use <see cref="QueryTimeout"/>.</param>
        /// <param name="cancellationToken">Requests cancellation of the command and related queries.</param>
        public async Task<IEnumerable<T>> GetAsync<T>(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var compiled = CompileAndLog(query);
            var commandDefinition = new CommandDefinition(
                commandText: compiled.Sql,
                parameters: compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);

            var result = (await this.Connection.QueryAsync<T>(commandDefinition)).ToList();

            result = (await handleIncludesAsync(query, result, cancellationToken)).ToList();

            return result;
        }

        /// <summary>Returns each row as a dictionary keyed by column name, without loading includes.</summary>
        public IEnumerable<IDictionary<string, object>> GetDictionary(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            var compiled = CompileAndLog(query);

            var result = this.Connection.Query(
                compiled.Sql,
                compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout
            );

            return result.Cast<IDictionary<string, object>>();
        }

        /// <summary>Asynchronously reads rows as dictionaries keyed by column name, without loading includes.</summary>
        public async Task<IEnumerable<IDictionary<string, object>>> GetDictionaryAsync(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var compiled = CompileAndLog(query);
            var commandDefinition = new CommandDefinition(
                commandText: compiled.Sql,
                parameters: compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);

            var result = await this.Connection.QueryAsync(commandDefinition);

            return result.Cast<IDictionary<string, object>>();
        }

        /// <summary>Returns dynamic rows and loads requested relations when there are keys to look up.</summary>
        /// <remarks>Related queries do not inherit this call's transaction or timeout.</remarks>
        public IEnumerable<dynamic> Get(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            return Get<dynamic>(query, transaction, timeout);
        }

        /// <summary>Asynchronously reads dynamic rows and loads requested relations when there are keys to look up.</summary>
        /// <remarks>Related queries receive the cancellation token but do not inherit this call's transaction or timeout.</remarks>
        public async Task<IEnumerable<dynamic>> GetAsync(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            return await GetAsync<dynamic>(query, transaction, timeout, cancellationToken);
        }

        /// <summary>Sets the query limit to one and returns the first row or <c>default(T)</c> if empty.</summary>
        public T FirstOrDefault<T>(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            var list = Get<T>(query.Limit(1), transaction, timeout);

            return list.ElementAtOrDefault(0);
        }

        /// <summary>Sets the query limit to one and asynchronously returns the first row or <c>default(T)</c> if empty.</summary>
        public async Task<T> FirstOrDefaultAsync<T>(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var list = await GetAsync<T>(query.Limit(1), transaction, timeout, cancellationToken);

            return list.ElementAtOrDefault(0);
        }

        /// <summary>Sets the query limit to one and returns the first dynamic row or <see langword="null"/>.</summary>
        public dynamic FirstOrDefault(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            return FirstOrDefault<dynamic>(query, transaction, timeout);
        }

        /// <summary>Sets the query limit to one and asynchronously returns the first dynamic row or <see langword="null"/>.</summary>
        public async Task<dynamic> FirstOrDefaultAsync(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            return await FirstOrDefaultAsync<dynamic>(query, transaction, timeout, cancellationToken);
        }

        /// <summary>Sets the query limit to one and maps the first row to <typeparamref name="T"/>.</summary>
        /// <returns>For a non-nullable value type, an empty result returns <c>default(T)</c>.</returns>
        /// <exception cref="InvalidOperationException">The mapped result is <see langword="null"/>.</exception>
        public T First<T>(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            var item = FirstOrDefault<T>(query, transaction, timeout);

            if (item == null)
            {
                throw new InvalidOperationException("The sequence contains no elements");
            }

            return item;
        }

        /// <summary>Sets the query limit to one and asynchronously maps the first row to <typeparamref name="T"/>.</summary>
        /// <returns>For a non-nullable value type, an empty result produces <c>default(T)</c>.</returns>
        /// <exception cref="InvalidOperationException">The mapped result is <see langword="null"/>.</exception>
        public async Task<T> FirstAsync<T>(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var item = await FirstOrDefaultAsync<T>(query, transaction, timeout, cancellationToken);

            if (item == null)
            {
                throw new InvalidOperationException("The sequence contains no elements");
            }

            return item;
        }

        /// <summary>Sets the query limit to one and returns the first dynamic row.</summary>
        /// <exception cref="InvalidOperationException">The query returned no rows.</exception>
        public dynamic First(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            return First<dynamic>(query, transaction, timeout);
        }

        /// <summary>Sets the query limit to one and asynchronously returns the first dynamic row.</summary>
        /// <exception cref="InvalidOperationException">The query returned no rows.</exception>
        public async Task<dynamic> FirstAsync(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            return await FirstAsync<dynamic>(query, transaction, timeout, cancellationToken);
        }

        /// <summary>Executes a non-query command and returns the affected row count reported by the provider.</summary>
        public int Execute(
            Query query,
            IDbTransaction transaction = null,
            int? timeout = null
        )
        {
            var compiled = CompileAndLog(query);

            return this.Connection.Execute(
                compiled.Sql,
                compiled.NamedBindings,
                transaction,
                timeout ?? this.QueryTimeout
            );
        }

        /// <summary>Asynchronously executes a non-query command and returns the provider's affected row count.</summary>
        public async Task<int> ExecuteAsync(
            Query query,
            IDbTransaction transaction = null,
            int? timeout = null,
            CancellationToken cancellationToken = default
        )
        {
            var compiled = CompileAndLog(query);
            var commandDefinition = new CommandDefinition(
                commandText: compiled.Sql,
                parameters: compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);

            return await this.Connection.ExecuteAsync(commandDefinition);
        }

        /// <summary>Sets the query limit to one and converts the first column of the first row to <typeparamref name="T"/>.</summary>
        public T ExecuteScalar<T>(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            var compiled = CompileAndLog(query.Limit(1));

            return this.Connection.ExecuteScalar<T>(
                compiled.Sql,
                compiled.NamedBindings,
                transaction,
                timeout ?? this.QueryTimeout
            );
        }

        /// <summary>Sets the query limit to one and asynchronously reads the first column of the first row.</summary>
        public async Task<T> ExecuteScalarAsync<T>(
            Query query,
            IDbTransaction transaction = null,
            int? timeout = null,
            CancellationToken cancellationToken = default
        )
        {
            var compiled = CompileAndLog(query.Limit(1));
            var commandDefinition = new CommandDefinition(
                commandText: compiled.Sql,
                parameters: compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);

            return await this.Connection.ExecuteScalarAsync<T>(commandDefinition);
        }

        /// <summary>Executes a batch and returns a reader for consuming its result sets in order.</summary>
        /// <typeparam name="T">Unused. Choose the row type when reading each result set.</typeparam>
        /// <returns>A reader the caller must dispose after reading the results.</returns>
        public SqlMapper.GridReader GetMultiple<T>(
            Query[] queries,
            IDbTransaction transaction = null,
            int? timeout = null
        )
        {
            var compiled = this.Compiler.Compile(queries);

            return this.Connection.QueryMultiple(
                compiled.Sql,
                compiled.NamedBindings,
                transaction,
                timeout ?? this.QueryTimeout
            );
        }

        /// <summary>Asynchronously executes a batch and returns a reader for consuming its result sets in order.</summary>
        /// <typeparam name="T">Unused. Choose the row type when reading each result set.</typeparam>
        /// <returns>A task producing a reader the caller must dispose after reading the results.</returns>
        public async Task<SqlMapper.GridReader> GetMultipleAsync<T>(
            Query[] queries,
            IDbTransaction transaction = null,
            int? timeout = null, 
            CancellationToken cancellationToken = default)
        {
            var compiled = this.Compiler.Compile(queries);
            var commandDefinition = new CommandDefinition(
                commandText: compiled.Sql,
                parameters: compiled.NamedBindings,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);

            return await this.Connection.QueryMultipleAsync(commandDefinition);
        }

        /// <summary>Executes the batch on enumeration, yielding one result set per query in order.</summary>
        /// <remarks>Each query must return one result set. Disposing the enumerator closes the reader.</remarks>
        public IEnumerable<IEnumerable<T>> Get<T>(
            Query[] queries,
            IDbTransaction transaction = null,
            int? timeout = null
        )
        {

            var multi = this.GetMultiple<T>(
                queries,
                transaction,
                timeout
            );

            using (multi)
            {
                for (var i = 0; i < queries.Length; i++)
                {
                    yield return multi.Read<T>();
                }
            }
        }

        /// <summary>Asynchronously opens a batch reader, then reads one result set per query synchronously in order.</summary>
        /// <remarks>Each query must return one result set. The reader is disposed before the buffered results are returned.</remarks>
        public async Task<IEnumerable<IEnumerable<T>>> GetAsync<T>(
            Query[] queries,
            IDbTransaction transaction = null,
            int? timeout = null, 
            CancellationToken cancellationToken = default
        )
        {
            var multi = await this.GetMultipleAsync<T>(
                queries,
                transaction,
                timeout,
                cancellationToken
            );

            var list = new List<IEnumerable<T>>();

            using (multi)
            {
                for (var i = 0; i < queries.Length; i++)
                {
                    list.Add(multi.Read<T>());
                }
            }

            return list;
        }

        /// <summary>Checks for a matching row using a copy of the query.</summary>
        public bool Exists(Query query, IDbTransaction transaction = null, int? timeout = null)
        {
            var clone = query.Clone();
            clone.SelectClauses.Clear();
            clone.SelectRaw("1 as [Exists]")
                .Limit(1);

            var rows = Get(clone, transaction, timeout);

            return rows.Any();
        }

        /// <summary>Asynchronously checks for a matching row using a copy of the query.</summary>
        public async Task<bool> ExistsAsync(Query query, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var clone = query.Clone();
            clone.SelectClauses.Clear();
            clone.SelectRaw("1 as [Exists]")
                .Limit(1);

            var rows = await GetAsync(clone, transaction, timeout, cancellationToken);

            return rows.Any();
        }

        /// <summary>Converts the query to an aggregate over the supplied columns and returns its scalar result.</summary>
        public T Aggregate<T>(
            Query query,
            string aggregateOperation,
            string[] columns = null,
            IDbTransaction transaction = null,
            int? timeout = null
        )
        {
            return this.ExecuteScalar<T>(query.AsAggregate(aggregateOperation, columns), transaction, timeout ?? this.QueryTimeout);
        }

        /// <summary>Converts the query to an aggregate over the supplied columns and asynchronously reads its scalar result.</summary>
        public async Task<T> AggregateAsync<T>(
            Query query,
            string aggregateOperation,
            string[] columns = null,
            IDbTransaction transaction = null,
            int? timeout = null, 
            CancellationToken cancellationToken = default
        )
        {
            return await this.ExecuteScalarAsync<T>(
                query.AsAggregate(aggregateOperation, columns),
                transaction,
                timeout,
                cancellationToken
            );
        }

        /// <summary>Converts the query to a count, using <c>COUNT(*)</c> when columns are omitted.</summary>
        public T Count<T>(Query query, string[] columns = null, IDbTransaction transaction = null, int? timeout = null)
        {
            return this.ExecuteScalar<T>(
                query.AsCount(columns),
                transaction,
                timeout
            );
        }

        /// <summary>Converts the query to a count and reads it asynchronously, using <c>COUNT(*)</c> when columns are omitted.</summary>
        public async Task<T> CountAsync<T>(Query query, string[] columns = null, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            return await this.ExecuteScalarAsync<T>(query.AsCount(columns), transaction, timeout, cancellationToken);
        }

        /// <summary>Converts the query to an AVG aggregate and returns the column's mean.</summary>
        /// <remarks>This overload ignores <paramref name="transaction"/> and <paramref name="timeout"/>. Use <c>Aggregate</c> with <c>"avg"</c> to supply them.</remarks>
        public T Average<T>(Query query, string column, IDbTransaction transaction = null, int? timeout = null)
        {
            return this.Aggregate<T>(query, "avg", new[] { column });
        }

        /// <summary>Converts the query to an AVG aggregate and asynchronously reads the column's mean.</summary>
        public async Task<T> AverageAsync<T>(Query query, string column, CancellationToken cancellationToken = default)
        {
            return await this.AggregateAsync<T>(query, "avg", new[] { column }, cancellationToken: cancellationToken);
        }

        /// <summary>Converts the query to a SUM aggregate and returns the column total.</summary>
        public T Sum<T>(Query query, string column)
        {
            return this.Aggregate<T>(query, "sum", new[] { column });
        }

        /// <summary>Converts the query to a SUM aggregate and asynchronously reads the column total.</summary>
        public async Task<T> SumAsync<T>(Query query, string column, CancellationToken cancellationToken = default)
        {
            return await this.AggregateAsync<T>(query, "sum", new[] { column }, cancellationToken: cancellationToken);
        }

        /// <summary>Converts the query to a MIN aggregate and returns the smallest column value.</summary>
        public T Min<T>(Query query, string column)
        {
            return this.Aggregate<T>(query, "min", new[] { column });
        }

        /// <summary>Converts the query to a MIN aggregate and asynchronously reads the smallest column value.</summary>
        public async Task<T> MinAsync<T>(Query query, string column, CancellationToken cancellationToken = default)
        {
            return await this.AggregateAsync<T>(query, "min", new[] { column }, cancellationToken: cancellationToken);
        }

        /// <summary>Converts the query to a MAX aggregate and returns the largest column value.</summary>
        public T Max<T>(Query query, string column)
        {
            return this.Aggregate<T>(query, "max", new[] { column });
        }

        /// <summary>Converts the query to a MAX aggregate and asynchronously reads the largest column value.</summary>
        public async Task<T> MaxAsync<T>(Query query, string column, CancellationToken cancellationToken = default)
        {
            return await this.AggregateAsync<T>(query, "max", new[] { column }, cancellationToken: cancellationToken);
        }

        /// <summary>Counts matching rows and retrieves a one-based page using copies of the query.</summary>
        /// <exception cref="ArgumentException">The page number or page size is less than one.</exception>
        public PaginationResult<T> Paginate<T>(Query query, int page, int perPage = 25, IDbTransaction transaction = null, int? timeout = null)
        {
            if (page < 1)
            {
                throw new ArgumentException("Page param should be greater than or equal to 1", nameof(page));
            }

            if (perPage < 1)
            {
                throw new ArgumentException("PerPage param should be greater than or equal to 1", nameof(perPage));
            }

            var count = Count<long>(query.Clone(), null, transaction, timeout);

            IEnumerable<T> list;

            if (count > 0)
            {
                list = Get<T>(query.Clone().ForPage(page, perPage), transaction, timeout);
            }
            else
            {
                list = Enumerable.Empty<T>();
            }

            return new PaginationResult<T>
            {
                Query = query,
                Page = page,
                PerPage = perPage,
                Count = count,
                List = list
            };
        }

        /// <summary>Asynchronously counts matching rows and retrieves a one-based page using copies of the query.</summary>
        /// <exception cref="ArgumentException">The page number or page size is less than one.</exception>
        public async Task<PaginationResult<T>> PaginateAsync<T>(Query query, int page, int perPage = 25, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            if (page < 1)
            {
                throw new ArgumentException("Page param should be greater than or equal to 1", nameof(page));
            }

            if (perPage < 1)
            {
                throw new ArgumentException("PerPage param should be greater than or equal to 1", nameof(perPage));
            }

            var count = await CountAsync<long>(query.Clone(), null, transaction, timeout, cancellationToken);

            IEnumerable<T> list;

            if (count > 0)
            {
                list = await GetAsync<T>(query.Clone().ForPage(page, perPage), transaction, timeout, cancellationToken);
            }
            else
            {
                list = Enumerable.Empty<T>();
            }

            return new PaginationResult<T>
            {
                Query = query,
                Page = page,
                PerPage = perPage,
                Count = count,
                List = list
            };
        }

        /// <summary>Passes each page and its one-based number to <paramref name="func"/> until it returns false or pages run out.</summary>
        /// <remarks>The callback runs even for an empty first page. Later pages require an <see cref="XQuery"/> and use its default timeout.</remarks>
        public void Chunk<T>(
            Query query,
            int chunkSize,
            Func<IEnumerable<T>, int, bool> func,
            IDbTransaction transaction = null,
            int? timeout = null)
        {
            var result = this.Paginate<T>(query, 1, chunkSize, transaction, timeout);

            if (!func(result.List, 1))
            {
                return;
            }

            while (result.HasNext)
            {
                result = result.Next(transaction);
                if (!func(result.List, result.Page))
                {
                    return;
                }
            }
        }

        /// <summary>Passes pages and their one-based numbers to <paramref name="func"/>. Return false to stop.</summary>
        /// <remarks>
        /// The first page is read asynchronously with cancellation, even if empty.
        /// Later pages require an <see cref="XQuery"/> and are read synchronously.
        /// This overload ignores <paramref name="timeout"/>.
        /// </remarks>
        public async Task ChunkAsync<T>(
            Query query,
            int chunkSize,
            Func<IEnumerable<T>, int, bool> func,
            IDbTransaction transaction = null,
            int? timeout = null, 
            CancellationToken cancellationToken = default
        )
        {
            var result = await this.PaginateAsync<T>(query, 1, chunkSize, transaction, cancellationToken: cancellationToken);

            if (!func(result.List, 1))
            {
                return;
            }

            while (result.HasNext)
            {
                result = result.Next(transaction);
                if (!func(result.List, result.Page))
                {
                    return;
                }
            }
        }

        /// <summary>Invokes <paramref name="action"/> with each page and its one-based number, including an empty first page.</summary>
        /// <remarks>Later pages require an <see cref="XQuery"/> and use its default timeout.</remarks>
        public void Chunk<T>(Query query, int chunkSize, Action<IEnumerable<T>, int> action, IDbTransaction transaction = null, int? timeout = null)
        {
            var result = this.Paginate<T>(query, 1, chunkSize, transaction, timeout);

            action(result.List, 1);

            while (result.HasNext)
            {
                result = result.Next(transaction);
                action(result.List, result.Page);
            }
        }

        /// <summary>Invokes <paramref name="action"/> with each page and its one-based number, including an empty first page.</summary>
        /// <remarks>
        /// Only the first page is read asynchronously with the supplied timeout and cancellation token.
        /// Later pages require an <see cref="XQuery"/> and are read synchronously with its default timeout.
        /// </remarks>
        public async Task ChunkAsync<T>(
            Query query,
            int chunkSize,
            Action<IEnumerable<T>, int> action,
            IDbTransaction transaction = null,
            int? timeout = null, 
            CancellationToken cancellationToken = default
        )
        {
            var result = await this.PaginateAsync<T>(query, 1, chunkSize, transaction, timeout, cancellationToken);

            action(result.List, 1);

            while (result.HasNext)
            {
                result = result.Next(transaction);
                action(result.List, result.Page);
            }
        }

        /// <summary>Runs SQL directly with the supplied parameters and maps each row to <typeparamref name="T"/>.</summary>
        public IEnumerable<T> Select<T>(string sql, object param = null, IDbTransaction transaction = null, int? timeout = null)
        {
            return this.Connection.Query<T>(
                sql,
                param,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout
            );
        }

        /// <summary>Asynchronously runs SQL directly with the supplied parameters and maps each row to <typeparamref name="T"/>.</summary>
        public async Task<IEnumerable<T>> SelectAsync<T>(string sql, object param = null, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var commandDefinition = new CommandDefinition(
                commandText: sql,
                parameters: param,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);

            return await this.Connection.QueryAsync<T>(commandDefinition);
        }

        /// <summary>Runs SQL directly with the supplied parameters and returns dynamic rows.</summary>
        public IEnumerable<dynamic> Select(string sql, object param = null, IDbTransaction transaction = null, int? timeout = null)
        {
            return this.Select<dynamic>(sql, param, transaction, timeout);
        }

        /// <summary>Asynchronously runs SQL directly with the supplied parameters and returns dynamic rows.</summary>
        public async Task<IEnumerable<dynamic>> SelectAsync(string sql, object param = null, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            return await this.SelectAsync<dynamic>(sql, param, transaction, timeout, cancellationToken);
        }

        /// <summary>Runs a SQL statement directly with the supplied parameters and returns the affected row count.</summary>
        public int Statement(string sql, object param = null, IDbTransaction transaction = null, int? timeout = null)
        {
            return this.Connection.Execute(sql, param, transaction: transaction, commandTimeout: timeout ?? this.QueryTimeout);
        }

        /// <summary>Asynchronously runs a SQL statement with the supplied parameters and returns the affected row count.</summary>
        public async Task<int> StatementAsync(string sql, object param = null, IDbTransaction transaction = null, int? timeout = null, CancellationToken cancellationToken = default)
        {
            var commandDefinition = new CommandDefinition(
                commandText: sql,
                parameters: param,
                transaction: transaction,
                commandTimeout: timeout ?? this.QueryTimeout,
                cancellationToken: cancellationToken);
            return await this.Connection.ExecuteAsync(commandDefinition);
        }

        private static IEnumerable<T> handleIncludes<T>(Query query, IEnumerable<T> result)
        {
            if (!result.Any())
            {
                return result;
            }

            var canBeProcessed = query.Includes.Any() && result.ElementAt(0) is IDynamicMetaObjectProvider;

            if (!canBeProcessed)
            {
                return result;
            }

            var dynamicResult = result
                .Cast<IDictionary<string, object>>()
                .Select(x => new Dictionary<string, object>(x, StringComparer.OrdinalIgnoreCase))
                .ToList();

            foreach (var include in query.Includes)
            {

                if (include.IsMany)
                {
                    if (include.ForeignKey == null)
                    {
                        // try to guess the default key
                        // I will try to fetch the table name if provided and appending the Id as a convention
                        // Here am using Humanizer package to help getting the singular form of the table

                        var fromTable = query.FromClauses.ForEngineOrDefault(query.EngineScope) as FromClause;

                        if (fromTable == null)
                        {
                            throw new InvalidOperationException($"Cannot guess the foreign key for the included relation '{include.Name}'");
                        }

                        var table = fromTable.Alias ?? fromTable.Table;

                        include.ForeignKey = table.Singularize(false) + "Id";
                    }

                    var localIds = dynamicResult.Where(x => x[include.LocalKey] != null)
                    .Select(x => x[include.LocalKey].ToString())
                    .ToList();

                    if (!localIds.Any())
                    {
                        continue;
                    }

                    var children = include
                        .Query
                        .WhereIn(include.ForeignKey, localIds)
                        .Get()
                        .Cast<IDictionary<string, object>>()
                        .Select(x => new Dictionary<string, object>(x, StringComparer.OrdinalIgnoreCase))
                        .GroupBy(x => x[include.ForeignKey].ToString())
                        .ToDictionary(x => x.Key, x => x.ToList());

                    foreach (var item in dynamicResult)
                    {
                        var localValue = item[include.LocalKey].ToString();
                        item[include.Name] = children.ContainsKey(localValue) ? children[localValue] : new List<Dictionary<string, object>>();
                    }

                    continue;
                }

                if (include.ForeignKey == null)
                {
                    include.ForeignKey = include.Name + "Id";
                }

                var foreignIds = dynamicResult
                    .Where(x => x[include.ForeignKey] != null)
                    .Select(x => x[include.ForeignKey].ToString())
                    .ToList();

                if (!foreignIds.Any())
                {
                    continue;
                }

                var related = include
                    .Query
                    .WhereIn(include.LocalKey, foreignIds)
                    .Get()
                    .Cast<IDictionary<string, object>>()
                    .Select(x => new Dictionary<string, object>(x, StringComparer.OrdinalIgnoreCase))
                    .ToDictionary(x => x[include.LocalKey].ToString());

                foreach (var item in dynamicResult)
                {
                    var foreignValue = item[include.ForeignKey]?.ToString();
                    item[include.Name] = foreignValue != null && related.ContainsKey(foreignValue) ? related[foreignValue] : null;
                }
            }

            return dynamicResult.Cast<T>();
        }

        private static async Task<IEnumerable<T>> handleIncludesAsync<T>(Query query, IEnumerable<T> result, CancellationToken cancellationToken = default)
        {
            if (!result.Any())
            {
                return result;
            }

            var canBeProcessed = query.Includes.Any() && result.ElementAt(0) is IDynamicMetaObjectProvider;

            if (!canBeProcessed)
            {
                return result;
            }

            var dynamicResult = result
                .Cast<IDictionary<string, object>>()
                .Select(x => new Dictionary<string, object>(x, StringComparer.OrdinalIgnoreCase))
                .ToList();

            foreach (var include in query.Includes)
            {
                if (include.IsMany)
                {
                    if (include.ForeignKey == null)
                    {
                        // try to guess the default key
                        // I will try to fetch the table name if provided and appending the Id as a convention
                        // Here am using Humanizer package to help getting the singular form of the table

                        var fromTable = query.FromClauses.ForEngineOrDefault(query.EngineScope) as FromClause;

                        if (fromTable == null)
                        {
                            throw new InvalidOperationException($"Cannot guess the foreign key for the included relation '{include.Name}'");
                        }

                        var table = fromTable.Alias ?? fromTable.Table;

                        include.ForeignKey = table.Singularize(false) + "Id";
                    }

                    var localIds = dynamicResult.Where(x => x[include.LocalKey] != null)
                    .Select(x => x[include.LocalKey].ToString())
                    .ToList();

                    if (!localIds.Any())
                    {
                        continue;
                    }

                    var children = (await include.Query.WhereIn(include.ForeignKey, localIds).GetAsync(cancellationToken: cancellationToken))
                        .Cast<IDictionary<string, object>>()
                        .Select(x => new Dictionary<string, object>(x, StringComparer.OrdinalIgnoreCase))
                        .GroupBy(x => x[include.ForeignKey].ToString())
                        .ToDictionary(x => x.Key, x => x.ToList());

                    foreach (var item in dynamicResult)
                    {
                        var localValue = item[include.LocalKey].ToString();
                        item[include.Name] = children.ContainsKey(localValue) ? children[localValue] : new List<Dictionary<string, object>>();
                    }

                    continue;
                }

                if (include.ForeignKey == null)
                {
                    include.ForeignKey = include.Name + "Id";
                }

                var foreignIds = dynamicResult.Where(x => x[include.ForeignKey] != null)
                    .Select(x => x[include.ForeignKey].ToString())
                    .ToList();

                if (!foreignIds.Any())
                {
                    continue;
                }

                var related = (await include.Query.WhereIn(include.LocalKey, foreignIds).GetAsync(cancellationToken: cancellationToken))
                    .Cast<IDictionary<string, object>>()
                    .Select(x => new Dictionary<string, object>(x, StringComparer.OrdinalIgnoreCase))
                    .ToDictionary(x => x[include.LocalKey].ToString());

                foreach (var item in dynamicResult)
                {
                    var foreignValue = item[include.ForeignKey]?.ToString();
                    item[include.Name] = foreignValue != null && related.ContainsKey(foreignValue) ? related[foreignValue] : null;
                }
            }

            return dynamicResult.Cast<T>();
        }

        /// <summary>Compiles the query and passes the result to <see cref="Logger"/> before returning it.</summary>
        internal SqlResult CompileAndLog(Query query)
        {
            var compiled = this.Compiler.Compile(query);

            this.Logger(compiled);

            return compiled;
        }

        /// <summary>Releases the factory's connection and compiler references.</summary>
        /// <param name="disposing">Whether to dispose the connection before clearing the references.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    Connection.Dispose();
                }

                // TODO: free unmanaged resources (unmanaged objects) and override finalizer
                // TODO: set large fields to null
                Connection = null;
                Compiler = null;
                disposedValue = true;
            }
        }

        // // TODO: override finalizer only if 'Dispose(bool disposing)' has code to free unmanaged resources
        // ~QueryFactory()
        // {
        //     // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        //     Dispose(disposing: false);
        // }

        /// <summary>Disposes the database connection and releases the factory's reference to the compiler.</summary>
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
