using Moq;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using HR.FileUpload.Application.Features.Files.Commands.UploadFile;
using HR.FileUpload.Application.Interfaces;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Messaging.Abstractions;
using HR.Shared.Contracts.Events;
using System.Linq.Expressions;
using HR.FileUpload.Application.DTOs;
using HR.Shared.Core.Wrappers;

namespace HR.FileUpload.Application.Tests.Features.Files.Commands.UploadFile;

/// <summary>
/// Senior Test Developer Notu:
/// Bu sınıf, UploadFileCommandHandler sınıfının iş mantığını (Business Logic) test eder.
/// Tüm dış bağımlılıklar (DB, MinIO, gRPC, EventBus) Moq kütüphanesi ile taklit (mock) edilmiştir.
/// Bu sayede testler hızlı çalışır ve dış sistemlerden etkilenmez.
/// </summary>
public class UploadFileCommandHandlerTests
{
    private readonly Mock<IGenericRepository<FileDocument>> _fileRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMinioService> _minioServiceMock;
    private readonly Mock<IUserGrpcClient> _userGrpcClientMock;
    private readonly Mock<IEventBus> _eventBusMock;
    private readonly Mock<ILogger<UploadFileCommandHandler>> _loggerMock;
    private readonly UploadFileCommandHandler _handler;

    public UploadFileCommandHandlerTests()
    {
        // Bağımlılıkları hazırlıyoruz (Arrange)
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
    /// Senaryo: Geçerli bir istek geldiğinde dosya başarıyla yüklenmeli. (Happy Path)
    /// Neden: Sistemin temel fonksiyonunun doğru çalıştığından emin olmalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenRequestIsValid()
    {
        // Arrange (Hazırlık)
        var userId = Guid.NewGuid();
        var command = new UploadFileCommand
        {
            UserId = userId,
            UserEmail = "test@example.com",
            FileName = "test.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024,
            FileStream = new MemoryStream(new byte[1024])
        };

        // Veritabanında aynı isimde dosya olmadığını varsayıyoruz.
        _fileRepositoryMock.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // MinIO yüklemesi başarılı diyoruz.
        _minioServiceMock.Setup(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("http://minio/test.pdf");

        // gRPC üzerinden kullanıcının bulunduğunu varsayıyoruz.
        _userGrpcClientMock.Setup(x => x.GetUserProfileAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileGrpcResult(true, userId.ToString(), "verified@example.com", "John", "Doe", "User"));

        // Act (Eylem)
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert (Doğrulama)
        result.Succeeded.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.FileName.Should().Be(command.FileName);

        // Kritik metodların çağrıldığını kontrol ediyoruz (Verify)
        _minioServiceMock.Verify(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _fileRepositoryMock.Verify(x => x.AddAsync(It.IsAny<FileDocument>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventBusMock.Verify(x => x.PublishAsync(It.IsAny<FileUploadedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Senaryo: Dosya boyutu 50MB'dan büyükse hata dönmeli.
    /// Neden: Kaynaklarımızı (Storage/Network) korumak için sınırların çalıştığını doğrulamalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenFileSizeExceedsLimit()
    {
        // Arrange
        var command = new UploadFileCommand
        {
            FileName = "large.pdf",
            FileSizeBytes = 51L * 1024 * 1024, // 51 MB
            FileStream = new MemoryStream(),
            ContentType = "application/pdf"
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("50MB'ı aşamaz"));
    }

    /// <summary>
    /// Senaryo: PDF dışında bir dosya yüklenmeye çalışıldığında hata dönmeli.
    /// Neden: Güvenlik ve sistem gereksinimi olarak sadece PDF kabul ettiğimizi doğrulamalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenExtensionIsInvalid()
    {
        // Arrange
        var command = new UploadFileCommand
        {
            FileName = "virus.exe",
            FileSizeBytes = 100,
            FileStream = new MemoryStream(),
            ContentType = "application/x-msdownload"
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Sadece PDF"));
    }

    /// <summary>
    /// Senaryo: Aynı isimde dosya varsa yükleme iptal edilmeli.
    /// Neden: Veri bütünlüğü ve kullanıcı deneyimi için mükerrer kayıtları engellemeliyiz.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenFileAlreadyExists()
    {
        // Arrange
        var command = new UploadFileCommand
        {
            UserId = Guid.NewGuid(),
            FileName = "existing.pdf",
            FileSizeBytes = 100,
            FileStream = new MemoryStream(new byte[100]),
            ContentType = "application/pdf"
        };

        _fileRepositoryMock.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("zaten mevcut"));
    }

    /// <summary>
    /// Senaryo: gRPC üzerinden kullanıcı bulunamazsa, komuttaki email ile devam edilmeli. (Resiliency)
    /// Neden: Dış servislerdeki geçici sorunların veya eksik verilerin ana süreci tamamen durdurmadığından emin olmalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldUseDefaultEmail_WhenUserNotFoundInGrpc()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var fallbackEmail = "fallback@test.com";
        var command = new UploadFileCommand
        {
            UserId = userId,
            UserEmail = fallbackEmail,
            FileName = "test.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 100,
            FileStream = new MemoryStream(new byte[100])
        };

        _fileRepositoryMock.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // gRPC kullanıcıyı bulamadı.
        _userGrpcClientMock.Setup(x => x.GetUserProfileAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileGrpcResult(false, "", "", "", "", ""));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert: Kafka'ya giden event'in içindeki email fallback email olmalı.
        _eventBusMock.Verify(x => x.PublishAsync(It.Is<FileUploadedEvent>(e => e.UserEmail == fallbackEmail), It.IsAny<CancellationToken>()), Times.Once);
    }
}
