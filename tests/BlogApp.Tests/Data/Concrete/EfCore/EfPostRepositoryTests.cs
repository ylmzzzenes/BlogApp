using BlogApp.Data.Concrete.EfCore;
using BlogApp.Entity;
using BlogApp.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace BlogApp.Tests.Data.Concrete.EfCore
{
    // Runs against SQLite in-memory (ADR 0003). Each test seeds, acts and checks with separate contexts,
    // so the checks read what was actually saved.
    public sealed class EfPostRepositoryTests : IDisposable
    {
        private readonly TestDatabase _database = new();
        private readonly BlogContext _context;
        private readonly EfPostRepository _repository;

        public EfPostRepositoryTests()
        {
            _context = _database.CreateContext();
            _repository = new EfPostRepository(_context);
        }

        public void Dispose()
        {
            _context.Dispose();
            _database.Dispose();
        }

        private static Tag CreateTag(string url) => new() { Text = url, Url = url, Color = TagColor.Primary };

        private static Post CreateStoredPost(params Tag[] tags) => new()
        {
            Title = "Old title",
            Description = "Old description",
            Content = "<p>Old content</p>",
            Url = "old-url",
            Image = "2.jpg",
            PublishedOn = new DateTime(2026, 12, 1, 10, 30, 0),
            IsActive = false,
            User = new User { UserName = "author", Name = "Author", Email = "author@example.com" },
            Tags = tags.ToList()
        };

        // The edit form's fields, as the controller builds them.
        private static Post CreateEdit(int postId) => new()
        {
            PostId = postId,
            Title = "Yeni başlık",
            Description = "Yeni açıklama",
            Content = "<p>Yeni içerik</p>",
            Url = "yeni-url",
            IsActive = true
        };

        private Post LoadPost(int postId)
        {
            using var context = _database.CreateContext();
            return context.Posts.AsNoTracking().Include(post => post.Tags).Single(post => post.PostId == postId);
        }

        private static IEnumerable<int> TagIds(Post post) => post.Tags.Select(tag => tag.TagId).Order();

        [Fact]
        public void EditPost_ExistingPost_SavesEditableFields()
        {
            // Arrange
            var storedPost = CreateStoredPost();
            _database.Seed(storedPost);
            var edit = CreateEdit(storedPost.PostId);

            // Act
            _repository.EditPost(edit, Array.Empty<int>());

            // Assert
            var savedPost = LoadPost(storedPost.PostId);
            Assert.Equal("Yeni başlık", savedPost.Title);
            Assert.Equal("Yeni açıklama", savedPost.Description);
            Assert.Equal("<p>Yeni içerik</p>", savedPost.Content);
            Assert.Equal("yeni-url", savedPost.Url);
            Assert.True(savedPost.IsActive);
        }

        // The edit form doesn't carry these, so an edit must not reset them.
        [Fact]
        public void EditPost_ExistingPost_KeepsAuthorImageAndPublishDate()
        {
            // Arrange
            var storedPost = CreateStoredPost();
            _database.Seed(storedPost);
            var edit = CreateEdit(storedPost.PostId);

            // Act
            _repository.EditPost(edit, Array.Empty<int>());

            // Assert
            var savedPost = LoadPost(storedPost.PostId);
            Assert.Equal(storedPost.UserId, savedPost.UserId);
            Assert.Equal("2.jpg", savedPost.Image);
            Assert.Equal(new DateTime(2026, 12, 1, 10, 30, 0), savedPost.PublishedOn);
        }

        [Fact]
        public void EditPost_TagIds_ReplacesTagsWithExactlyThoseTags()
        {
            // Arrange
            var removedTag = CreateTag("backend");
            var keptTag = CreateTag("frontend");
            var addedTag = CreateTag("php");
            var storedPost = CreateStoredPost(removedTag, keptTag);
            _database.Seed(storedPost, addedTag);

            // Act
            _repository.EditPost(CreateEdit(storedPost.PostId), new[] { keptTag.TagId, addedTag.TagId });

            // Assert
            Assert.Equal(new[] { keptTag.TagId, addedTag.TagId }.Order(), TagIds(LoadPost(storedPost.PostId)));
        }

        [Fact]
        public void EditPost_NoTagIds_RemovesEveryTagButKeepsTheTags()
        {
            // Arrange
            var firstTag = CreateTag("backend");
            var secondTag = CreateTag("frontend");
            var storedPost = CreateStoredPost(firstTag, secondTag);
            _database.Seed(storedPost);

            // Act
            _repository.EditPost(CreateEdit(storedPost.PostId), Array.Empty<int>());

            // Assert
            Assert.Empty(LoadPost(storedPost.PostId).Tags);
            using var context = _database.CreateContext();
            Assert.Equal(2, context.Tags.Count());
        }

        [Fact]
        public void EditPost_UnknownPostId_ChangesNothing()
        {
            // Arrange
            var tag = CreateTag("backend");
            var storedPost = CreateStoredPost(tag);
            _database.Seed(storedPost);
            var edit = CreateEdit(storedPost.PostId + 100);

            // Act
            _repository.EditPost(edit, Array.Empty<int>());

            // Assert
            var unchangedPost = LoadPost(storedPost.PostId);
            Assert.Equal("Old title", unchangedPost.Title);
            Assert.False(unchangedPost.IsActive);
            Assert.Equal(new[] { tag.TagId }, TagIds(unchangedPost));
            using var context = _database.CreateContext();
            Assert.Equal(1, context.Posts.Count());
        }
    }
}
