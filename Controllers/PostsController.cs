using BlogApp.Data.Abstract;
using BlogApp.Data.Concrete.EfCore;
using BlogApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace BlogApp.Controllers
{
    public class PostsController : Controller
    {
        private IPostRepository _postrepository;
        private ITagRepository _tagrepository;
        public PostsController(IPostRepository postRepository,ITagRepository tagRepository)
        {
            _postrepository = postRepository;
            _tagrepository = tagRepository;
        }
        public IActionResult Index()
        {
            return View(
                new PostsViewModel
                {
                    Posts = _postrepository.Posts.ToList(),
                    Tags = _tagrepository.Tags.ToList()
                }
                );
        }
    }
}
