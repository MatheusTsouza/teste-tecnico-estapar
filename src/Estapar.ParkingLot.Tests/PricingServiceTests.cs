using Estapar.ParkingLot.Services;
using FluentAssertions;
using Xunit;

namespace Estapar.ParkingLot.Tests;

public class PricingServiceTests
{
    private readonly PricingService _sut;

    public PricingServiceTests()
    {
        _sut = new PricingService();
    }

    [Theory]
    [InlineData(10, 100, 10, 9.00)]   // Lotação 10% (< 25%) -> Desconto 10%
    [InlineData(10, 100, 24, 9.00)]   // Lotação 24% (< 25%) -> Desconto 10%
    [InlineData(10, 100, 25, 10.00)]  // Lotação 25% (<= 50%) -> Normal
    [InlineData(10, 100, 50, 10.00)]  // Lotação 50% (<= 50%) -> Normal
    [InlineData(10, 100, 51, 11.00)]  // Lotação 51% (<= 75%) -> Acréscimo 10%
    [InlineData(10, 100, 75, 11.00)]  // Lotação 75% (<= 75%) -> Acréscimo 10%
    [InlineData(10, 100, 76, 12.50)]  // Lotação 76% (<= 100%) -> Acréscimo 25%
    [InlineData(10, 100, 100, 12.50)] // Lotação 100% (<= 100%) -> Acréscimo 25%
    public void CalculateDynamicPrice_ShouldApplyCorrectModifier_BasedOnOccupancy(
        decimal basePrice, int maxCapacity, int occupiedCount, decimal expectedPrice)
    {
        // Act
        var result = _sut.CalculateDynamicPrice(basePrice, occupiedCount, maxCapacity);

        // Assert
        result.Should().Be(expectedPrice);
    }

    [Fact]
    public void CalculateDynamicPrice_WithZeroCapacity_ShouldThrowArgumentException()
    {
        // Act
        var action = () => _sut.CalculateDynamicPrice(10m, 5, 0);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithMessage("*Capacidade máxima deve ser maior que zero.*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    [InlineData(30)]
    public void CalculateAmount_UnderOrEqual30Minutes_ShouldBeFree(int minutesDuration)
    {
        // Arrange
        var entryTime = new DateTime(2025, 1, 1, 12, 0, 0);
        var exitTime = entryTime.AddMinutes(minutesDuration);
        var dynamicPrice = 10m;

        // Act
        var result = _sut.CalculateAmount(entryTime, exitTime, dynamicPrice);

        // Assert
        result.Should().Be(0m);
    }

    [Theory]
    [InlineData(31, 1)]   // 31 min = 1h
    [InlineData(60, 1)]   // 60 min = 1h
    [InlineData(61, 2)]   // 61 min = 2h
    [InlineData(120, 2)]  // 120 min = 2h
    [InlineData(121, 3)]  // 121 min = 3h
    public void CalculateAmount_Over30Minutes_ShouldChargeHourlyRoundingUp(int minutesDuration, int expectedHoursCharged)
    {
        // Arrange
        var entryTime = new DateTime(2025, 1, 1, 12, 0, 0);
        var exitTime = entryTime.AddMinutes(minutesDuration);
        var dynamicPrice = 15m;
        var expectedAmount = expectedHoursCharged * dynamicPrice;

        // Act
        var result = _sut.CalculateAmount(entryTime, exitTime, dynamicPrice);

        // Assert
        result.Should().Be(expectedAmount);
    }

    [Theory]
    [InlineData(100, 100, true)]
    [InlineData(101, 100, true)]
    [InlineData(99, 100, false)]
    [InlineData(0, 100, false)]
    public void IsFullCapacity_ShouldReturnCorrectly(int occupiedCount, int maxCapacity, bool expectedIsFull)
    {
        // Act
        var result = _sut.IsFullCapacity(occupiedCount, maxCapacity);

        // Assert
        result.Should().Be(expectedIsFull);
    }
}
