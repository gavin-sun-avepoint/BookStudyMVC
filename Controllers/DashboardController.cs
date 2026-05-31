using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookSystemMVC.Controllers;

[AllowAnonymous]
public class DashboardController : Controller
{
    public IActionResult Admin()
    {
        ViewData["Title"] = "管理员工作台";
        ViewData["PageKey"] = "admin";
        return View();
    }

    public IActionResult Student()
    {
        ViewData["Title"] = "学生中心";
        ViewData["PageKey"] = "student";
        return View();
    }
}