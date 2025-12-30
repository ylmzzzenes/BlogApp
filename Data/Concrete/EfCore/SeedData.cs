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
                        new Tag { Text = "web programlama", Url="Web Programlama", Color= TagColors.warning},
                        new Tag { Text = "backend", Url ="backend", Color = TagColors.danger },
                        new Tag { Text = "frontend", Url = "frontend", Color = TagColors.success },
                        new Tag { Text = "fullstack", Url = "fullstack", Color = TagColors.secondary },
                        new Tag { Text = "php", Url = "php", Color = TagColors.primary }
                        );
                    context.SaveChanges();
                }
                
                if (!context.Users.Any())
                {
                    context.Users.AddRange(
                        new User { UserName="EnesYılmaz",Image="p2.jpg"},
                        new User { UserName= "SultanYılmaz", Image = "p5.jpg" },
                        new User { UserName= "YasinYılmaz", Image = "p3.jpg" },
                        new User { UserName= "EsraYılmaz", Image = "p1.jpg" },
                        new User { UserName= "YusufYılmaz", Image = "p4.jpg" }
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
                            Url = "PHP",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-20),
                            Image="2.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 2,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=2},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=3}
                            }
                        },
                        new Post
                        {
                            Title = "Django",
                            Content = "Django Dersleri",
                            Url = "Django",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-13),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 3,
                            Comments = new List<Comment>
                            {
                                new Comment{ Text ="İyi bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=4},
                                new Comment{ Text ="Çok faydalandığım bir kurs ", PublishedOn = DateTime.Now.AddDays(-20), UserId=5}
                            }
                        },
                        new Post
                        {
                            Title = "Angular",
                            Content = "Angular Dersleri",
                            Url = "Angular",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-12),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 4,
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
                            Url = "Web Tasarım",
                            IsActive = true,
                            PublishedOn = DateTime.Now.AddDays(-52),
                            Image = "3.jpg",
                            Tags = context.Tags.Take(3).ToList(),
                            UserId = 5,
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
