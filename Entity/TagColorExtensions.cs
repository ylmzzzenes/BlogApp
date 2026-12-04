namespace BlogApp.Entity
{
    public static class TagColorExtensions
    {
        // Bootstrap theme color names are lowercase and case-sensitive.
        public static string ToCssClassName(this TagColor color) => color switch
        {
            TagColor.Primary => "primary",
            TagColor.Danger => "danger",
            TagColor.Warning => "warning",
            TagColor.Success => "success",
            TagColor.Secondary => "secondary",
            TagColor.Info => "info",
            _ => string.Empty
        };
    }
}
