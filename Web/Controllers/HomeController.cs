using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Web.Filters;

namespace SmartAttendance.Web.Controllers;

[RoleAuthorize("ADMIN", "HR")]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
