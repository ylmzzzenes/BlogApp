using BlogApp.Entity;
using Microsoft.EntityFrameworkCore;

namespace BlogApp.Data.Concrete.EfCore
{
    public class SeedData
    {
        public static void SeedTestData(IApplicationBuilder app)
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
                        new Tag { Text = "web programlama", Url="Web Programlama", Color= TagColor.Warning},
                        new Tag { Text = "backend", Url ="backend", Color = TagColor.Danger },
                        new Tag { Text = "frontend", Url = "frontend", Color = TagColor.Success },
                        new Tag { Text = "fullstack", Url = "fullstack", Color = TagColor.Secondary },
                        new Tag { Text = "php", Url = "php", Color = TagColor.Primary }
                        );
                    context.SaveChanges();
                }
                
                if (!context.Users.Any())
                {
                    // Without a configured password the seeded users get a random one and cannot sign in.
                    var configuredPassword = app.ApplicationServices.GetRequiredService<IConfiguration>()["SeedData:UserPassword"];
                    var seedUserPassword = string.IsNullOrWhiteSpace(configuredPassword) ? Guid.NewGuid().ToString("N") : configuredPassword;
                    context.Users.AddRange(
                        new User { UserName="EnesYılmaz",Image="p2.jpg", Name="Enes Yılmaz",Email="enesyilmaz.ey3@gmail.com",Password=seedUserPassword},                    
                        new User { UserName="SultanYılmaz", Image = "p3.jpg", Name="Sultan Yılmaz",Email="sultanyilmaz.ey3@gmail.com",Password=seedUserPassword}                    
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
                            Description = "Asp.Net Core Dersleri",
                            Url="aspnet-core",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-10),
                            Image = "1.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 1,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=1},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=2}
                            }
                        },
                        new Post
                        {
                            Title = "PHP ",
                            Content = "PHP  Dersleri",
                            Description = "PHP  Dersleri",
                            Url = "PHP",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-20),
                            Image="2.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 2,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=2},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=1}
                            }
                        },
                        new Post
                        {
                            Title = "Django",
                            Content = "Django Dersleri",
                            Description = "Django Dersleri",
                            Url = "Django",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-13),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 1,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=1},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=2}
                            }
                        },
                        new Post
                        {
                            Title = "Angular",
                            Content = "Angular Dersleri",
                            Description = "Angular Dersleri",
                            Url = "Angular",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-12),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 2,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=1},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=2}
                            }
                        },
                        new Post
                        {
                            Title = "Web Tasarım",
                            Content = "Web Tasarım Dersleri",
                            Description = "Web Tasarım Dersleri",
                            Url = "Web Tasarım",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-52),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 1,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=1},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=2}
                            }
                        }
                        
                        
                        );
                        
                    context.SaveChanges();
                }
            }
        }
    }
}
