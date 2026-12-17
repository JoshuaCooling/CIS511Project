using ReportingDashboard.Data;

namespace ReportingDashboard.Tests;

// Unit tests for the access rule itself, without starting the application.
public class RoleTests
{
    private static Role RoleWithAccessTo(params int[] reportIds) => new()
    {
        RoleName = "Test role",
        Permissions = reportIds.Select(id => new ReportPermission { ReportId = id }).ToList()
    };

    [Fact]
    public void HasAccessTo_PermittedReport_ReturnsTrue()
    {
        var role = RoleWithAccessTo(1, 2);

        Assert.True(role.HasAccessTo(new Report { ReportId = 2 }));
    }

    [Fact]
    public void HasAccessTo_ReportNotGranted_ReturnsFalse()
    {
        var role = RoleWithAccessTo(1, 2);

        Assert.False(role.HasAccessTo(new Report { ReportId = 3 }));
    }

    // Access is denied by default: a role with no permissions sees nothing.
    [Fact]
    public void HasAccessTo_RoleWithNoPermissions_ReturnsFalse()
    {
        var role = RoleWithAccessTo();

        Assert.False(role.HasAccessTo(new Report { ReportId = 1 }));
    }
}
