using FluentAssertions;
using HR.FileUpload.Application.Features.Files.Commands.UploadFile;
using HR.FileUpload.Domain.Entities;
using HR.FileUpload.Application.Interfaces;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.Shared.Messaging.Abstractions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HR.FileUpload.Application.Tests.Common;

/// <summary>
/// Senior Test Developer Notu: Dayanıklılık (Resilience) Testleri.
/// Bu sınıf, altyapı servislerinin (MinIO, DB, Kafka, gRPC) hata fırlattığı "Worst Case" senaryolarını test eder.
/// Amacımız sistemin kontrollü bir şekilde hata dönmesini (Fail-fast/Graceful recovery) doğrulamaktır.
/// </summary>
public class FileUploadResilienceTests
{
    private readonly Mock<IGenericRepository<FileDocument>> _fileRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMinioService> _minioServiceMock;
    private readonly Mock<IUserGrpcClient> _userGrpcClientMock;
    private readonly Mock<IEventBus> _eventBusMock;
    private readonly Mock<ILogger<UploadFileCommandHandler>> _loggerMock;
    private readonly UploadFileCommandHandler _handler;

    public FileUploadResilienceTests()
    {
        _fileRepositoryMock = new Mock<IGenericRepository<FileDocument>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _minioServiceMock = new Mock<IMinioService>();
        _userGrpcClientMock = new Mock<IUserGrpcClient>();
        _eventBusMock = new Mock<IEventBus>();
        _loggerMock = new Mock<ILogger<UploadFileCommandHandler>>();

        _handler = new UploadFileCommandHandler(
            _fileRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _minioServiceMock.Object,
            _userGrpcClientMock.Object,
            _eventBusMock.Object,
            _loggerMock.Object);
    }

    /// <summary>
    /// Senaryo: MinIO servisi dosya yükleme sırasında "Connection Timeout" veya benzeri bir hata fırlatır.
    /// Neden: Altyapı servislerine ulaşılamadığında Handler'ın çökmeden kullanıcıya anlamlı bir hata mesajı dönmesi gerekir.
    /// Doğrulama: Result.Succeeded false olmalı ve loglarda hata kaydı (LogError) bulunmalıdır.
    /// </summary>
    [Fact]
    public async Task Handle_WhenMinioServiceThrowsException_ShouldReturnFailureResult()
    {
        // Arrange
        var command = CreateValidCommand();
        _fileRepositoryMock.Setup(x => x.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _minioServiceMock.Setup(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("MinIO Connection Error"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("beklenmedik bir sistem hatası"));
        
        // Log kaydı yapıldığını doğrula
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("beklenmedik hata")),
                It.IsAny<Exception>(),
                It.IsAny<System.Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Senaryo: Veritabanına kayıt sırasında beklenmedik bir SQL hatası oluşur.
    /// Neden: Veritabanı ile iletişim koptuğunda sistemin tutarlı kalması sağlanmalıdır.
    /// Doğrulama: Result fırlatılmamalı, Failure dönmelidir.
    /// </summary>
    [Fact]
    public async Task Handle_WhenDatabaseThrowsException_ShouldReturnFailureResult()
    {
        // Arrange
        var command = CreateValidCommand();
        _fileRepositoryMock.Setup(x => x.AddAsync(It.IsAny<FileDocument>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database Primary Key Violation or Connection Error"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("teknik ekiple iletişime geçin"));
    }

    /// <summary>
    /// Senaryo: gRPC User servisi yanıt vermez (Network Error).
    /// Neden: gRPC sorgusu ikincil bir işlemdir (UserEmail için). Bu hatanın ana süreci (yüklemeyi) bozmaması, fallback ile devam etmesi gerekir.
    /// Doğrulama: İşlem başarılı (Success) olmalı ve loglarda Warning bulunmalıdır.
    /// </summary>
    [Fact]
    public async Task Handle_WhenGrpcServiceThrowsException_ShouldContinueWithFallbackAndReturnSuccess()
    {
        // Arrange
        var command = CreateValidCommand();
        _userGrpcClientMock.Setup(x => x.GetUserProfileAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("gRPC Unavailable"));

        _fileRepositoryMock.Setup(x => x.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue();
        
        // gRPC hatasının loglanıp loglanmadığını kontrol et
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<System.Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private UploadFileCommand CreateValidCommand()
    {
        var stream = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }); // PDF header
        return new UploadFileCommand
        {
            UserId = Guid.NewGuid(),
            UserEmail = "test@resilience.com",
            FileName = "resilience_test.pdf",
            FileStream = stream,
            FileSizeBytes = stream.Length,
            ContentType = "application/pdf"
        };
    }
}
