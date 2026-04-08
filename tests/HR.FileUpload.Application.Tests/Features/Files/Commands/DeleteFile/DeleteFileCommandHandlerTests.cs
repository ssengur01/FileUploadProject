using FluentAssertions;
using HR.FileUpload.Application.Features.Files.Commands.DeleteFile;
using HR.FileUpload.Application.Interfaces;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.Shared.Messaging.Abstractions;
using Microsoft.Extensions.Logging;
using Moq;

namespace HR.FileUpload.Application.Tests.Features.Files.Commands.DeleteFile;

/// <summary>
/// Senior Test Developer Notu:
/// Bu sınıf, DeleteFileCommandHandler sınıfının iş mantığını (Business Logic) test eder.
/// Dosya silme işleminin yetkilendirme (Authorization), varlık kontrolü (Existence Check),
/// ve hata toleransı (Fault Tolerance) gibi kritik senaryoları ele alınmıştır.
/// Tüm dış bağımlılıklar (DB, MinIO, EventBus) Moq kütüphanesi ile taklit (mock) edilmiştir.
/// </summary>
public class DeleteFileCommandHandlerTests
{
    private readonly Mock<IGenericRepository<FileDocument>> _fileRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMinioService> _minioServiceMock;
    private readonly Mock<IEventBus> _eventBusMock;
    private readonly Mock<ILogger<DeleteFileCommandHandler>> _loggerMock;
    private readonly DeleteFileCommandHandler _handler;

    public DeleteFileCommandHandlerTests()
    {
        // Bağımlılıkları hazırlıyoruz (Arrange)
        _fileRepositoryMock = new Mock<IGenericRepository<FileDocument>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _minioServiceMock = new Mock<IMinioService>();
        _eventBusMock = new Mock<IEventBus>();
        _loggerMock = new Mock<ILogger<DeleteFileCommandHandler>>();

        _handler = new DeleteFileCommandHandler(
            _fileRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _minioServiceMock.Object,
            _eventBusMock.Object,
            _loggerMock.Object);
    }

    /// <summary>
    /// Senaryo: Veritabanında olmayan bir dosya silinmeye çalışıldığında hata dönmeli.
    /// Neden: Mevcut olmayan kaynaklara yapılan işlemlerin zararsızca ele alındığını doğrulamalıyız.
    /// Doğrulama: MinIO, DB silme ve Event yayını gibi yan etkilerin hiçbirinin tetiklenmediğini kontrol ediyoruz.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenFileDoesNotExist()
    {
        // Arrange (Hazırlık): Rastgele bir dosya ID'si ile silme komutu oluşturuyoruz.
        var command = new DeleteFileCommand { FileId = Guid.NewGuid(), RequestingUserId = Guid.NewGuid(), IsAdmin = false };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(command.FileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FileDocument?)null);

        // Act (Eylem)
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert (Doğrulama): İşlem başarısız olmalı ve hiçbir yan etki tetiklenmemeli.
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain("Dosya bulunamadı.");

