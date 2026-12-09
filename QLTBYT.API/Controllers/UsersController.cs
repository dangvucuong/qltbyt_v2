using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLTBYT.API.Authorization;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.User;
using QLTBYT.API.Services;

namespace QLTBYT.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = PermissionRequirement.PolicyPrefix + PermissionCodes.UsersAssignRole)]
public class UsersController : ControllerBase
{
    private readonly IUserAccountService _userService;

    public UsersController(IUserAccountService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserListDto>>>> GetUsers()
    {
        var list = await _userService.GetUsersAsync();
        return Ok(ApiResponse<IReadOnlyList<UserListDto>>.CreateSuccess(list));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<UserListDto>>> GetUser(int id)
    {
        var user = await _userService.GetUserAsync(id);
        if (user is null)
            return NotFound(ApiResponse<UserListDto>.CreateFail("Không tìm thấy tài khoản."));
        return Ok(ApiResponse<UserListDto>.CreateSuccess(user));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<UserListDto>>> CreateUser([FromBody] CreateUserRequest request)
    {
        try
        {
            var user = await _userService.CreateUserAsync(request);
            return Ok(ApiResponse<UserListDto>.CreateSuccess(user, "Tạo tài khoản thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserListDto>.CreateFail(ex.Message));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPut("{id:int}")]
    // POST fallback: IIS + WebDAV hay trả 405 cho PUT
    [HttpPost("{id:int}/update")]
    public async Task<ActionResult<ApiResponse<UserListDto>>> UpdateUser(int id, [FromBody] UpdateUserRequest request)
    {
        try
        {
            var user = await _userService.UpdateUserAsync(id, request);
            if (user is null)
                return NotFound(ApiResponse<UserListDto>.CreateFail("Không tìm thấy tài khoản."));
            return Ok(ApiResponse<UserListDto>.CreateSuccess(user, "Cập nhật tài khoản thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserListDto>.CreateFail(ex.Message));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpDelete("{id:int}")]
    [HttpPost("{id:int}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteUser(int id)
    {
        try
        {
            var ok = await _userService.DeleteUserAsync(id);
            if (!ok)
                return NotFound(ApiResponse<object>.CreateFail("Không tìm thấy tài khoản."));
            return Ok(ApiResponse<object>.CreateSuccess(new { }, "Xóa tài khoản thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.CreateFail(ex.Message));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}

