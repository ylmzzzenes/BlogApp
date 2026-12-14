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
        private IPostRepository _postRepository;
        private ICommentRepository _commentRepository;
        private ITagRepository _tagRepository;
        public PostsController(IPostRepository postRepository, ICommentRepository commentRepository,ITagRepository tagRepository)
        {
            _postRepository = postRepository;
            _commentRepository = commentRepository;
            _tagRepository = tagRepository;
            
        }
        public async Task<IActionResult> Index(string tag)
        {
           
            var posts = _postRepository.Posts.Where(i =>i.IsActive);

            if (!string.IsNullOrEmpty(tag))
            {
                posts = posts.Where( x => x.Tags.Any( t => t.Url == tag ));
            }
            return View(
                new PostsViewModel{Posts = await posts.ToListAsync()});
        }

        // Unknown and unpublished posts aren't public: both return 404, for every user.
        public async Task<IActionResult> Details(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return NotFound();
            }

            var post = await
                _postRepository
                .Posts
                .Include(x => x.User)
                .Include( x => x.Tags)
                .Include(x => x.Comments)
                .ThenInclude( x => x.User)
                .FirstOrDefaultAsync(p => p.Url == url && p.IsActive);
            if (post == null)
            {
                return NotFound();
            }
            return View(post);
        }
        [Authorize]
        [HttpPost]
        public JsonResult AddComment(int postId, string text)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var username = User.FindFirstValue(ClaimTypes.Name);
            var avatar = User.FindFirstValue(ClaimTypes.UserData);
            var entity = new Comment
            {
                Text = text,
                PostId = postId,
                PublishedOn = DateTime.Now,
                UserId = int.Parse(userId ?? "")
            };
            _commentRepository.CreateComment(entity);

            return Json(new
            {
                username,
                text,
                entity.PublishedOn,
                avatar
            });
        }
        [Authorize]
        public IActionResult Create()
        {
            return View();
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create(PostCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _postRepository.CreatePost(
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

            var posts = _postRepository.Posts;

            if (string.IsNullOrEmpty(role))
            {
                posts = posts.Where(x => x.UserId == userId);
            }
            return View(await posts.ToListAsync());
        }
        [Authorize]
        public IActionResult Edit(int? id)
        {
            if(id == null)
            {
                return NotFound();
            }
            var post = 
                _postRepository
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
                var post = _postRepository.Posts.FirstOrDefault(x => x.PostId == model.PostId);
                if (post == null)
                {
                    return NotFound();
                }

                // Only an admin may publish or unpublish. The form shows the IsActive checkbox only to admins,
                // and the posted value can't be trusted for anyone else, so they keep the stored value.
                var isAdmin = User.FindFirstValue(ClaimTypes.Role) == "Admin";
                var updatedPost = new Post
                {
                    PostId = model.PostId,
                    Title = model.Title,
                    Description = model.Description,
                    Url = model.Url,
                    Content = model.Content,
                    IsActive = isAdmin ? model.IsActive : post.IsActive
                };

                _postRepository.EditPost(updatedPost, tagIds);
                return RedirectToAction("List");
            }
            ViewBag.Tags = _tagRepository.Tags.ToList();
            return View(model);
        }
    }
}
