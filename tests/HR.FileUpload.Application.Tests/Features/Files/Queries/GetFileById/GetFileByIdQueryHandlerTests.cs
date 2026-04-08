using FluentAssertions;
using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Application.Features.Files.Queries.GetFileById;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Core.Interfaces;
using Moq;

namespace HR.FileUpload.Application.Tests.Features.Files.Queries.GetFileById;

/// <summary>
/// Senior Test Developer Notu:
/// Bu sınıf, GetFileByIdQueryHandler sınıfının iş mantığını (Business Logic) test eder.
/// Dosyaya erişim işleminin yetkilendirme (Authorization) ve varlık kontrolü (Existence Check)
/// senaryoları ele alınmıştır.
/// Yalnızca IGenericRepository bağımlılığı mock'landı; handler saf sorgulama mantığı içerdiğinden
/// başka dış servis gerektirmemektedir.
/// </summary>
public class GetFileByIdQueryHandlerTests
{
    private readonly Mock<IGenericRepository<FileDocument>> _fileRepositoryMock;
    private readonly GetFileByIdQueryHandler _handler;

    public GetFileByIdQueryHandlerTests()
    {
        // Bağımlılıkları hazırlıyoruz (Arrange): Bu handler sadece repository'e bağımlı.
        _fileRepositoryMock = new Mock<IGenericRepository<FileDocument>>();
        _handler = new GetFileByIdQueryHandler(_fileRepositoryMock.Object);
    }

    /// <summary>
    /// Senaryo: Veritabanında olmayan bir dosya sorgulandığında hata dönmeli.
    /// Neden: Null kontrolünün doğru çalıştığını doğrulamalıyız; null referans hatası (NullReferenceException)
    /// oluşmadan anımlı bir hata mesajı döndürüldüğünden emin olmalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenFileDoesNotExist()
    {
        // Arrange (Hazırlık): Rastgele bir FileId ile sorgu oluşturuyoruz.
        // Repository bu ID için null döndürecek (dosya yok senaryosu).
        var query = new GetFileByIdQuery(Guid.NewGuid(), Guid.NewGuid(), false);
        _fileRepositoryMock.Setup(x => x.GetByIdAsync(query.FileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FileDocument?)null);

        // Act (Eylem)
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert (Doğrulama): İşlem başarısız olmalı, Türkçe hata mesajı bekleniyor.
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain("Dosya bulunamadı.");
    }

    /// <summary>
    /// Senaryo: Başka birine ait bir dosyaya admin olmayan kullanıcı erişmeye çalışırsa hata dönmeli.
    /// Neden: Kullanıcıların sadece kendi dosyalarını görüebildiğini doğrulamalıyız.
    /// Bu test, yetkilendirme (Authorization) kuralının doğru uygulandığını gösterir.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUserIsNotAdminAndNotOwner()
    {
        // Arrange (Hazırlık): Dosya sahibi (ownerId) farklı, sorgulayan kişi (requestingUserId) farklı.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var requestingUserId = Guid.NewGuid();
        var query = new GetFileByIdQuery(fileId, requestingUserId, false);

        var fileDocument = new FileDocument
        {
            Id = fileId,
            UserId = ownerId,
            FileName = "test.pdf",
            UniqueId = Guid.NewGuid().ToString(),
            MinioBucketName = "bucket",
            MinioObjectName = "object"
        };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(fileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        // Act (Eylem)
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert (Doğrulama): Erişim engeli hatası dönmeli.
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain("Bu dosyaya erişim yetkiniz bulunmamaktadır.");
    }

    /// <summary>
    /// Senaryo: Kullanıcı kendi dosyasını sorguladığında erişim sağlanmalı. (Happy Path)
    /// Neden: Temel sorgu akışının (dosyayı getir → DTO'ya çevir → döndür) doğru çalıştığını doğrulamalıyız.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenUserIsOwner()
    {
        // Arrange (Hazırlık): Sorgulayan kullanıcı (ownerId) dosyanın sahibi.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var query = new GetFileByIdQuery(fileId, ownerId, false);

        var fileDocument = new FileDocument
        {
            Id = fileId,
            UserId = ownerId,
            FileName = "test.pdf",
            UniqueId = Guid.NewGuid().ToString(),
            MinioBucketName = "bucket",
            MinioObjectName = "object",
            MinioObjectUrl = "http://minio/test.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024
        };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(fileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        // Act (Eylem)
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert (Doğrulama): Sonuç başarılı ve DTO içinde doğru dosya bilgileri dönmeli.
        result.Succeeded.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.FileName.Should().Be(fileDocument.FileName);
    }

    /// <summary>
    /// Senaryo: Admin yetkisindeki kullanıcı herhangi bir dosyaya erişebilmeli.
    /// Neden: Admin kullanıcılarının tüm dosyaları görüntüleyebildiğini doğrulamalıyız.
    /// Yönetim ve denetim (audit) senaryoları için kritik bir özelliktir.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenUserIsAdmin()
    {
        // Arrange (Hazırlık): Admin (adminId) farklı bir sahibin (ownerId) dosyasını sorguluyor.
        var fileId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var query = new GetFileByIdQuery(fileId, adminId, true);

        var fileDocument = new FileDocument
        {
            Id = fileId,
            UserId = ownerId,
            FileName = "test.pdf",
            UniqueId = Guid.NewGuid().ToString(),
            MinioBucketName = "bucket",
            MinioObjectName = "object",
            MinioObjectUrl = "http://minio/test.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024
        };

        _fileRepositoryMock.Setup(x => x.GetByIdAsync(fileId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileDocument);

        // Act (Eylem)
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert (Doğrulama): Admin yetkisiyle erişim başarılı ve doğru dosya bilgileri dönmeli.
        result.Succeeded.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.FileName.Should().Be(fileDocument.FileName);
    }
}
