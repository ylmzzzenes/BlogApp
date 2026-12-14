using BlogApp.Controllers;
using BlogApp.Data.Abstract;
using BlogApp.Entity;
using BlogApp.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using System.Security.Claims;
using System.Text.Json;

namespace BlogApp.Tests.Controllers
{
    // Index, Details and List end in ToListAsync/FirstOrDefaultAsync, which a list-backed IQueryable
    // can't run; they need the EF test-provider decision (ADR) and are not covered here.
    // PublishedOn is not asserted: the controller reads DateTime.Now directly (docs/technical-debt.md).
    public class PostsControllerTests
    {
        private readonly Mock<IPostRepository> _postRepositoryMock = new();
        private readonly Mock<ICommentRepository> _commentRepositoryMock = new();
        private readonly Mock<ITagRepository> _tagRepositoryMock = new();
        private readonly PostsController _controller;

        public PostsControllerTests()
        {
            var httpContext = new DefaultHttpContext();
            _controller = new PostsController(
                _postRepositoryMock.Object, _commentRepositoryMock.Object, _tagRepositoryMock.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                // View() reads TempData, which otherwise comes from RequestServices.
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
                // RedirectToAction() reads Url, which otherwise resolves IUrlHelperFactory from RequestServices.
                Url = Mock.Of<IUrlHelper>()
            };
        }

        private void SetUser(params Claim[] claims) =>
            _controller.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

        private void SetRegularUser(int userId) =>
            SetUser(
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "registereduser"),
                new Claim(ClaimTypes.UserData, "p1.jpg"));

        private void SetupPosts(params Post[] posts) =>
            _postRepositoryMock.Setup(repository => repository.Posts).Returns(posts.AsQueryable());

        private void SetupTags(params Tag[] tags) =>
            _tagRepositoryMock.Setup(repository => repository.Tags).Returns(tags.AsQueryable());

        private static Tag CreateTag(int tagId, string url) => new() { TagId = tagId, Text = url, Url = url };

        private static PostCreateViewModel CreateValidModel(bool isActive = false) => new()
        {
            PostId = 5,
            Title = "Updated title",
            Description = "Updated description",
            Content = "<p>Updated content</p>",
            Url = "updated-url",
            IsActive = isActive
        };

        // AddComment

        [Theory]
        [InlineData(1, "Harika bir yazı!")]
        [InlineData(42, "İçerik çok faydalı, teşekkürler.")]
        public void AddComment_AuthenticatedUser_CreatesCommentForPostAndUser(int postId, string text)
        {
            // Arrange: postId and text come from InlineData.
            SetRegularUser(userId: 7);
            Comment? createdComment = null;
            _commentRepositoryMock
                .Setup(repository => repository.CreateComment(It.IsAny<Comment>()))
                .Callback<Comment>(comment => createdComment = comment);

            // Act
            _controller.AddComment(postId, text);

            // Assert
            _commentRepositoryMock.Verify(repository => repository.CreateComment(It.IsAny<Comment>()), Times.Once());
            Assert.NotNull(createdComment);
            Assert.Equal(postId, createdComment.PostId);
            Assert.Equal(7, createdComment.UserId);
            Assert.Equal(text, createdComment.Text);
        }

        [Fact]
        public void AddComment_AuthenticatedUser_ReturnsJsonWithUserNameTextDateAndAvatar()
        {
            // Arrange
            SetRegularUser(userId: 7);
            Comment? createdComment = null;
            _commentRepositoryMock
                .Setup(repository => repository.CreateComment(It.IsAny<Comment>()))
                .Callback<Comment>(comment => createdComment = comment);

            // Act
            var result = _controller.AddComment(1, "Harika bir yazı!");

            // Assert
            // The anonymous payload is read the way the jQuery caller sees it: as JSON.
            using var payload = JsonDocument.Parse(JsonSerializer.Serialize(result.Value));
            var root = payload.RootElement;
            Assert.Equal("registereduser", root.GetProperty("username").GetString());
            Assert.Equal("Harika bir yazı!", root.GetProperty("text").GetString());
            Assert.Equal("p1.jpg", root.GetProperty("avatar").GetString());
            Assert.NotNull(createdComment);
            Assert.Equal(createdComment.PublishedOn, root.GetProperty("PublishedOn").GetDateTime());
        }

        // Create (POST)

        [Fact]
        public async Task Create_InvalidModelState_ReturnsViewWithSameModelWithoutCreatingPostAsync()
        {
            // Arrange
            SetRegularUser(userId: 7);
            var model = CreateValidModel();
            _controller.ModelState.AddModelError(nameof(PostCreateViewModel.Title), "Title is required.");

            // Act
            var result = await _controller.Create(model);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            Assert.Same(model, viewResult.Model);
            _postRepositoryMock.Verify(repository => repository.CreatePost(It.IsAny<Post>()), Times.Never());
        }

        [Fact]
        public async Task Create_ValidModel_CreatesInactivePostForCurrentUserAndRedirectsToIndexAsync()
        {
            // Arrange
            SetRegularUser(userId: 7);
            var model = CreateValidModel();
            Post? createdPost = null;
            _postRepositoryMock
                .Setup(repository => repository.CreatePost(It.IsAny<Post>()))
                .Callback<Post>(post => createdPost = post);

            // Act
            var result = await _controller.Create(model);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.Null(redirectResult.ControllerName);
            _postRepositoryMock.Verify(repository => repository.CreatePost(It.IsAny<Post>()), Times.Once());
            Assert.NotNull(createdPost);
            Assert.Equal(model.Title, createdPost.Title);
            Assert.Equal(model.Description, createdPost.Description);
            Assert.Equal(model.Content, createdPost.Content);
            Assert.Equal(model.Url, createdPost.Url);
            Assert.Equal(7, createdPost.UserId);
            Assert.Equal("1.jpg", createdPost.Image);
            Assert.False(createdPost.IsActive);
        }

