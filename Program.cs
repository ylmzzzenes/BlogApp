using BlogApp.Data.Concrete.EfCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<BlogContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("BlogApp"));
});
var app = builder.Build();

SeedData.TestVerileriniDoldur(app);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("Home/Error");
}

app.MapControllerRoute(
    name:"default",
    pattern:"{controller=Home}/{action=Index}/{id?}");

app.Run();
