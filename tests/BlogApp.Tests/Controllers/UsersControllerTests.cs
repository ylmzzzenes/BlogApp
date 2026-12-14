using BlogApp.Controllers;
using BlogApp.Data.Abstract;
using BlogApp.Entity;
using BlogApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using System.Security.Claims;

namespace BlogApp.Tests.Controllers
{
    public class UsersControllerTests
    {
        private const string InvalidCredentialsMessage = "Kullanıcı adı veya şifre yanlış";

        private readonly Mock<IUserRepository> _userRepositoryMock = new();
        private readonly Mock<IAuthenticationService> _authenticationServiceMock = new();
        private readonly UsersController _controller;

        public UsersControllerTests()
        {
            // HttpContext.SignInAsync/SignOutAsync resolve IAuthenticationService from RequestServices,
            // so this mock observes any sign-in attempt without a real authentication stack.
            var serviceProviderMock = new Mock<IServiceProvider>();
            serviceProviderMock
                .Setup(provider => provider.GetService(typeof(IAuthenticationService)))
                .Returns(_authenticationServiceMock.Object);

            var httpContext = new DefaultHttpContext { RequestServices = serviceProviderMock.Object};
            _controller = new UsersController(_userRepositoryMock.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                // View() reads TempData, which otherwise comes from RequestServices.
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
                // RedirectToAction() reads Url, which otherwise resolves IUrlHelperFactory from RequestServices.
                Url = Mock.Of<IUrlHelper>()
            };
        }

        // Login is synchronous (FirstOrDefault), so a list-backed IQueryable is a faithful stand-in.
        private void SetupUsers(params User[] users) =>
            _userRepositoryMock.Setup(repository => repository.Users).Returns(users.AsQueryable());

        private static User CreateRegisteredUser() => new()
        {
            UserId = 1,
            UserName = "registereduser",
            Name = "Registered User",
            Email = "registered@example.com",
            Password = "secret1",
            Image = "p1.jpg"
        };

        // Records SignOutAsync/SignInAsync calls in the order they happen.
        private List<string> RecordAuthenticationCalls()
        {
            var calls = new List<string>();
            _authenticationServiceMock
                .Setup(service => service.SignOutAsync(
                    It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<AuthenticationProperties?>()))
                .Callback(() => calls.Add(nameof(IAuthenticationService.SignOutAsync)))
                .Returns(Task.CompletedTask);
            _authenticationServiceMock
                .Setup(service => service.SignInAsync(
                    It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()))
                .Callback(() => calls.Add(nameof(IAuthenticationService.SignInAsync)))
                .Returns(Task.CompletedTask);
            return calls;
        }

