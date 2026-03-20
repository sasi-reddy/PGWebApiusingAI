using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using PGWebApi.Controllers;
using PGWebApi.Data;
using PGWebApi.Models;

namespace PGWebApi.Tests;

public class UsersControllerTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly UsersController _controller;
    private readonly Mock<ILogger<UsersController>> _loggerMock;
    private readonly Mock<IWebHostEnvironment> _envMock;

    public UsersControllerTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<UsersController>>();
        _envMock = new Mock<IWebHostEnvironment>();
        _envMock.Setup(e => e.ContentRootPath).Returns(Path.GetTempPath());

        _controller = new UsersController(_context, _loggerMock.Object, _envMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    private async Task<User> SeedUser(string name = "Swathi", string surname = "Reddy",
        string phone = "9876543210", bool isPaid = false)
    {
        var user = new User
        {
            Id = $"{surname}{name}",
            Name = name,
            Surname = surname,
            PhoneNumber = phone,
            Address = "Hyderabad",
            IsPaid = isPaid,
            JoinDate = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    // ══════════════════════════════════════════════════════
    // GET ALL USERS
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task GetUsers_ReturnsEmptyList_WhenNoUsers()
    {
        var result = await _controller.GetUsers();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsAssignableFrom<IEnumerable<User>>(okResult.Value);
        Assert.Empty(users);
    }

    [Fact]
    public async Task GetUsers_ReturnsAllUsers()
    {
        await SeedUser("Swathi", "Reddy");
        await SeedUser("Doom", "Kumar", "1234567890");

        var result = await _controller.GetUsers();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsAssignableFrom<IEnumerable<User>>(okResult.Value);
        Assert.Equal(2, users.Count());
    }

    // ══════════════════════════════════════════════════════
    // GET USER BY ID
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task GetUser_ReturnsUser_WhenExists()
    {
        var seeded = await SeedUser();

        var result = await _controller.GetUser("ReddySwathi");

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var user = Assert.IsType<User>(okResult.Value);
        Assert.Equal("ReddySwathi", user.Id);
    }

    [Fact]
    public async Task GetUser_ReturnsNotFound_WhenDoesNotExist()
    {
        var result = await _controller.GetUser("NonExistent");

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    // ══════════════════════════════════════════════════════
    // CREATE USER
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task CreateUser_Success_ReturnsCreatedUser()
    {
        var request = new UserCreateRequest
        {
            Name = "Swathi",
            Surname = "Reddy",
            PhoneNumber = "9876543210",
            Address = "Hyderabad",
            IsPaid = false,
            JoinDate = new DateTime(2026, 1, 15)
        };

        var result = await _controller.CreateUser(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var user = Assert.IsType<User>(createdResult.Value);
        Assert.Equal("ReddySwathi", user.Id);
        Assert.Equal("Swathi", user.Name);
        Assert.Equal("Reddy", user.Surname);
        Assert.False(user.IsPaid);
    }

    [Fact]
    public async Task CreateUser_SetsNextPaymentDate_WhenPaid()
    {
        var request = new UserCreateRequest
        {
            Name = "Asha",
            Surname = "Bhat",
            PhoneNumber = "9876543210",
            Address = "Bangalore",
            IsPaid = true,
            JoinDate = new DateTime(2026, 1, 15)
        };

        var result = await _controller.CreateUser(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var user = Assert.IsType<User>(createdResult.Value);
        Assert.True(user.IsPaid);
        Assert.NotNull(user.NextPaymentDate);
    }

    [Fact]
    public async Task CreateUser_GeneratesId_AsSurnameAndName()
    {
        var request = new UserCreateRequest
        {
            Name = "Priya",
            Surname = "Sharma",
            PhoneNumber = "9876543210",
            Address = "Delhi"
        };

        var result = await _controller.CreateUser(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var user = Assert.IsType<User>(createdResult.Value);
        Assert.Equal("SharmaPriya", user.Id);
    }

    [Fact]
    public async Task CreateUser_RejectsInvalidPhoneNumber_TooShort()
    {
        var request = new UserCreateRequest
        {
            Name = "Swathi",
            Surname = "Reddy",
            PhoneNumber = "12345",
            Address = "Hyderabad"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateUser_RejectsPhoneWithLetters()
    {
        var request = new UserCreateRequest
        {
            Name = "Swathi",
            Surname = "Reddy",
            PhoneNumber = "98765abcde",
            Address = "Hyderabad"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateUser_RejectsNameWithNumbers()
    {
        var request = new UserCreateRequest
        {
            Name = "Swathi123",
            Surname = "Reddy",
            PhoneNumber = "9876543210",
            Address = "Hyderabad"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateUser_RejectsSurnameWithNumbers()
    {
        var request = new UserCreateRequest
        {
            Name = "Swathi",
            Surname = "Reddy99",
            PhoneNumber = "9876543210",
            Address = "Hyderabad"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateUser_RejectsDuplicateId()
    {
        await SeedUser("Swathi", "Reddy");

        var request = new UserCreateRequest
        {
            Name = "Swathi",
            Surname = "Reddy",
            PhoneNumber = "9876543210",
            Address = "Chennai"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    // ══════════════════════════════════════════════════════
    // UPDATE USER
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task UpdateUser_Success_UpdatesFields()
    {
        await SeedUser();

        var request = new UserUpdateRequest
        {
            PhoneNumber = "1111111111",
            Address = "Chennai"
        };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var dbUser = await _context.Users.FindAsync("ReddySwathi");
        Assert.Equal("1111111111", dbUser!.PhoneNumber);
        Assert.Equal("Chennai", dbUser.Address);
    }

    [Fact]
    public async Task UpdateUser_ChangingNameUpdatesId()
    {
        await SeedUser("Swathi", "Reddy");

        var request = new UserUpdateRequest
        {
            Name = "Priya"
        };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        Assert.IsType<OkObjectResult>(result);
        var oldUser = await _context.Users.FindAsync("ReddySwathi");
        Assert.Null(oldUser); // old ID no longer exists
        var newUser = await _context.Users.FindAsync("ReddyPriya");
        Assert.NotNull(newUser);
        Assert.Equal("Priya", newUser.Name);
    }

    [Fact]
    public async Task UpdateUser_ChangingSurnameUpdatesId()
    {
        await SeedUser("Swathi", "Reddy");

        var request = new UserUpdateRequest
        {
            Surname = "Kumar"
        };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        Assert.IsType<OkObjectResult>(result);
        var newUser = await _context.Users.FindAsync("KumarSwathi");
        Assert.NotNull(newUser);
        Assert.Equal("Kumar", newUser.Surname);
    }

    [Fact]
    public async Task UpdateUser_RejectsNameWithNonAlphabets()
    {
        await SeedUser();

        var request = new UserUpdateRequest { Name = "Test123" };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateUser_RejectsSurnameWithNonAlphabets()
    {
        await SeedUser();

        var request = new UserUpdateRequest { Surname = "Bad@Name" };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateUser_RejectsInvalidPhone()
    {
        await SeedUser();

        var request = new UserUpdateRequest { PhoneNumber = "123" };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateUser_ReturnsNotFound_WhenUserMissing()
    {
        var request = new UserUpdateRequest { Address = "Somewhere" };

        var result = await _controller.UpdateUser("NonExistent", request);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task UpdateUser_ConflictWhenNewIdAlreadyExists()
    {
        await SeedUser("Swathi", "Reddy");
        await SeedUser("Priya", "Reddy", "1234567890");

        // Try renaming Swathi → Priya (ReddyPriya already exists)
        var request = new UserUpdateRequest { Name = "Priya" };

        var result = await _controller.UpdateUser("ReddySwathi", request);

        Assert.IsType<ConflictObjectResult>(result);
    }

    // ══════════════════════════════════════════════════════
    // TOGGLE PAYMENT
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task TogglePayment_TogglesFromUnpaidToPaid()
    {
        await SeedUser();

        var result = await _controller.TogglePayment("ReddySwathi");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var dbUser = await _context.Users.FindAsync("ReddySwathi");
        Assert.True(dbUser!.IsPaid);
        Assert.NotNull(dbUser.NextPaymentDate);
    }

    [Fact]
    public async Task TogglePayment_TogglesFromPaidToUnpaid()
    {
        await SeedUser(isPaid: true);
        // manually set next payment
        var user = await _context.Users.FindAsync("ReddySwathi");
        user!.NextPaymentDate = DateTime.UtcNow.AddMonths(1);
        await _context.SaveChangesAsync();

        var result = await _controller.TogglePayment("ReddySwathi");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var dbUser = await _context.Users.FindAsync("ReddySwathi");
        Assert.False(dbUser!.IsPaid);
        Assert.Null(dbUser.NextPaymentDate);
    }

    [Fact]
    public async Task TogglePayment_ReturnsNotFound_WhenUserMissing()
    {
        var result = await _controller.TogglePayment("NonExistent");

        Assert.IsType<NotFoundObjectResult>(result);
    }

    // ══════════════════════════════════════════════════════
    // DELETE USER
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task DeleteUser_RemovesUser()
    {
        await SeedUser();

        var result = await _controller.DeleteUser("ReddySwathi");

        Assert.IsType<OkObjectResult>(result);
        var dbUser = await _context.Users.FindAsync("ReddySwathi");
        Assert.Null(dbUser);
    }

    [Fact]
    public async Task DeleteUser_ReturnsNotFound_WhenUserMissing()
    {
        var result = await _controller.DeleteUser("NonExistent");

        Assert.IsType<NotFoundObjectResult>(result);
    }

    // ══════════════════════════════════════════════════════
    // DOWNLOAD AADHAR
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task DownloadAadhar_ReturnsNotFound_WhenUserMissing()
    {
        var result = _controller.DownloadAadharImage("NonExistent");

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task DownloadAadhar_ReturnsNotFound_WhenNoImage()
    {
        await SeedUser();

        var result = _controller.DownloadAadharImage("ReddySwathi");

        Assert.IsType<NotFoundObjectResult>(result);
    }

    // ══════════════════════════════════════════════════════
    // NEXT PAYMENT DATE LOGIC
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task CreateUser_UnpaidUser_HasNoNextPaymentDate()
    {
        var request = new UserCreateRequest
        {
            Name = "Lakshmi",
            Surname = "Devi",
            PhoneNumber = "9876543210",
            Address = "Vizag",
            IsPaid = false,
            JoinDate = new DateTime(2026, 1, 15)
        };

        var result = await _controller.CreateUser(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var user = Assert.IsType<User>(createdResult.Value);
        Assert.Null(user.NextPaymentDate);
    }

    [Fact]
    public async Task CreateUser_PaidUser_HasFutureNextPaymentDate()
    {
        var request = new UserCreateRequest
        {
            Name = "Meena",
            Surname = "Rao",
            PhoneNumber = "9876543210",
            Address = "Vizag",
            IsPaid = true,
            JoinDate = new DateTime(2026, 1, 15)
        };

        var result = await _controller.CreateUser(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var user = Assert.IsType<User>(createdResult.Value);
        Assert.NotNull(user.NextPaymentDate);
        Assert.True(user.NextPaymentDate > DateTime.UtcNow.Date);
    }

    // ══════════════════════════════════════════════════════
    // PHONE NUMBER EXACT 10 DIGITS  
    // ══════════════════════════════════════════════════════

    [Fact]
    public async Task CreateUser_RejectsPhoneExactly11Digits()
    {
        var request = new UserCreateRequest
        {
            Name = "Test",
            Surname = "User",
            PhoneNumber = "12345678901",
            Address = "Test"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateUser_AcceptsExactly10Digits()
    {
        var request = new UserCreateRequest
        {
            Name = "Valid",
            Surname = "Phone",
            PhoneNumber = "1234567890",
            Address = "Test"
        };

        var result = await _controller.CreateUser(request);

        Assert.IsType<CreatedAtActionResult>(result.Result);
    }
}