        // A new post always waits for approval: the form can't publish it.
        [Fact]
        public async Task Create_ModelRequestsActive_StillCreatesInactivePostAsync()
        {
            // Arrange
            SetRegularUser(userId: 7);
            var model = CreateValidModel(isActive: true);
            Post? createdPost = null;
            _postRepositoryMock
                .Setup(repository => repository.CreatePost(It.IsAny<Post>()))
                .Callback<Post>(post => createdPost = post);

            // Act
            await _controller.Create(model);

            // Assert
            Assert.NotNull(createdPost);
            Assert.False(createdPost.IsActive);
        }

        // Edit (GET)

        [Fact]
        public void Edit_NullId_ReturnsNotFoundWithoutQueryingPosts()
        {
            // Act
            var result = _controller.Edit(null);

            // Assert
            Assert.IsType<NotFoundResult>(result);
            _postRepositoryMock.VerifyGet(repository => repository.Posts, Times.Never());
            _tagRepositoryMock.VerifyGet(repository => repository.Tags, Times.Never());
        }

        [Fact]
        public void Edit_UnknownId_ReturnsNotFound()
        {
            // Arrange
            SetupPosts(new Post { PostId = 1, Url = "existing-post" });

            // Act
            var result = _controller.Edit(99);

            // Assert
            Assert.IsType<NotFoundResult>(result);
            _tagRepositoryMock.VerifyGet(repository => repository.Tags, Times.Never());
        }

        [Fact]
        public void Edit_ExistingId_ReturnsViewWithPostFieldsAndAllTags()
        {
            // Arrange
            // Include() is a no-op on a list-backed IQueryable, and this action queries synchronously.
            var postTag = CreateTag(1, "aspnet-core");
            var otherTag = CreateTag(2, "ef-core");
            var post = new Post
            {
                PostId = 5,
                Title = "Title",
                Description = "Description",
                Content = "<p>Content</p>",
                Url = "post-url",
                IsActive = true,
                Tags = new List<Tag> { postTag }
            };
            SetupPosts(new Post { PostId = 4, Url = "other-post" }, post);
            SetupTags(postTag, otherTag);

            // Act
            var result = _controller.Edit(5);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            var model = Assert.IsType<PostCreateViewModel>(viewResult.Model);
            Assert.Equal(5, model.PostId);
            Assert.Equal("Title", model.Title);
            Assert.Equal("Description", model.Description);
            Assert.Equal("<p>Content</p>", model.Content);
            Assert.Equal("post-url", model.Url);
            Assert.True(model.IsActive);
            Assert.Same(post.Tags, model.Tags);
            var allTags = Assert.IsAssignableFrom<IEnumerable<Tag>>(viewResult.ViewData["Tags"]);
            Assert.Equal(new[] { postTag, otherTag }, allTags);
        }

        // Edit (POST)

        [Fact]
        public void Edit_InvalidModelState_ReturnsViewWithModelAndTagsWithoutSaving()
        {
            // Arrange
            var tag = CreateTag(1, "aspnet-core");
            SetupTags(tag);
            var model = CreateValidModel();
            _controller.ModelState.AddModelError(nameof(PostCreateViewModel.Url), "Url is required.");

            // Act
            var result = _controller.Edit(model, new[] { 1 });

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            Assert.Same(model, viewResult.Model);
            var allTags = Assert.IsAssignableFrom<IEnumerable<Tag>>(viewResult.ViewData["Tags"]);
            Assert.Equal(new[] { tag }, allTags);
            _postRepositoryMock.Verify(
                repository => repository.EditPost(It.IsAny<Post>(), It.IsAny<int[]>()), Times.Never());
        }

        [Fact]
        public void Edit_ValidModel_SavesMappedPostWithTagIdsAndRedirectsToList()
        {
            // Arrange
            SetUser(
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin"));
            var model = CreateValidModel(isActive: true);
            var tagIds = new[] { 1, 3 };
            Post? editedPost = null;
            int[]? savedTagIds = null;
            _postRepositoryMock
                .Setup(repository => repository.EditPost(It.IsAny<Post>(), It.IsAny<int[]>()))
                .Callback<Post, int[]>((post, ids) =>
                {
                    editedPost = post;
                    savedTagIds = ids;
                });

            // Act
            var result = _controller.Edit(model, tagIds);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("List", redirectResult.ActionName);
            Assert.Null(redirectResult.ControllerName);
            _postRepositoryMock.Verify(
                repository => repository.EditPost(It.IsAny<Post>(), It.IsAny<int[]>()), Times.Once());
            Assert.NotNull(editedPost);
            Assert.Equal(model.PostId, editedPost.PostId);
            Assert.Equal(model.Title, editedPost.Title);
            Assert.Equal(model.Description, editedPost.Description);
            Assert.Equal(model.Content, editedPost.Content);
            Assert.Equal(model.Url, editedPost.Url);
            Assert.True(editedPost.IsActive);
            Assert.Same(tagIds, savedTagIds);
        }

        // Unchecking every tag on the form means the post keeps no tags.
        [Fact]
        public void Edit_NoTagsSelected_PassesEmptyTagIds()
        {
            // Arrange
            SetRegularUser(userId: 7);
            var model = CreateValidModel();

            // Act
            _controller.Edit(model, Array.Empty<int>());

            // Assert
            _postRepositoryMock.Verify(
                repository => repository.EditPost(It.IsAny<Post>(), It.Is<int[]>(ids => ids.Length == 0)), Times.Once());
        }
    }
}
