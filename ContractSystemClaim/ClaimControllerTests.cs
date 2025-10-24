using ContractClaimSystem.Controllers;
using Microsoft.AspNetCore.Mvc;

public class ClaimControllerTests
{
    [Fact]
    public async Task Submit_InvalidModel_ReturnsView()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("TestDb1").Options;
        using var db = new ApplicationDbContext(options);
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
        var controller = new ClaimController(db, envMock.Object);
        controller.ModelState.AddModelError("HoursWorked", "Required");

        var result = await controller.Submit(new Claim(), null);

        var viewResult = Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Submit_ValidModel_RedirectsToMyClaims()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("TestDb2").Options;
        using var db = new ApplicationDbContext(options);
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
        var controller = new ClaimController(db, envMock.Object);

        var model = new Claim { ClaimPeriodStart = DateTime.Today, ClaimPeriodEnd = DateTime.Today, HoursWorked = 10, HourlyRate = 50 };

        var result = await controller.Submit(model, null);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("MyClaims", redirect.ActionName);
    }
}
