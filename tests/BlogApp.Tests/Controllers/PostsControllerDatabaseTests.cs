using BlogApp.Controllers;
using BlogApp.Data.Concrete.EfCore;
using BlogApp.Entity;
using BlogApp.Models;
using BlogApp.Tests.TestSupport;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using System.Security.Claims;

namespace BlogApp.Tests.Controllers
{
    // PostsController actions that end in EF Core async queries, run against SQLite in-memory (ADR 0003).
    // Results are compared without order (Index and List have no OrderBy) and URLs use the stored case
    // (SQLite compares text case-sensitively; the app's SQL Server collation doesn't).
    public sealed class PostsControllerDatabaseTests : IDisposable
    {
        private readonly TestDatabase _database = new();
        private readonly BlogContext _context;
        private readonly PostsController _controller;

        public PostsControllerDatabaseTests()
        {
            // Created before any data is seeded, so it tracks nothing until the action runs.
            _context = _database.CreateContext();
            var httpContext = new DefaultHttpContext();
            _controller = new PostsController(
                new EfPostRepository(_context), new EfCommentRepository(_context), new EfTagRepository(_context))
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                // View() reads TempData, which otherwise comes from RequestServices.
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };
        }

        public void Dispose()
        {
            _context.Dispose();
            _database.Dispose();
        }

        private void SetUser(params Claim[] claims) =>
            _controller.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

        private static User CreateUser(string userName) => new()
        {
            UserName = userName,
            Name = userName,
            Email = $"{userName}@example.com",
            Image = "p1.jpg"
        };

        private static Tag CreateTag(string url) => new() { Text = url, Url = url, Color = TagColor.Primary };

        private static Post CreatePost(User author, string url, bool isActive, params Tag[] tags) => new()
        {
            Title = url,
            Description = url,
            Content = "<p>İçerik</p>",
            Url = url,
            Image = "1.jpg",
            PublishedOn = new DateTime(2026, 12, 1),
            IsActive = isActive,
            User = author,
            Tags = tags.ToList()
        };

        private static IEnumerable<int> PostIds(IEnumerable<Post> posts) => posts.Select(post => post.PostId).Order();

        // Index

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Index_NoTag_ReturnsOnlyActivePostsAsync(string? tag)
        {
            // Arrange: tag comes from InlineData.
            var author = CreateUser("author");
            var firstActivePost = CreatePost(author, "first-active", isActive: true);
            var secondActivePost = CreatePost(author, "second-active", isActive: true);
            var inactivePost = CreatePost(author, "inactive", isActive: false);
            _database.Seed(firstActivePost, secondActivePost, inactivePost);

            // Act
            var result = await _controller.Index(tag!);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<PostsViewModel>(viewResult.Model);
            Assert.Equal(PostIds(new[] { firstActivePost, secondActivePost }), PostIds(model.Posts));
        }

        [Theory]
        [InlineData("backend")]
        [InlineData("web-tasarım")]
        public async Task Index_Tag_ReturnsOnlyActivePostsWithThatTagAsync(string tagUrl)
        {
            // Arrange: tagUrl comes from InlineData.
            var author = CreateUser("author");
            var requestedTag = CreateTag(tagUrl);
            var otherTag = CreateTag("frontend");
            var taggedPost = CreatePost(author, "tagged", isActive: true, requestedTag, otherTag);
            var otherTagPost = CreatePost(author, "other-tag", isActive: true, otherTag);
            var inactiveTaggedPost = CreatePost(author, "inactive-tagged", isActive: false, requestedTag);
            _database.Seed(taggedPost, otherTagPost, inactiveTaggedPost);

            // Act
            var result = await _controller.Index(tagUrl);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<PostsViewModel>(viewResult.Model);
            Assert.Equal(new[] { taggedPost.PostId }, PostIds(model.Posts));
        }

        [Fact]
        public async Task Index_UnknownTag_ReturnsNoPostsAsync()
        {
            // Arrange
            var author = CreateUser("author");
            _database.Seed(CreatePost(author, "tagged", isActive: true, CreateTag("backend")));

            // Act
            var result = await _controller.Index("no-such-tag");

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<PostsViewModel>(viewResult.Model);
            Assert.Empty(model.Posts);
        }

        // Details

