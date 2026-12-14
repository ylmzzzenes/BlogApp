using BlogApp.Models;
using System.ComponentModel.DataAnnotations;

namespace BlogApp.Tests.Models
{
    // The controller tests add ModelState errors by hand; these tests check the data annotations that
    // MVC model validation uses for the Create and Edit forms.
    public class PostCreateViewModelTests
    {
        private static PostCreateViewModel CreateValidModel() => new()
        {
            Title = "Başlık",
            Description = "Açıklama",
            Content = "<p>İçerik</p>",
            Url = "yeni-yazi"
        };

        private static List<ValidationResult> Validate(PostCreateViewModel model)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            return results;
        }

        // PostId, IsActive and Tags keep their defaults: they aren't required.
        [Fact]
        public void Validate_RequiredFieldsSet_HasNoErrors()
        {
            // Arrange
            var model = CreateValidModel();

            // Act
            var results = Validate(model);

            // Assert
            Assert.Empty(results);
        }

        [Theory]
        [InlineData(nameof(PostCreateViewModel.Title), null)]
        [InlineData(nameof(PostCreateViewModel.Title), "")]
        [InlineData(nameof(PostCreateViewModel.Title), "   ")]
        [InlineData(nameof(PostCreateViewModel.Description), null)]
        [InlineData(nameof(PostCreateViewModel.Description), "")]
        [InlineData(nameof(PostCreateViewModel.Content), null)]
        [InlineData(nameof(PostCreateViewModel.Content), "")]
        [InlineData(nameof(PostCreateViewModel.Url), null)]
        [InlineData(nameof(PostCreateViewModel.Url), "")]
        public void Validate_RequiredFieldMissingOrBlank_HasOneErrorForThatField(string propertyName, string? value)
        {
            // Arrange: propertyName and value come from InlineData.
            var model = CreateValidModel();
            typeof(PostCreateViewModel).GetProperty(propertyName)!.SetValue(model, value);

            // Act
            var results = Validate(model);

            // Assert
            var result = Assert.Single(results);
            Assert.Equal(new[] { propertyName }, result.MemberNames);
        }
    }
}
