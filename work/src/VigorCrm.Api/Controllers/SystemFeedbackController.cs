using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/system-feedback")]
[Authorize]
public class SystemFeedbackController : ControllerBase
{
    private readonly CrmDbContext _context;

    public SystemFeedbackController(CrmDbContext context)
    {
        _context = context;
    }

    public record FeedbackRequest(int Rating, string Comment, string? PageUrl);

    public record FeedbackResponse(
        Guid Id,
        int Rating,
        string? Comment,
        string? PageUrl,
        string? UserAgent,
        DateTime CreatedAt,
        string? UserName,
        string? UserEmail
    );

    [HttpPost]
    public async Task<IActionResult> SubmitFeedback([FromBody] FeedbackRequest req)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid? userId = null;
        if (Guid.TryParse(userIdStr, out var uid))
        {
            userId = uid;
        }

        var feedback = new SystemFeedback
        {
            UserId = userId,
            Rating = req.Rating,
            Comment = req.Comment,
            PageUrl = req.PageUrl,
            UserAgent = Request.Headers["User-Agent"].ToString(),
            CreatedAt = DateTime.UtcNow
        };

        _context.SystemFeedbacks.Add(feedback);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Feedback received" });
    }

    [HttpGet]
    [Authorize(Roles = "admin")]
    public async Task<ActionResult<IEnumerable<FeedbackResponse>>> GetFeedbacks()
    {
        var query =
            from f in _context.SystemFeedbacks.AsNoTracking()
            join u in _context.AppUsers.AsNoTracking() on f.UserId equals u.Id into gj
            from u in gj.DefaultIfEmpty()
            orderby f.CreatedAt descending
            select new FeedbackResponse(
                f.Id,
                f.Rating,
                f.Comment,
                f.PageUrl,
                f.UserAgent,
                f.CreatedAt,
                u != null ? (string.IsNullOrWhiteSpace(u.FirstName) && string.IsNullOrWhiteSpace(u.LastName)
                    ? u.Email
                    : ($"{u.FirstName ?? string.Empty} {u.LastName ?? string.Empty}").Trim()) : null,
                u != null ? u.Email : null
            );

        var list = await query.ToListAsync();
        return Ok(list);
    }
}
