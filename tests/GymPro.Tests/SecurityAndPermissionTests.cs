using System.Reflection;
using GymPro.Business.Security;
using GymPro.Domain.Models;
using Xunit;

namespace GymPro.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ProducesPbkdf2Format_WithRandomSalt()
    {
        var a = PasswordHasher.Hash("gympro2026");
        var b = PasswordHasher.Hash("gympro2026");

        Assert.StartsWith("PBKDF2$100000$", a);
        Assert.Equal(4, a.Split('$').Length);
        Assert.NotEqual(a, b); // mỗi lần băm dùng salt ngẫu nhiên khác nhau
        Assert.True(PasswordHasher.Verify("gympro2026", a));
        Assert.True(PasswordHasher.Verify("gympro2026", b));
        Assert.False(PasswordHasher.Verify("gympro2027", a));
        Assert.False(PasswordHasher.IsLegacyHash(a));
    }

    [Fact]
    public void Verify_AcceptsLegacySha256Hash_AndFlagsUpgrade()
    {
        var legacy = PasswordHasher.HashLegacySha256("123456");
        Assert.Equal("8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92", legacy);
        Assert.True(PasswordHasher.IsLegacyHash(legacy));
        Assert.True(PasswordHasher.Verify("123456", legacy));
        Assert.False(PasswordHasher.Verify("1234567", legacy));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("khong-phai-hash")]
    [InlineData("PBKDF2$abc$xx$yy")]
    [InlineData("PBKDF2$100000$!!!$???")]
    public void Verify_RejectsMalformedOrEmpty(string? stored)
    {
        Assert.False(PasswordHasher.Verify("123456", stored));
    }
}

public class RolePermissionsTests
{
    public static IEnumerable<object[]> AllPermissions()
    {
        foreach (var field in typeof(Permissions).GetFields(BindingFlags.Public | BindingFlags.Static))
            if (field.IsLiteral && field.FieldType == typeof(string))
                yield return new object[] { (string)field.GetRawConstantValue()! };
    }

    [Theory]
    [MemberData(nameof(AllPermissions))]
    public void Admin_IsAllowedEverything(string permission)
    {
        Assert.True(RolePermissions.Allows("Admin", permission));
        var admin = new User { UserId = 1, Username = "admin", Role = "Admin", IsActive = true };
        Assert.True(admin.Can(permission));
    }

    [Theory]
    [InlineData(Permissions.ManageMembers)]
    [InlineData(Permissions.ManageMembership)]
    [InlineData(Permissions.UseCheckIn)]
    [InlineData(Permissions.ManagePtContracts)]
    [InlineData(Permissions.ManageSchedules)]
    [InlineData(Permissions.SendAlerts)]
    public void Staff_AllowsReceptionOperations(string permission)
    {
        Assert.True(RolePermissions.Allows("Staff", permission));
    }

    [Theory]
    [InlineData(Permissions.ManagePackages)]
    [InlineData(Permissions.CancelMembership)]
    [InlineData(Permissions.ManageTrainers)]
    [InlineData(Permissions.CancelPtContract)]
    [InlineData(Permissions.ViewReports)]
    [InlineData(Permissions.ConfigureSystem)]
    [InlineData(Permissions.RefundPayment)]
    public void Staff_DeniesAdminOperations(string permission)
    {
        Assert.False(RolePermissions.Allows("Staff", permission));
        var staff = new User { UserId = 2, Username = "letan", Role = "Staff", IsActive = true };
        Assert.False(staff.Can(permission));
    }

    [Fact]
    public void InactiveUser_AndUnknownRole_AreDenied()
    {
        var locked = new User { UserId = 3, Username = "khoa", Role = "Admin", IsActive = false };
        Assert.False(locked.Can(Permissions.ManageMembers));
        Assert.False(RolePermissions.Allows("Guest", Permissions.ManageMembers));
        Assert.False(RolePermissions.Allows(null, Permissions.ManageMembers));
    }

    [Fact]
    public void User_RoleText_IsVietnamese()
    {
        Assert.Equal("Quản trị viên", new User { Role = "Admin" }.RoleText);
        Assert.Equal("Lễ tân", new User { Role = "Staff" }.RoleText);
    }
}

public class AlertSettingsTests
{
    [Fact]
    public void Defaults_AreDisabled_SevenDays_EightAm()
    {
        var s = new AlertSettings();
        Assert.False(s.AutoSendEnabled);
        Assert.Equal(7, s.DaysBefore);
        Assert.Equal("08:00", s.SendTime);
        Assert.Equal(new TimeSpan(8, 0, 0), s.SendTimeSpan);
        Assert.Equal("Chưa chạy lần nào", s.LastRunText);
    }

    [Theory]
    [InlineData("07:30", 7, 30)]
    [InlineData("23:59", 23, 59)]
    [InlineData("sai", 8, 0)]
    [InlineData("25:00", 8, 0)]
    [InlineData("", 8, 0)]
    public void SendTimeSpan_FallsBackToEightAm_WhenInvalid(string value, int hour, int minute)
    {
        var s = new AlertSettings { SendTime = value };
        Assert.Equal(new TimeSpan(hour, minute, 0), s.SendTimeSpan);
    }

    [Fact]
    public void LastRunText_ShowsDateAndSummary()
    {
        var s = new AlertSettings { LastRunDate = new DateTime(2026, 12, 26), LastRunSummary = "Đã gửi 3 email nhắc hết hạn" };
        Assert.Contains("26/12/2026", s.LastRunText);
        Assert.Contains("3 email", s.LastRunText);
    }

    [Fact]
    public void AutoSendResult_SummaryText_ReflectsState()
    {
        Assert.Equal("Hôm nay đã chạy tự động.", new AutoSendResult { Ran = false, Message = "Hôm nay đã chạy tự động." }.SummaryText);
        var ran = new AutoSendResult { Ran = true, AlreadyReminded = 2, NoEmail = 1 };
        Assert.Contains("Không có email mới", ran.SummaryText);
        var sent = new AutoSendResult { Ran = true };
        sent.Summary.Simulated = 4;
        Assert.Contains("4 email", sent.SummaryText);
    }
}
