using BookSystemMVC.Authorization;
using BookSystemMVC.Contracts;
using BookSystemMVC.Data;
using BookSystemMVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookSystemMVC.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}

public class AuthService : IAuthService
{
    private readonly BookSystemContext _context;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher<Admin> _adminHasher;
    private readonly IPasswordHasher<Student> _studentHasher;

    public AuthService(
        BookSystemContext context,
        ITokenService tokenService,
        IPasswordHasher<Admin> adminHasher,
        IPasswordHasher<Student> studentHasher)
    {
        _context = context;
        _tokenService = tokenService;
        _adminHasher = adminHasher;
        _studentHasher = studentHasher;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        if (string.Equals(request.Role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var admin = await _context.Admins.FirstOrDefaultAsync(x => x.UserName == request.Account);
            if (admin is null)
            {
                return null;
            }

            var result = _adminHasher.VerifyHashedPassword(admin, admin.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            var token = _tokenService.CreateToken(admin.Id, RoleNames.Admin, admin.UserName, admin.FullName);
            return new LoginResponse(token.Token, RoleNames.Admin, admin.FullName, token.ExpiresAt, admin.Id);
        }

        if (string.Equals(request.Role, RoleNames.Student, StringComparison.OrdinalIgnoreCase))
        {
            var student = await _context.Students.FirstOrDefaultAsync(x => x.StudentNumber == request.Account);
            if (student is null)
            {
                return null;
            }

            var result = _studentHasher.VerifyHashedPassword(student, student.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            var token = _tokenService.CreateToken(student.Id, RoleNames.Student, student.StudentNumber, student.FullName);
            return new LoginResponse(token.Token, RoleNames.Student, student.FullName, token.ExpiresAt, student.Id);
        }

        return null;
    }
}