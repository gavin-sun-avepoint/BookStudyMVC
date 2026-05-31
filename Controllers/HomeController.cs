using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using BookSystemMVC.Models;

namespace BookSystemMVC.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "图书管理系统";
        ViewData["PageKey"] = "home";
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
