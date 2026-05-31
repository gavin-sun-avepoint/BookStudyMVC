using System.Security.Claims;
using BookSystemMVC.Authorization;
using BookSystemMVC.Contracts;
using BookSystemMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookSystemMVC.Controllers.Api;

[ApiController]
[Route("api/student")]
[Authorize(Roles = RoleNames.Student)]
public class StudentController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<StudentProfileDto>> GetProfile()
    {
        var profile = await _studentService.GetProfileAsync(GetCurrentUserId());
        return profile is null
            ? NotFound(new { message = "学生不存在。" })
            : Ok(profile);
    }

    [HttpPut("profile")]
    public async Task<ActionResult<StudentProfileDto>> UpdateProfile([FromBody] StudentUpdateProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return BadRequest(new { message = "姓名不能为空。" });
        }

        var profile = await _studentService.UpdateProfileAsync(GetCurrentUserId(), request);
        return profile is null
            ? NotFound(new { message = "学生不存在。" })
            : Ok(profile);
    }

    [HttpGet("borrow-records")]
    public async Task<ActionResult<IReadOnlyList<BorrowRecordDto>>> GetBorrowRecords()
    {
        return Ok(await _studentService.GetBorrowRecordsAsync(GetCurrentUserId()));
    }

    [HttpGet("books")]
    public async Task<ActionResult<IReadOnlyList<BookDto>>> GetBooks()
    {
        return Ok(await _studentService.GetBooksAsync());
    }

    private int GetCurrentUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}