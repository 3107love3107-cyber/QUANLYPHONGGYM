using GymPro.Business.Services;
using GymPro.Domain.Exceptions;
using Xunit;

namespace GymPro.Tests;

public class ValidationTests
{
    [Theory]
    [InlineData("0901234567", "0901234567")]
    [InlineData(" 0901234567 ", "0901234567")]
    [InlineData("090-123-4567", "0901234567")]
    public void NormalizePhone_RemovesSeparatorsAndSpaces(string input, string expected)
    {
        Assert.Equal(expected, Validation.NormalizePhone(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("012345678901234")]
    [InlineData("abc")]
    public void NormalizePhone_RejectsInvalid(string input)
    {
        var ex = Assert.Throws<BusinessException>(() => Validation.NormalizePhone(input));
        Assert.Equal("Phone", ex.Field);
    }

    [Fact]
    public void ValidateEmail_ReturnsNullForEmpty_AndNormalizedForValid()
    {
        Assert.Null(Validation.ValidateEmail(null));
        Assert.Null(Validation.ValidateEmail("   "));
        Assert.Equal("a.b@gympro.vn", Validation.ValidateEmail(" a.b@gympro.vn "));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@")]
    [InlineData("@gympro.vn")]
    public void ValidateEmail_RejectsInvalid(string email)
    {
        Assert.Throws<BusinessException>(() => Validation.ValidateEmail(email));
    }

    [Fact]
    public void ValidatePackageCode_NormalizesUpperAndRejectsBadFormat()
    {
        Assert.Equal("GYM_01", Validation.ValidatePackageCode(" gym_01 "));
        Assert.Throws<BusinessException>(() => Validation.ValidatePackageCode("A"));
        Assert.Throws<BusinessException>(() => Validation.ValidatePackageCode("gói tập"));
    }

    [Fact]
    public void Age_ComputesFullYears()
    {
        var today = new DateTime(2026, 12, 26);
        Assert.Equal(30, Validation.Age(new DateTime(1996, 12, 26), today));
        Assert.Equal(29, Validation.Age(new DateTime(1996, 12, 27), today));
    }
}
