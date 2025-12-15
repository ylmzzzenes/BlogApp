using BlogApp.Entity;
using Microsoft.EntityFrameworkCore;

namespace BlogApp.Data.Concrete.EfCore
{
    public class SeedData
    {
        public static void TestVerileriniDoldur(IApplicationBuilder app)
        {
            var context = app.ApplicationServices.CreateScope().ServiceProvider.GetService<BlogContext>();

            if( context != null )
            {
                if (context.Database.GetPendingMigrations().Any())
                {
                    context.Database.Migrate();
                }
                if (!context.Tags.Any())
                {
                    context.Tags.AddRange(
                        new Tag { Text = "web programlama" },
                        new Tag { Text = "backend" },
                        new Tag { Text = "frontend" },
                        new Tag { Text = "fullstack" },
                        new Tag { Text = "php" }
                        );
                    context.SaveChanges();
                }
                
                if (!context.Users.Any())
                {
                    context.Users.AddRange(
                        new User { UserName="EnesYılmaz" },
                        new User { UserName= "SultanYılmaz" },
                        new User { UserName= "YasinYılmaz" },
                        new User { UserName= "EsraYılmaz" },
                        new User { UserName= "YusufYılmaz" }
                        );
                    context.SaveChanges();
                }

                if (!context.Posts.Any())
                {
                    context.Posts.AddRange(
                        new Post
                        {
                            Title = "Asp.Net Core ",
                            Content = "Asp.Net Core Dersleri",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-10),
                            Image = "1.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 1
                        },
                        new Post
                        {
                            Title = "PHP ",
                            Content = "PHP  Dersleri",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-20),
                            Image="2.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 2
                        },
                        new Post
                        {
                            Title = "Django",
                            Content = "Django Dersleri",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-5),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 3
                        }
                        );
                    context.SaveChanges();
                }
            }
        }
    }
}
