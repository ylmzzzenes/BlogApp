using BlogApp.Data.Concrete.EfCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BlogApp.Tests.TestSupport
{
    // A SQLite in-memory database for one test (ADR 0003). The database lives as long as the open connection.
    // Arrange with Seed and act with a context from CreateContext: separate contexts, so navigation properties
    // are only filled when the code under test loads them.
    public sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;

        public TestDatabase()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            using var context = CreateContext();
            context.Database.EnsureCreated();
        }

        public BlogContext CreateContext() =>
            new(new DbContextOptionsBuilder<BlogContext>().UseSqlite(_connection).Options);

        // Saves the entities, and everything they reference, in a context of its own. Generated IDs are
        // written back to the given instances.
        public void Seed(params object[] entities)
        {
            using var context = CreateContext();
            context.AddRange(entities);
            context.SaveChanges();
        }

        public void Dispose() => _connection.Dispose();
    }
}
