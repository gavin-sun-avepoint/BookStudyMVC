using System.Security.Claims;
using BookSystemMVC.Authorization;
using BookSystemMVC.Contracts;
using BookSystemMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookSystemMVC.Controllers.Api;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = RoleNames.Admin)]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<AdminDashboardDto>> GetOverview()
    {
        return Ok(await _adminService.GetOverviewAsync());
    }

    [HttpGet("students")]
    public async Task<ActionResult<IReadOnlyList<StudentSummaryDto>>> GetStudents()
    {
        return Ok(await _adminService.GetStudentsAsync());
    }

    [HttpPost("students")]
    public async Task<ActionResult<StudentSummaryDto>> CreateStudent([FromBody] AdminUpsertStudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.StudentNumber) || string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "学号、姓名和初始密码不能为空。" });
        }

        try
        {
            var student = await _adminService.CreateStudentAsync(request);
            return Ok(student);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("students/{id:int}")]
    public async Task<ActionResult<StudentSummaryDto>> UpdateStudent(int id, [FromBody] AdminUpsertStudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.StudentNumber) || string.IsNullOrWhiteSpace(request.FullName))
        {
            return BadRequest(new { message = "学号和姓名不能为空。" });
        }

        try
        {
            var student = await _adminService.UpdateStudentAsync(id, request);
            return student is null
                ? NotFound(new { message = "学生不存在。" })
                : Ok(student);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("books")]
    public async Task<ActionResult<IReadOnlyList<BookDto>>> GetBooks()
    {
        return Ok(await _adminService.GetBooksAsync());
    }

    [HttpPost("books")]
    public async Task<ActionResult<BookDto>> AddBook([FromBody] AdminCreateBookRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Isbn) || string.IsNullOrWhiteSpace(request.Author))
        {
            return BadRequest(new { message = "书名、ISBN 和作者不能为空。" });
        }

        try
        {
            var result = await _adminService.AddBookAsync(request, GetCurrentUserId());
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("borrow-records")]
    public async Task<ActionResult<IReadOnlyList<BorrowRecordDto>>> GetBorrowRecords()
    {
        return Ok(await _adminService.GetBorrowRecordsAsync());
    }

    [HttpPost("borrow-records")]
    public async Task<ActionResult<BorrowRecordDto>> AddBorrowRecord([FromBody] AdminCreateBorrowRecordRequest request)
    {
        try
        {
            var result = await _adminService.AddBorrowRecordAsync(request, GetCurrentUserId());
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("borrow-records/{recordId:int}/return")]
    public async Task<ActionResult<BorrowRecordDto>> MarkReturned(int recordId)
    {
        var result = await _adminService.MarkReturnedAsync(recordId);
        return result is null
            ? NotFound(new { message = "借阅记录不存在。" })
            : Ok(result);
    }

    private int GetCurrentUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}