        _minioServiceMock.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _fileRepositoryMock.Verify(x => x.DeleteAsync(It.IsAny<FileDocument>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _eventBusMock.Verify(x => x.PublishAsync(It.IsAny<IIntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Senaryo: Dosya sahibi olmayan ve admin yetkisi bulunmayan bir kullanıcı silmeye çalışırsa hata dönmeli.
    /// Neden: Yetkilendirme (Authorization) kurallarının doğru çalıştığını doğrulamalıyız.
    /// Güvenlik açısından başka kullanıcıların dosyalarının silinemediğinden emin olmalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUserIsNotAdminAndNotOwner()
    {
        // Arrange (Hazırlık): Dosya sahibi (ownerId) ile isteği yapan kullanıcı (requestingUserId) farklı.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid(); // Different from ownerId
        var command = new DeleteFileCommand { FileId = fileId, RequestingUserId = requestingUserId, IsAdmin = false };

        var fileDocument = new FileDocument 
        { 
            Id = fileId,
            UserId = ownerId, 
            FileName = "test.pdf", 
            ContentType = "application/pdf", 
            FileSizeBytes = 1024, 
            MinioBucketName = "bucket", 
            MinioObjectName = "object_id",
            UniqueId = Guid.NewGuid().ToString()
        };
        
        _fileRepositoryMock.Setup(x => x.GetByIdAsync(command.FileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        // Act (Eylem)
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert (Doğrulama): Yetkilendirme hatası dönmeli ve silme işlemleri hiç yapılmamalı.
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain("Bu dosyayı silme yetkiniz bulunmamaktadır.");

        _minioServiceMock.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _fileRepositoryMock.Verify(x => x.DeleteAsync(It.IsAny<FileDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Senaryo: Dosya sahibi kendi dosyasını sildiğinde işlem başarıyla tamamlanmalı. (Happy Path)
    /// Neden: Temel silme akışının (MinIO'dan sil → DB'den sil → Event yayınla) doğru çalıştığını doğrulamalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenUserIsOwner()
    {
        // Arrange (Hazırlık): Dosya sahibi kendi dosyasını siliyor.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var command = new DeleteFileCommand { FileId = fileId, RequestingUserId = ownerId, IsAdmin = false };

        var fileDocument = new FileDocument 
        { 
            Id = fileId,
            UserId = ownerId, 
            FileName = "test.pdf", 
            ContentType = "application/pdf", 
            FileSizeBytes = 1024, 
            MinioBucketName = "bucket", 
            MinioObjectName = "object_id",
            UniqueId = Guid.NewGuid().ToString()
        };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(command.FileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        _minioServiceMock.Setup(x => x.DeleteAsync(fileDocument.MinioBucketName, fileDocument.MinioObjectName, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act (Eylem)
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert (Doğrulama): İşlem başarılı, tüm adımlar (MinIO sil, DB sil, Event yayınla) gerçekleşmeli.
        result.Succeeded.Should().BeTrue();
        
        _minioServiceMock.Verify(x => x.DeleteAsync(fileDocument.MinioBucketName, fileDocument.MinioObjectName, It.IsAny<CancellationToken>()), Times.Once);
        _fileRepositoryMock.Verify(x => x.DeleteAsync(fileDocument, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventBusMock.Verify(x => x.PublishAsync(It.Is<FileDeletedEvent>(e => e.UniqueId == fileDocument.UniqueId), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Senaryo: Admin yetkisine sahip bir kullanıcı, başkasının dosyasını silebilmeli.
    /// Neden: Admin kullanıcılarının tüm dosyalar üzerinde yönetim yetkisinin olduğunu doğrulamalıyız.
    /// Bu, yönetim paneli gibi senaryolarda kritik bir özelliktir.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenUserIsAdminAndNotOwner()
    {
        // Arrange (Hazırlık): Admin (adminId), dosya sahibi (ownerId) olmadığı halde silme komutu gönderiyor.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var command = new DeleteFileCommand { FileId = fileId, RequestingUserId = adminId, IsAdmin = true };

        var fileDocument = new FileDocument 
        { 
            Id = fileId,
            UserId = ownerId, 
            FileName = "test.pdf", 
            ContentType = "application/pdf", 
            FileSizeBytes = 1024, 
            MinioBucketName = "bucket", 
            MinioObjectName = "object_id",
            UniqueId = Guid.NewGuid().ToString()
        };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(command.FileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        // Act (Eylem)
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert (Doğrulama): Admin yetkisiyle silme başarılı olmalı.
        result.Succeeded.Should().BeTrue();
        
        _minioServiceMock.Verify(x => x.DeleteAsync(fileDocument.MinioBucketName, fileDocument.MinioObjectName, It.IsAny<CancellationToken>()), Times.Once);
        _fileRepositoryMock.Verify(x => x.DeleteAsync(fileDocument, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Senaryo: MinIO silme işlemi başarısız olsa bile, DB silme ve Event yayını devam etmeli. (Fault Tolerance)
    /// Neden: Dış servis hatalarının (MinIO çökmesi gibi) ana veri tutarlılığını bozmaması gerekir.
    /// Handler, MinIO hatasını loglar ama DB kaydını siler ve event'i yayınlar.
    /// Bu yaklaşım, "eventual consistency" prensibiyle uyumludur.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldProceedAndReturnSuccess_WhenMinioDeleteFails()
    {
        // Arrange (Hazırlık): MinIO silme işlemi hata fırlatacak şekilde ayarlanıyor.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var command = new DeleteFileCommand { FileId = fileId, RequestingUserId = ownerId, IsAdmin = false };

        var fileDocument = new FileDocument 
        { 
            Id = fileId,
            UserId = ownerId, 
            FileName = "test.pdf", 
            ContentType = "application/pdf", 
            FileSizeBytes = 1024, 
            MinioBucketName = "bucket", 
            MinioObjectName = "object_id",
            UniqueId = Guid.NewGuid().ToString()
        };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(command.FileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        _minioServiceMock.Setup(x => x.DeleteAsync(fileDocument.MinioBucketName, fileDocument.MinioObjectName, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("MinIO offline"));

        // Act (Eylem)
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert (Doğrulama): MinIO hatası olsa bile işlem başarılı sayılmalı.
        result.Succeeded.Should().BeTrue();
        
        _minioServiceMock.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        // It should still delete from DB
        _fileRepositoryMock.Verify(x => x.DeleteAsync(fileDocument, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventBusMock.Verify(x => x.PublishAsync(It.IsAny<FileDeletedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
