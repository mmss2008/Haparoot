using HaparootSpaceCore.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HaparootSpace.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUser _users;
        private readonly IRole _roles;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IUser users, IRole roles, ILogger<AccountController> logger)
        {
            _users = users;
            _roles = roles;
            _logger = logger;
        }
        public IActionResult Index()
        {
            return View();
        }
    }
}
