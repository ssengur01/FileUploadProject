using FluentAssertions;
using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Application.Features.Files.Commands.UploadFile;
using HR.FileUpload.Domain.Entities;
using HR.FileUpload.Application.Interfaces;
using HR.Shared.Core.Interfaces;
using HR.Shared.Messaging.Abstractions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HR.FileUpload.Application.Tests.Features.Files.Commands.UploadFile;

/// <summary>
/// Senior Test Developer Notu: Toplu dosya yükleme (Bulk Upload) testleri.
/// Bu testler, "Kısmi Başarı" (Partial Success) senaryolarını ve işlem bütünlüğünü doğrular.
/// </summary>
public class BulkUploadFileCommandHandlerTests
{
    private readonly Mock<IGenericRepository<FileDocument>> _fileRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMinioService> _minioServiceMock;
    private readonly Mock<IUserGrpcClient> _userGrpcClientMock;
    private readonly Mock<IEventBus> _eventBusMock;
    private readonly Mock<ILogger<UploadFileCommandHandler>> _loggerMock;
    private readonly Mock<ILogger<BulkUploadFileCommandHandler>> _bulkLoggerMock;
    private readonly BulkUploadFileCommandHandler _handler;

    public BulkUploadFileCommandHandlerTests()
    {
        _fileRepositoryMock = new Mock<IGenericRepository<FileDocument>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _minioServiceMock = new Mock<IMinioService>();
        _userGrpcClientMock = new Mock<IUserGrpcClient>();
        _eventBusMock = new Mock<IEventBus>();
        _loggerMock = new Mock<ILogger<UploadFileCommandHandler>>();
        _bulkLoggerMock = new Mock<ILogger<BulkUploadFileCommandHandler>>();

        _handler = new BulkUploadFileCommandHandler(
            _fileRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _minioServiceMock.Object,
            _userGrpcClientMock.Object,
            _eventBusMock.Object,
            _loggerMock.Object,
            _bulkLoggerMock.Object);
    }

    /// <summary>
    /// Senaryo: 3 dosyanın hepsi geçerli ve başarılı şekilde yüklenir.
    /// Neden: Toplu işlemlerde tüm öğelerin başarıyla işlendiğini doğrulamalıyız.
    /// Doğrulama: SuccessCount 3 olmalı ve tüm FileStatuses Succeeded gelmeli.
    /// </summary>
    [Fact]
    public async Task Handle_AllFilesValid_ShouldReturnFullSuccess()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new BulkUploadFileCommand
        {
            UserId = userId,
            UserEmail = "bulk@test.com",
            Files = new List<BulkUploadItem>
            {
                new("file1.pdf", "application/pdf", 100, CreatePdfStream()),
                new("file2.pdf", "application/pdf", 200, CreatePdfStream()),
                new("file3.pdf", "application/pdf", 300, CreatePdfStream())
            }
        };

        _fileRepositoryMock.Setup(x => x.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _minioServiceMock.Setup(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("http://minio/doc.pdf");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue();
        result.Data.TotalCount.Should().Be(3);
        result.Data.SuccessCount.Should().Be(3);
        result.Data.FailureCount.Should().Be(0);
        result.Data.FileStatuses.All(s => s.Succeeded).Should().BeTrue();
    }

    /// <summary>
    /// Senaryo: 3 dosyadan 1'i zaten mevcut (çakışma), 1'i yükleme hatası alıyor, 1'i başarılı.
    /// Neden: Kısmi başarı (Partial Success) durumunda kullanıcının net rapor alması Senior bir gerekliliktir.
    /// Doğrulama: 1 Başarılı, 2 Başarısız raporlanmalı.
    /// </summary>
    [Fact]
    public async Task Handle_PartialSuccess_ShouldReturnMixedResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new BulkUploadFileCommand
        {
            UserId = userId,
            Files = new List<BulkUploadItem>
            {
                new("exists.pdf", "application/pdf", 100, CreatePdfStream()), // Var olan
                new("fail.pdf", "application/pdf", 200, CreatePdfStream()),   // Hatalı
                new("success.pdf", "application/pdf", 300, CreatePdfStream()) // Başarılı
            }
        };

        // Arrange: Her çağrı için sırasıyla farklı sonuçlar dönen bir dizi (Sequence) kuruyoruz.
        // 1. Dosya (exists.pdf): Mevcut (True) -> Yükleme atlanmalı
        // 2. Dosya (fail.pdf): Mevcut değil (False) -> Yüklemeye geçmeli -> Minio hatası fırlatacak
        // 3. Dosya (success.pdf): Mevcut değil (False) -> Yüklemeye geçmeli -> Başarılı olacak
        _fileRepositoryMock.SetupSequence(x => x.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false)
            .ReturnsAsync(false);

        // MinIO çağrılarını da sıraya koyuyoruz (ExistsAsync'ten 'false' dönenler buraya gelir)
        // 1. fail.pdf için ilk çağrı: Hata fırlat
        // 2. success.pdf için ikinci çağrı: Başarı dön
        _minioServiceMock.SetupSequence(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Upload Failed"))
            .ReturnsAsync("http://minio/success.pdf");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue(); // Bulk işlemin kendisi başarılı sayılır çünkü sonuç dönebiliyor
        result.Data.SuccessCount.Should().Be(1);
        result.Data.FailureCount.Should().Be(2);
        
        result.Data.FileStatuses.Should().Contain(s => s.FileName == "exists.pdf" && !s.Succeeded && s.Message.Contains("zaten mevcut"));
        result.Data.FileStatuses.Should().Contain(s => s.FileName == "fail.pdf" && !s.Succeeded && s.Message.Contains("beklenmedik"));
        result.Data.FileStatuses.Should().Contain(s => s.FileName == "success.pdf" && s.Succeeded);
    }

    private Stream CreatePdfStream()
    {
        return new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }); // PDF magic number
    }
}