        [Fact]
        public void Login_AuthenticatedUser_RedirectsToPostsIndex()
        {
            // Arrange
            var authenticatedIdentity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "registereduser") },
                CookieAuthenticationDefaults.AuthenticationScheme);
            _controller.HttpContext.User = new ClaimsPrincipal(authenticatedIdentity);

            // Act
            var result = _controller.Login();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.Equal("Posts", redirectResult.ControllerName);
        }

        [Fact]
        public void Login_AnonymousUser_ReturnsLoginView()
        {
            // Arrange
            _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

            // Act
            var result = _controller.Login();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            Assert.Null(viewResult.Model);
        }

        [Fact]
        public async Task Logout_Always_SignsOutWithCookieSchemeAndRedirectsToLoginAsync()
        {
            // Arrange
            _authenticationServiceMock
                .Setup(service => service.SignOutAsync(
                    It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<AuthenticationProperties?>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Logout();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
            Assert.Equal("Users", redirectResult.ControllerName);
            _authenticationServiceMock.Verify(service => service.SignOutAsync(
                It.IsAny<HttpContext>(),
                CookieAuthenticationDefaults.AuthenticationScheme,
                It.IsAny<AuthenticationProperties?>()), Times.Once());
            _authenticationServiceMock.Verify(service => service.SignInAsync(
                It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()),
                Times.Never());
        }

        [Fact]
        public async Task Login_InvalidModelState_ReturnsViewWithSameModelWithoutQueryingUsersAsync()
        {
            // Arrange
            var model = new LoginViewModel { Email = "not-an-email", Password = "" };
            _controller.ModelState.AddModelError(nameof(LoginViewModel.Email), "Invalid email.");

            // Act
            var result = await _controller.Login(model);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            Assert.Same(model, viewResult.Model);
            Assert.False(_controller.ModelState.IsValid);
            _userRepositoryMock.VerifyGet(repository => repository.Users, Times.Never());
            _authenticationServiceMock.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("unknown@example.com", "secret1")]
        [InlineData("registered@example.com", "wrongpass")]
        [InlineData("unknown@example.com", "wrongpass")]
        public async Task Login_NoUserMatchesEmailAndPassword_ReturnsViewWithCredentialsErrorAsync(string email, string password)
        {
            // Arrange
            SetupUsers(CreateRegisteredUser());
            var model = new LoginViewModel { Email = email, Password = password };

            // Act
            var result = await _controller.Login(model);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Same(model, viewResult.Model);
            var modelError = Assert.Single(_controller.ModelState[string.Empty]!.Errors);
            Assert.Equal(InvalidCredentialsMessage, modelError.ErrorMessage);
            _userRepositoryMock.VerifyGet(repository => repository.Users, Times.Once());
            _authenticationServiceMock.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Login_ValidCredentials_SignsInWithUserClaimsAndRedirectsToPostsIndexAsync()
        {
            // Arrange
            SetupUsers(CreateRegisteredUser());
            var model = new LoginViewModel { Email = "registered@example.com", Password = "secret1" };

            string? signInScheme = null;
            ClaimsPrincipal? signedInPrincipal = null;
            AuthenticationProperties? signInProperties = null;
            _authenticationServiceMock
                .Setup(service => service.SignInAsync(
                    It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()))
                .Callback<HttpContext, string?, ClaimsPrincipal, AuthenticationProperties?>((_, scheme, principal, properties) =>
                {
                    signInScheme = scheme;
                    signedInPrincipal = principal;
                    signInProperties = properties;
                })
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Login(model);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.Equal("Posts", redirectResult.ControllerName);

            _authenticationServiceMock.Verify(service => service.SignInAsync(
                It.IsAny<HttpContext>(),
                CookieAuthenticationDefaults.AuthenticationScheme,
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<AuthenticationProperties?>()), Times.Once());
            Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, signInScheme);

            Assert.NotNull(signedInPrincipal);
            var identity = Assert.IsType<ClaimsIdentity>(signedInPrincipal.Identity);
            Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, identity.AuthenticationType);
            Assert.True(identity.IsAuthenticated);
            Assert.Equal("1", signedInPrincipal.FindFirstValue(ClaimTypes.NameIdentifier));
            Assert.Equal("registereduser", signedInPrincipal.FindFirstValue(ClaimTypes.Name));
            Assert.Equal("Registered User", signedInPrincipal.FindFirstValue(ClaimTypes.GivenName));
            Assert.Equal("p1.jpg", signedInPrincipal.FindFirstValue(ClaimTypes.UserData));
            // The registered user is not the admin account, so no role claim is issued.
            Assert.False(signedInPrincipal.HasClaim(claim => claim.Type == ClaimTypes.Role));

            Assert.NotNull(signInProperties);
            Assert.True(signInProperties.IsPersistent);
        }

        [Fact]
        public async Task Login_ValidCredentials_SignsOutBeforeSigningInAsync()
        {
            // Arrange
            SetupUsers(CreateRegisteredUser());
            var model = new LoginViewModel { Email = "registered@example.com", Password = "secret1" };
            var calls = RecordAuthenticationCalls();

            // Act
            await _controller.Login(model);

            // Assert
            Assert.Equal(
                new[] { nameof(IAuthenticationService.SignOutAsync), nameof(IAuthenticationService.SignInAsync) },
                calls);
        }

        [Fact]
        public async Task Login_AdminCredentials_SignsInWithAdminRoleClaimAsync()
        {
            // Arrange
            // The admin account is identified by the email hardcoded in UsersController.Login.
            var adminUser = new User
            {
                UserId = 2,
                UserName = "adminuser",
                Name = "Admin User",
                Email = "enesyilmaz.ey3@gmail.com",
                Password = "adminpass",
                Image = "p2.jpg"
            };
            SetupUsers(CreateRegisteredUser(), adminUser);
            var model = new LoginViewModel { Email = adminUser.Email, Password = adminUser.Password };

            ClaimsPrincipal? signedInPrincipal = null;
            _authenticationServiceMock
                .Setup(service => service.SignInAsync(
                    It.IsAny<HttpContext>(), It.IsAny<string?>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties?>()))
                .Callback<HttpContext, string?, ClaimsPrincipal, AuthenticationProperties?>((_, _, principal, _) => signedInPrincipal = principal)
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Login(model);

            // Assert
            Assert.IsType<RedirectToActionResult>(result);
            Assert.NotNull(signedInPrincipal);
            Assert.Equal("2", signedInPrincipal.FindFirstValue(ClaimTypes.NameIdentifier));
            var roleClaim = Assert.Single(signedInPrincipal.FindAll(ClaimTypes.Role));
            Assert.Equal("Admin", roleClaim.Value);
            Assert.True(signedInPrincipal.IsInRole("Admin"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Profile_MissingUserName_ReturnsNotFoundWithoutQueryingUsers(string? userName)
        {
            // Arrange: the user name comes from InlineData.

            // Act
            var result = _controller.Profile(userName!);

            // Assert
            Assert.IsType<NotFoundResult>(result);
            _userRepositoryMock.VerifyGet(repository => repository.Users, Times.Never());
        }

        [Fact]
        public void Profile_UnknownUserName_ReturnsNotFound()
        {
            // Arrange
            SetupUsers(CreateRegisteredUser());

            // Act
            var result = _controller.Profile("unknownuser");

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public void Profile_ExistingUserName_ReturnsViewWithThatUser()
        {
            // Arrange
            // Include() is a no-op on a list-backed IQueryable, and Profile queries synchronously.
            var otherUser = new User { UserId = 3, UserName = "otheruser", Email = "other@example.com" };
            var registeredUser = CreateRegisteredUser();
            SetupUsers(otherUser, registeredUser);

            // Act
            var result = _controller.Profile("registereduser");

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            Assert.Same(registeredUser, viewResult.Model);
        }

        [Fact]
        public async Task Register_InvalidModelState_ReturnsViewWithSameModelWithoutCreatingUserAsync()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                UserName = "newuser",
                Email = "new@example.com",
                Password = "secret1",
                ConfirmPassword = "different"
            };
            _controller.ModelState.AddModelError(nameof(RegisterViewModel.ConfirmPassword), "Passwords do not match.");

            // Act
            var result = await _controller.Register(model);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Null(viewResult.ViewName);
            Assert.Same(model, viewResult.Model);
            _userRepositoryMock.VerifyGet(repository => repository.Users, Times.Never());
            _userRepositoryMock.Verify(repository => repository.CreateUser(It.IsAny<User>()), Times.Never());
        }
    }
}
