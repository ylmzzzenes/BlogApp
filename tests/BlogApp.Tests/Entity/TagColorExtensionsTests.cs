using BlogApp.Entity;

namespace BlogApp.Tests.Entity
{
    public class TagColorExtensionsTests
    {
        // Expected names are Bootstrap 5 theme colors (bg-*, text-*), which are lowercase.
        [Theory]
        [InlineData(TagColor.Primary, "primary")]
        [InlineData(TagColor.Danger, "danger")]
        [InlineData(TagColor.Warning, "warning")]
        [InlineData(TagColor.Success, "success")]
        [InlineData(TagColor.Secondary, "secondary")]
        [InlineData(TagColor.Info, "info")]
        public void ToCssClassName_DefinedColor_ReturnsLowercaseBootstrapName(TagColor color, string expected)
        {
            // Arrange: color and expected come from InlineData.

            // Act
            var actual = color.ToCssClassName();

            // Assert
            Assert.Equal(expected, actual);
        }

        // Guards the rule that every new TagColor member needs a CSS mapping.
        [Fact]
        public void ToCssClassName_EveryDefinedColor_ReturnsNonEmptyLowercaseName()
        {
            // Arrange
            var colors = Enum.GetValues<TagColor>();

            // Act
            var classNames = colors.Select(color => color.ToCssClassName()).ToList();

            // Assert
            Assert.All(classNames, className =>
            {
                Assert.False(string.IsNullOrWhiteSpace(className));
                Assert.Equal(className.ToLowerInvariant(), className);
            });
        }

        // An out-of-range stored int must not break page rendering: no class is emitted.
        [Theory]
        [InlineData(-1)]
        [InlineData(6)]
        [InlineData(int.MaxValue)]
        public void ToCssClassName_UndefinedValue_ReturnsEmptyString(int value)
        {
            // Arrange
            var color = (TagColor)value;

            // Act
            var actual = color.ToCssClassName();

            // Assert
            Assert.Equal(string.Empty, actual);
        }

        // A non-null default TagColor is Primary (value 0); an unset Tag.Color is null instead.
        [Fact]
        public void ToCssClassName_DefaultValue_ReturnsPrimary()
        {
            // Arrange
            var color = default(TagColor);

            // Act
            var actual = color.ToCssClassName();

            // Assert
            Assert.Equal("primary", actual);
        }
    }
}
