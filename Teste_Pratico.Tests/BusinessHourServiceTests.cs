using Moq;
using Teste_Pratico.Application.Services;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Application.DTOs.BusinessHours;

namespace Teste_Pratico.Tests;

public class BusinessHourServiceTests
{
    private readonly Mock<IBusinessHourRepository> _repositoryMock = new();
    private readonly BusinessHourService _sut;

    public BusinessHourServiceTests()
    {
        _sut = new BusinessHourService(_repositoryMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidNonOverlappingSlot_CreatesAndReturnsBusinessHour()
    {
        var request = new CreateBusinessHourRequest(
            DayOfWeek.Tuesday,
            new TimeOnly(13, 30),
            new TimeOnly(19, 0));

        _repositoryMock
            .Setup(r => r.GetByDayOfWeekAsync(DayOfWeek.Tuesday))
            .ReturnsAsync(
            [
                new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = DayOfWeek.Tuesday,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(12, 0)
                }
            ]);
        _repositoryMock
            .Setup(r => r.CreateAsync(It.IsAny<BusinessHour>()))
            .ReturnsAsync((BusinessHour bh) => bh);

        var response = await _sut.CreateAsync(request);

        Assert.Equal(DayOfWeek.Tuesday, response.DayOfWeek);
        Assert.Equal(new TimeOnly(13, 30), response.StartTime);
        Assert.Equal(new TimeOnly(19, 0), response.EndTime);
        _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<BusinessHour>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenStartTimeIsGreaterOrEqualEndTime_ThrowsArgumentException()
    {
        var request = new CreateBusinessHourRequest(
            DayOfWeek.Wednesday,
            new TimeOnly(12, 0),
            new TimeOnly(12, 0));

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(request));
        _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<BusinessHour>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenSlotOverlapsExistingSlot_ThrowsInvalidOperationException()
    {
        var request = new CreateBusinessHourRequest(
            DayOfWeek.Thursday,
            new TimeOnly(11, 30),
            new TimeOnly(15, 0));

        _repositoryMock
            .Setup(r => r.GetByDayOfWeekAsync(DayOfWeek.Thursday))
            .ReturnsAsync(
            [
                new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = DayOfWeek.Thursday,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(12, 0)
                }
            ]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(request));
        _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<BusinessHour>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenSlotDoesNotExist_ReturnsFalse()
    {
        var id = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync((BusinessHour?)null);

        var result = await _sut.DeleteAsync(id);

        Assert.False(result);
        _repositoryMock.Verify(r => r.DeleteAsync(It.IsAny<BusinessHour>()), Times.Never);
    }
}
