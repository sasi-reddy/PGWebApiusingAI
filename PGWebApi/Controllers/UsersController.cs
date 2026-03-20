using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PGWebApi.Data;
using PGWebApi.Models;

namespace PGWebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UsersController> _logger;
    private readonly IWebHostEnvironment _env;

    public UsersController(ApplicationDbContext context, ILogger<UsersController> logger, IWebHostEnvironment env)
    {
        _context = context;
        _logger = logger;
        _env = env;
    }

    /// <summary>
    /// Get all users
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<User>>> GetUsers()
    {
        try
        {
            var users = await _context.Users.ToListAsync();
            return Ok(users);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching users");
            return StatusCode(500, new { message = "Error fetching users", error = ex.Message });
        }
    }

    /// <summary>
    /// Get user by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetUser(string id)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            return Ok(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching user {UserId}", id);
            return StatusCode(500, new { message = "Error fetching user", error = ex.Message });
        }
    }

    /// <summary>
    /// Create a new user
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<User>> CreateUser([FromForm] UserCreateRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (request.PhoneNumber.Length != 10 || !request.PhoneNumber.All(char.IsDigit))
                return BadRequest(new { message = "Phone number must be exactly 10 digits" });

            if (!request.Name.All(char.IsLetter))
                return BadRequest(new { message = "Name must contain only alphabets" });

            if (!request.Surname.All(char.IsLetter))
                return BadRequest(new { message = "Surname must contain only alphabets" });

            var generatedId = $"{request.Surname}{request.Name}";

            var existingUser = await _context.Users.FindAsync(generatedId);
            if (existingUser != null)
                return Conflict(new { message = $"User with ID '{generatedId}' already exists" });

            var joinDate = request.JoinDate ?? DateTime.UtcNow;

            var user = new User
            {
                Id = generatedId,
                Name = request.Name,
                Surname = request.Surname,
                PhoneNumber = request.PhoneNumber,
                Address = request.Address,
                IsPaid = request.IsPaid,
                JoinDate = joinDate,
                NextPaymentDate = request.IsPaid ? ComputeNextPaymentDate(joinDate) : null
            };

            // Handle file upload
            if (request.AadharImage != null && request.AadharImage.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.ContentRootPath, "Uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}_{request.AadharImage.FileName}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.AadharImage.CopyToAsync(stream);
                }

                user.AadharImagePath = fileName;
            }

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            return StatusCode(500, new { message = "Error creating user", error = ex.Message });
        }
    }

    /// <summary>
    /// Toggle payment status
    /// </summary>
    [HttpPatch("{id}/payment")]
    public async Task<IActionResult> TogglePayment(string id)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            user.IsPaid = !user.IsPaid;
            user.NextPaymentDate = user.IsPaid ? ComputeNextPaymentDate(user.JoinDate) : null;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Payment status updated", isPaid = user.IsPaid, nextPaymentDate = user.NextPaymentDate });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling payment for user {UserId}", id);
            return StatusCode(500, new { message = "Error updating payment", error = ex.Message });
        }
    }

    /// <summary>
    /// Update user by ID
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUser(string id, [FromForm] UserUpdateRequest request)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            if (request.PhoneNumber != null && (request.PhoneNumber.Length != 10 || !request.PhoneNumber.All(char.IsDigit)))
                return BadRequest(new { message = "Phone number must be exactly 10 digits" });

            if (request.Name != null && !request.Name.All(char.IsLetter))
                return BadRequest(new { message = "Name must contain only alphabets" });

            if (request.Surname != null && !request.Surname.All(char.IsLetter))
                return BadRequest(new { message = "Surname must contain only alphabets" });

            // If name or surname changed, update the ID (Fullname)
            var newName = request.Name ?? user.Name;
            var newSurname = request.Surname ?? user.Surname;
            var newId = $"{newSurname}{newName}";

            var idChanged = newId != user.Id;

            if (idChanged)
            {
                var existing = await _context.Users.FindAsync(newId);
                if (existing != null)
                    return Conflict(new { message = $"User with Fullname '{newId}' already exists" });
            }

            user.Name = newName;
            user.Surname = newSurname;
            user.PhoneNumber = request.PhoneNumber ?? user.PhoneNumber;
            user.Address = request.Address ?? user.Address;
            if (request.JoinDate.HasValue) user.JoinDate = request.JoinDate.Value;
            user.IsPaid = request.IsPaid ?? user.IsPaid;
            user.NextPaymentDate = user.IsPaid ? ComputeNextPaymentDate(user.JoinDate) : null;
            user.UpdatedAt = DateTime.UtcNow;

            // Handle file upload
            if (request.AadharImage != null && request.AadharImage.Length > 0)
            {
                // Delete old file if exists
                if (!string.IsNullOrEmpty(user.AadharImagePath))
                {
                    var oldFilePath = Path.Combine(_env.ContentRootPath, "Uploads", user.AadharImagePath);
                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }

                var uploadsFolder = Path.Combine(_env.ContentRootPath, "Uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}_{request.AadharImage.FileName}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.AadharImage.CopyToAsync(stream);
                }

                user.AadharImagePath = fileName;
            }

            if (idChanged)
            {
                // Use raw SQL to handle primary key change atomically
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                user.Id = newId;
                _context.Users.Add(user);
            }
            else
            {
                _context.Users.Update(user);
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "User updated successfully", user });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user {UserId}", id);
            return StatusCode(500, new { message = "Error updating user", error = ex.Message });
        }
    }

    /// <summary>
    /// Delete user by ID
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            // Delete associated file
            if (!string.IsNullOrEmpty(user.AadharImagePath))
            {
                var filePath = Path.Combine(_env.ContentRootPath, "Uploads", user.AadharImagePath);
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId}", id);
            return StatusCode(500, new { message = "Error deleting user", error = ex.Message });
        }
    }

    /// <summary>
    /// Download aadhar image
    /// </summary>
    [HttpGet("{id}/aadhar")]
    public IActionResult DownloadAadharImage(string id)
    {
        try
        {
            var user = _context.Users.Find(id);
            if (user == null)
                return NotFound(new { message = "User not found" });

            if (string.IsNullOrEmpty(user.AadharImagePath))
                return NotFound(new { message = "No aadhar image found for this user" });

            var filePath = Path.Combine(_env.ContentRootPath, "Uploads", user.AadharImagePath);
            if (!System.IO.File.Exists(filePath))
                return NotFound(new { message = "File not found" });

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            var contentType = "image/jpeg"; // Default to JPEG

            if (user.AadharImagePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                contentType = "image/png";
            else if (user.AadharImagePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                contentType = "application/pdf";

            return File(fileBytes, contentType, user.AadharImagePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading aadhar image for user {UserId}", id);
            return StatusCode(500, new { message = "Error downloading file", error = ex.Message });
        }
    }

    /// <summary>
    /// Compute next payment date: same day next month from join date, rolling forward past today
    /// </summary>
    private static DateTime ComputeNextPaymentDate(DateTime joinDate)
    {
        var today = DateTime.UtcNow.Date;
        var next = joinDate.Date;

        // Roll forward month by month until we pass today
        while (next <= today)
        {
            next = next.AddMonths(1);
        }

        return next;
    }
}

/// <summary>
/// DTO for creating a user
/// </summary>
public class UserCreateRequest
{
    public string Name { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public IFormFile? AadharImage { get; set; }
    public bool IsPaid { get; set; } = false;
    public DateTime? JoinDate { get; set; }
}

/// <summary>
/// DTO for updating a user
/// </summary>
public class UserUpdateRequest
{
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public IFormFile? AadharImage { get; set; }
    public bool? IsPaid { get; set; }
    public DateTime? JoinDate { get; set; }
}
