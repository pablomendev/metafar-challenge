using AtmApi.Domain.Common;
using FluentAssertions;

namespace AtmApi.UnitTests.Domain;

[Trait("Category", "Unit")]
public class ResultTests
{
    [Fact]
    public void Success_SetsIsSuccessTrue_AndValue()
    {
        var result = Result<int>.Success(42);
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
        result.ErrorCode.Should().BeNull();
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void Failure_SetsIsSuccessFalse_AndErrorInfo()
    {
        var result = Result<int>.Failure("Atm.InvalidPin", "PIN incorrecto.");
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("Atm.InvalidPin");
        result.ErrorMessage.Should().Be("PIN incorrecto.");
    }

    [Fact]
    public void Value_OnFailure_ThrowsInvalidOperationException()
    {
        var result = Result<int>.Failure("Atm.Error", "error");
        var act = () => _ = result.Value;
        act.Should().Throw<InvalidOperationException>();
    }
}
