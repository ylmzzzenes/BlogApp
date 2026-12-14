using BlogApp.Data.Concrete.EfCore;
using BlogApp.Entity;
using BlogApp.Tests.TestSupport;
using BlogApp.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;

namespace BlogApp.Tests.ViewComponents
{
    // The "New Posts" sidebar. Runs against SQLite in-memory (ADR 0003): the component ends in ToListAsync.
    public sealed class NewPostsTests : IDisposable
    {
        private readonly TestDatabase _database = new();
        private readonly BlogContext _context;
        private readonly NewPosts _component;

        public NewPostsTests()
        {
            _context = _database.CreateContext();
            _component = new NewPosts(new EfPostRepository(_context));
        }

        public void Dispose()
        {
            _context.Dispose();
            _database.Dispose();
        }

        private static Post CreatePost(User author, string url, bool isActive, int day) => new()
        {
            Title = url,
            Url = url,
            IsActive = isActive,
            PublishedOn = new DateTime(2026, 12, day),
            User = author
        };

        private static List<string?> Urls(IViewComponentResult result)
        {
            var viewResult = Assert.IsType<ViewViewComponentResult>(result);
            var posts = Assert.IsAssignableFrom<IEnumerable<Post>>(viewResult.ViewData!.Model);
            return posts.Select(post => post.Url).ToList();
        }

        // Unpublished posts aren't public, so the sidebar doesn't link to them (Details returns 404 for them).
        [Fact]
        public async Task InvokeAsync_UnpublishedPostIsNewest_ListsOnlyPublishedPostsAsync()
        {
            // Arrange
            var author = new User { UserName = "author" };
            _database.Seed(
                CreatePost(author, "published", isActive: true, day: 1),
                CreatePost(author, "draft", isActive: false, day: 2));

            // Act
            var result = await _component.InvokeAsync();

            // Assert
            Assert.Equal(new[] { "published" }, Urls(result));
        }

        // The filter applies before the limit: an unpublished post doesn't take one of the five places.
        [Fact]
        public async Task InvokeAsync_SixPublishedPosts_ListsFiveNewestPublishedNewestFirstAsync()
        {
            // Arrange
            var author = new User { UserName = "author" };
            _database.Seed(
                CreatePost(author, "day-1", isActive: true, day: 1),
                CreatePost(author, "day-2", isActive: true, day: 2),
                CreatePost(author, "day-3", isActive: true, day: 3),
                CreatePost(author, "day-4", isActive: true, day: 4),
                CreatePost(author, "day-5", isActive: true, day: 5),
                CreatePost(author, "day-6", isActive: true, day: 6),
                CreatePost(author, "draft-day-7", isActive: false, day: 7));

            // Act
            var result = await _component.InvokeAsync();

            // Assert
            Assert.Equal(new[] { "day-6", "day-5", "day-4", "day-3", "day-2" }, Urls(result));
        }
    }
}