        [Theory]
        [InlineData("aspnet-core")]
        [InlineData("web-tasarım")]
        public async Task Details_ExistingUrl_ReturnsPostWithThatUrlAsync(string url)
        {
            // Arrange: url comes from InlineData.
            var author = CreateUser("author");
            var requestedPost = CreatePost(author, url, isActive: true);
            _database.Seed(requestedPost, CreatePost(author, "other-post", isActive: true));

            // Act
            var result = await _controller.Details(url);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Post>(viewResult.Model);
            Assert.Equal(requestedPost.PostId, model.PostId);
            Assert.Equal(url, model.Url);
        }

        // The details page shows the author, the tags, and each comment with its author.
        [Fact]
        public async Task Details_ExistingUrl_LoadsAuthorTagsAndCommentAuthorsAsync()
        {
            // Arrange
            var author = CreateUser("author");
            var commenter = CreateUser("commenter");
            var post = CreatePost(author, "aspnet-core", isActive: true, CreateTag("backend"), CreateTag("frontend"));
            post.Comments.Add(new Comment { Text = "Harika bir yazı!", PublishedOn = new DateTime(2026, 12, 2), User = commenter });
            post.Comments.Add(new Comment { Text = "Teşekkürler.", PublishedOn = new DateTime(2026, 12, 3), User = author });
            _database.Seed(post);

            // Act
            var result = await _controller.Details("aspnet-core");

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Post>(viewResult.Model);
            Assert.Equal("author", model.User.UserName);
            Assert.Equal(new[] { "backend", "frontend" }, model.Tags.Select(tag => tag.Url).Order());
            Assert.Equal(
                new (string?, string?)[] { ("Harika bir yazı!", "commenter"), ("Teşekkürler.", "author") },
                model.Comments.Select(comment => (comment.Text, comment.User.UserName)).Order());
        }

        [Fact]
        public async Task Details_UnknownUrl_ReturnsNotFoundAsync()
        {
            // Arrange
            _database.Seed(CreatePost(CreateUser("author"), "aspnet-core", isActive: true));

            // Act
            var result = await _controller.Details("no-such-post");

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        // Unpublished posts aren't public, not even to their author or an admin (they use List and Edit).
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Details_UnpublishedPost_ReturnsNotFoundForEveryUserAsync(bool signedInAsAdmin)
        {
            // Arrange: signedInAsAdmin comes from InlineData.
            var author = CreateUser("author");
            _database.Seed(CreatePost(author, "draft", isActive: false));
            if (signedInAsAdmin)
            {
                SetUser(
                    new Claim(ClaimTypes.NameIdentifier, author.UserId.ToString()),
                    new Claim(ClaimTypes.Role, "Admin"));
            }

            // Act
            var result = await _controller.Details("draft");

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        // List

        [Fact]
        public async Task List_RegularUser_ReturnsOnlyOwnPostsIncludingInactiveAsync()
        {
            // Arrange
            var currentUser = CreateUser("current");
            var otherUser = CreateUser("other");
            var ownActivePost = CreatePost(currentUser, "own-active", isActive: true);
            var ownInactivePost = CreatePost(currentUser, "own-inactive", isActive: false);
            _database.Seed(ownActivePost, ownInactivePost, CreatePost(otherUser, "other-active", isActive: true));
            SetUser(new Claim(ClaimTypes.NameIdentifier, currentUser.UserId.ToString()));

            // Act
            var result = await _controller.List();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Post>>(viewResult.Model);
            Assert.Equal(PostIds(new[] { ownActivePost, ownInactivePost }), PostIds(model));
        }

        [Fact]
        public async Task List_Admin_ReturnsEveryPostAsync()
        {
            // Arrange
            var admin = CreateUser("admin");
            var otherUser = CreateUser("other");
            var adminPost = CreatePost(admin, "admin-post", isActive: true);
            var otherActivePost = CreatePost(otherUser, "other-active", isActive: true);
            var otherInactivePost = CreatePost(otherUser, "other-inactive", isActive: false);
            _database.Seed(adminPost, otherActivePost, otherInactivePost);
            SetUser(
                new Claim(ClaimTypes.NameIdentifier, admin.UserId.ToString()),
                new Claim(ClaimTypes.Role, "Admin"));

            // Act
            var result = await _controller.List();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Post>>(viewResult.Model);
            Assert.Equal(PostIds(new[] { adminPost, otherActivePost, otherInactivePost }), PostIds(model));
        }
    }
}
