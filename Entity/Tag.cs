using System.ComponentModel.DataAnnotations;

namespace BlogApp.Entity
{
    // Stored as int: keep these values stable.
    public enum TagColor
    {
        Primary = 0,
        Danger = 1,
        Warning = 2,
        Success = 3,
        Secondary = 4,
        Info = 5
    }
    public class Tag
    {
   
        public int TagId { get; set; }
        public string? Text { get; set; }
        public string? Url { get; set; }
        public TagColor? Color { get; set; }
        public List<Post> Posts { get; set; } = new List<Post>();
    }
}
