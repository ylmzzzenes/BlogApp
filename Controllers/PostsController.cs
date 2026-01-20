using BlogApp.Data.Abstract;
using BlogApp.Entity;
using BlogApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BlogApp.Controllers
{
    public class PostsController : Controller
    {
        private IPostRepository _postrepository;
        private ICommentRepository _commentRepository;
        private ITagRepository _tagRepository;
        public PostsController(IPostRepository postRepository, ICommentRepository commentRepository,ITagRepository tagRepository)
        {
            _postrepository = postRepository;
            _commentRepository = commentRepository;
            _tagRepository = tagRepository;
            
        }
        public async Task<IActionResult> Index(string tag)
        {
           
            var posts = _postrepository.Posts.Where(i =>i.IsActive);

            if (!string.IsNullOrEmpty(tag))
            {
                posts = posts.Where( x => x.Tags.Any( t => t.Url == tag ));
            }
            return View(
                new PostsViewModel{Posts = await posts.ToListAsync()});
        }

        public async Task<IActionResult> Details(string url)
        {
            return View(await 
                _postrepository
                .Posts
                .Include(x => x.User)
                .Include( x => x.Tags)
                .Include(x => x.Comments)
                .ThenInclude( x => x.User)
                .FirstOrDefaultAsync(p => p.Url ==  url));
        }
        [HttpPost]
        public JsonResult AddComment(int PostId, string Text)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var username = User.FindFirstValue(ClaimTypes.Name);
            var avatar = User.FindFirstValue(ClaimTypes.UserData);
            var entity = new Comment
            {
                Text = Text,
                PostId = PostId,
                PublishedOn = DateTime.Now,
                UserId = int.Parse(userId ?? "")
            };
            _commentRepository.CreateComment(entity);

            return Json(new
            {
                username,
                Text,
                entity.PublishedOn,
                avatar
            });
        }
        [Authorize]
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create(PostCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _postrepository.CreatePost(
                    new Post
                    {
                        Title = model.Title,
                        Content = model.Content,
                        Description = model.Description,
                        Url = model.Url,
                        UserId = int.Parse(userId ?? ""),
                        PublishedOn = DateTime.Now,
                        Image = "1.jpg",
                        IsActive = false

                    });
                return RedirectToAction("Index");
            }
            return View(model);
        }
        [Authorize]
        public async Task<IActionResult> List()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "");
            var role = User.FindFirstValue(ClaimTypes.Role);

            var posts = _postrepository.Posts;

            if (string.IsNullOrEmpty(role))
            {
                posts = posts.Where(x => x.UserId == userId);
            }
            return View(await posts.ToListAsync());
        }
        public IActionResult Edit(int? id)
        {
            if(id == null)
            {
                return NotFound();
            }
            var post = 
                _postrepository
                .Posts
                .Include(x => x.Tags)
                .FirstOrDefault(x => x.PostId == id);
            if(post == null)
            { 
                return NotFound();
            }
            ViewBag.Tags = _tagRepository.Tags.ToList();
            return View(new PostCreateViewModel
            {
                PostId = post.PostId,
                Title = post.Title,
                Description = post.Description,
                Url = post.Url,
                Content = post.Content,
                IsActive = post.IsActive,
                Tags = post.Tags
            });
        }

        [Authorize]
        [HttpPost]
        public IActionResult Edit(PostCreateViewModel model, int[] tagIds)
        {
            if (ModelState.IsValid)
            {
                var entityUpdate = new Post
                {
                    PostId = model.PostId,
                    Title = model.Title,
                    Description = model.Description,
                    Url = model.Url,
                    Content = model.Content,
                    IsActive = model.IsActive
                };
                if (User.FindFirstValue(ClaimTypes.Role) == "Admin")
                {
                    entityUpdate.IsActive = model.IsActive;
                }

                _postrepository.EditPost(entityUpdate, tagIds);
                return RedirectToAction("List");
            }
            ViewBag.Tags = _tagRepository.Tags.ToList();
            return View(model);
        }
    }
}
