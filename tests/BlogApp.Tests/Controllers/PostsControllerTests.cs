using BlogApp.Controllers;
using BlogApp.Data.Abstract;
using BlogApp.Entity;
using BlogApp.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;

namespace BlogApp.Tests.Controllers
{
    // Index, Details and List end in ToListAsync/FirstOrDefaultAsync, which a list-backed IQueryable
    // can't run. They are covered in PostsControllerDatabaseTests (SQLite in-memory, ADR 0003).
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

        // CreateValidModel edits post 5, and Edit (POST) loads the stored post before saving.
        private void SetupExistingPost(bool isActive = false) =>
            SetupPosts(new Post { PostId = 5, Title = "Old title", Url = "old-url", IsActive = isActive });

        private static PostCreateViewModel CreateValidModel(bool isActive = false) => new()
        {
            PostId = 5,
            Title = "Updated title",
            Description = "Updated description",
            Content = "<p>Updated content</p>",
            Url = "updated-url",
            IsActive = isActive
        };

        // Details

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Details_NullOrEmptyUrl_ReturnsNotFoundWithoutQueryingPostsAsync(string? url)
        {
            // Arrange: url comes from InlineData.

            // Act
            var result = await _controller.Details(url!);

            // Assert
            Assert.IsType<NotFoundResult>(result);
            _postRepositoryMock.VerifyGet(repository => repository.Posts, Times.Never());
        }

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
            // The anonymous payload is read the way the jQuery caller sees it. MVC serializes JSON with the
            // web defaults (camelCase), and Views/Posts/Details.cshtml reads comment.publishedOn.
            using var payload = JsonDocument.Parse(
                JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            var root = payload.RootElement;
            Assert.Equal("registereduser", root.GetProperty("username").GetString());
            Assert.Equal("Harika bir yazı!", root.GetProperty("text").GetString());
            Assert.Equal("p1.jpg", root.GetProperty("avatar").GetString());
            Assert.NotNull(createdComment);
            Assert.Equal(createdComment.PublishedOn, root.GetProperty("publishedOn").GetDateTime());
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

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(99)]
        public void Edit_UnknownId_ReturnsNotFound(int id)
        {
            // Arrange: id comes from InlineData.
            SetupPosts(new Post { PostId = 1, Url = "existing-post" });

            // Act
            var result = _controller.Edit(id);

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

        // The edit form checks a tag's box when model.Tags contains it, and lists every tag from ViewBag.Tags.
        [Fact]
        public void Edit_PostWithoutTags_ReturnsNoSelectedTagsAndAllTagsToChooseFrom()
        {
            // Arrange
            var firstTag = CreateTag(1, "aspnet-core");
            var secondTag = CreateTag(2, "ef-core");
            SetupPosts(new Post { PostId = 5, Title = "Title", Url = "post-url" });
            SetupTags(firstTag, secondTag);

            // Act
            var result = _controller.Edit(5);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<PostCreateViewModel>(viewResult.Model);
            Assert.Empty(model.Tags);
            var allTags = Assert.IsAssignableFrom<IEnumerable<Tag>>(viewResult.ViewData["Tags"]);
            Assert.Equal(new[] { firstTag, secondTag }, allTags);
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
            SetupExistingPost();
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
            SetupExistingPost();
            var model = CreateValidModel();

            // Act
            _controller.Edit(model, Array.Empty<int>());

            // Assert
            _postRepositoryMock.Verify(
                repository => repository.EditPost(It.IsAny<Post>(), It.Is<int[]>(ids => ids.Length == 0)), Times.Once());
        }

        // Only an admin's form has the IsActive checkbox (Views/Posts/Edit.cshtml), so an admin can publish
        // and unpublish. The stored value is the opposite, so the test shows that the form's value wins.
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Edit_AdminUser_SavesIsActiveFromForm(bool isActive)
        {
            // Arrange: isActive comes from InlineData.
            SetUser(
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin"));
            SetupExistingPost(isActive: !isActive);
            var model = CreateValidModel(isActive);
            Post? editedPost = null;
            _postRepositoryMock
                .Setup(repository => repository.EditPost(It.IsAny<Post>(), It.IsAny<int[]>()))
                .Callback<Post, int[]>((post, _) => editedPost = post);

            // Act
            _controller.Edit(model, new[] { 1 });

            // Assert
            Assert.NotNull(editedPost);
            Assert.Equal(isActive, editedPost.IsActive);
        }

        // A non-admin's form has no IsActive checkbox, so a missing field binds to false, and a crafted
        // value can't be trusted either: the stored value stays in both directions.
        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void Edit_RegularUser_KeepsStoredIsActive(bool storedIsActive, bool postedIsActive)
        {
            // Arrange: storedIsActive and postedIsActive come from InlineData.
            SetRegularUser(userId: 7);
            SetupExistingPost(storedIsActive);
            var model = CreateValidModel(postedIsActive);
            Post? editedPost = null;
            _postRepositoryMock
                .Setup(repository => repository.EditPost(It.IsAny<Post>(), It.IsAny<int[]>()))
                .Callback<Post, int[]>((post, _) => editedPost = post);

            // Act
            _controller.Edit(model, new[] { 1 });

            // Assert
            Assert.NotNull(editedPost);
            Assert.Equal(storedIsActive, editedPost.IsActive);
        }

        [Fact]
        public void Edit_UnknownPostId_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            SetUser(
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin"));
            SetupPosts(new Post { PostId = 1, Url = "other-post" });
            var model = CreateValidModel();

            // Act
            var result = _controller.Edit(model, new[] { 1 });

            // Assert
            Assert.IsType<NotFoundResult>(result);
            _postRepositoryMock.Verify(
                repository => repository.EditPost(It.IsAny<Post>(), It.IsAny<int[]>()), Times.Never());
        }

        // Attributes

        // Every action that creates or changes data, or shows a form for it, requires sign-in, for any role.
        // Index and Details stay public. Post ownership isn't checked yet (docs/technical-debt.md).
        [Theory]
        [InlineData(nameof(PostsController.AddComment), new[] { typeof(int), typeof(string) })]
        [InlineData(nameof(PostsController.Create), new Type[0])]
        [InlineData(nameof(PostsController.Create), new[] { typeof(PostCreateViewModel) })]
        [InlineData(nameof(PostsController.List), new Type[0])]
        [InlineData(nameof(PostsController.Edit), new[] { typeof(int?) })]
        [InlineData(nameof(PostsController.Edit), new[] { typeof(PostCreateViewModel), typeof(int[]) })]
        public void Action_ProtectedOperation_RequiresSignedInUser(string actionName, Type[] parameterTypes)
        {
            // Arrange: actionName and parameterTypes come from InlineData.
            var action = GetAction(actionName, parameterTypes);

            // Act
            var authorizeAttributes = action.GetCustomAttributes<AuthorizeAttribute>();

            // Assert
            var authorizeAttribute = Assert.Single(authorizeAttributes);
            Assert.Null(authorizeAttribute.Roles);
            Assert.Null(authorizeAttribute.Policy);
            Assert.False(action.IsDefined(typeof(AllowAnonymousAttribute)));
        }

        [Theory]
        [InlineData(nameof(PostsController.AddComment), new[] { typeof(int), typeof(string) })]
        [InlineData(nameof(PostsController.Create), new[] { typeof(PostCreateViewModel) })]
        [InlineData(nameof(PostsController.Edit), new[] { typeof(PostCreateViewModel), typeof(int[]) })]
        public void Action_ChangesData_AcceptsOnlyPost(string actionName, Type[] parameterTypes)
        {
            // Arrange: actionName and parameterTypes come from InlineData.
            var action = GetAction(actionName, parameterTypes);

            // Act
            var httpMethods = action.GetCustomAttributes<HttpMethodAttribute>()
                .SelectMany(attribute => attribute.HttpMethods);

            // Assert
            Assert.Equal(new[] { "POST" }, httpMethods);
        }

        // The actions are overloaded, so they are found by name and parameter types.
        private static MethodInfo GetAction(string actionName, Type[] parameterTypes)
        {
            var action = typeof(PostsController).GetMethod(actionName, parameterTypes);
            Assert.NotNull(action);
            return action;
        }
    }
}
