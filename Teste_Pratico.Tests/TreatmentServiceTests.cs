using Moq;
using Teste_Pratico.Application.Services;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Application.DTOs.Treatments;

namespace Teste_Pratico.Tests;

public class TreatmentServiceTests
{
    private readonly Mock<ITreatmentRepository> _treatmentsMock = new();
    private readonly TreatmentService _sut;

    public TreatmentServiceTests()
    {
        _sut = new TreatmentService(_treatmentsMock.Object);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15.5)]
    public async Task CreateAsync_WithInvalidPrice_ThrowsArgumentOutOfRangeException(decimal invalidPrice)
    {
        var request = new CreateTreatmentRequest("Corte", "Corte feminino", invalidPrice, 60);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _sut.CreateAsync(request));
        _treatmentsMock.Verify(r => r.CreateAsync(It.IsAny<Treatment>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public async Task CreateAsync_WithInvalidDuration_ThrowsArgumentOutOfRangeException(int invalidDuration)
    {
        var request = new CreateTreatmentRequest("Corte", "Corte feminino", 80m, invalidDuration);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _sut.CreateAsync(request));
        _treatmentsMock.Verify(r => r.CreateAsync(It.IsAny<Treatment>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenTreatmentDoesNotExist_ReturnsNull()
    {
        var treatmentId = Guid.NewGuid();
        var request = new UpdateTreatmentRequest("Escova", "Escova modeladora", 70m, 45, true);

        _treatmentsMock.Setup(r => r.GetByIdAsync(treatmentId)).ReturnsAsync((Treatment?)null);

        var result = await _sut.UpdateAsync(treatmentId, request);

        Assert.Null(result);
        _treatmentsMock.Verify(r => r.UpdateAsync(It.IsAny<Treatment>()), Times.Never);
        _treatmentsMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
