using System.Linq.Expressions;
using FluentAssertions;
using HR.FileUpload.Application.Features.Files.Queries.GetMyFiles;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Core.Interfaces;
using Moq;

namespace HR.FileUpload.Application.Tests.Features.Files.Queries.GetMyFiles;

/// <summary>
/// Senior Test Developer Notu:
/// Bu sınıf, GetMyFilesQueryHandler sınıfının iş mantığını (Business Logic) test eder.
/// Handler'un sadece istekte bulunan kullanıcıya ait dosyaları getirdiğini,
/// ve bu dosyaları oluşturulma tarihine göre doğru sıraladığını doğrulamalıyız.
/// Yalnızca IGenericRepository bağımlılığı mock'landı; başka dış servis gerekmemektedir.
/// </summary>
public class GetMyFilesQueryHandlerTests
{
    private readonly Mock<IGenericRepository<FileDocument>> _fileRepositoryMock;
    private readonly GetMyFilesQueryHandler _handler;

    public GetMyFilesQueryHandlerTests()
    {
        // Bağımlılıkları hazırlıyoruz (Arrange): Bu handler sadece repository'e bağımlı.
        _fileRepositoryMock = new Mock<IGenericRepository<FileDocument>>();
        _handler = new GetMyFilesQueryHandler(_fileRepositoryMock.Object);
    }

    /// <summary>
    /// Senaryo: Kullanıcının hiç dosyası yoksa boş liste dönmeli.
    /// Neden: Boş koleksiyon durumunun düzgün ele alındığını doğrulamalıyız.
    /// Handler boş liste için hata fırlatmamalı, başarılı ama boş sonuc döndermeli.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnEmptyList_WhenUserHasNoFiles()
    {
        // Arrange (Hazırlık): Rastgele bir kullanıcı ID'si ile sorgu oluşturuyoruz.
        // Repository boş liste döndürecek şekilde ayarlanıyor.
        var userId = Guid.NewGuid();
        var query = new GetMyFilesQuery(userId);
        
        _fileRepositoryMock.Setup(x => x.FindAsync(It.IsAny<Expression<Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FileDocument>());

        // Act (Eylem)
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert (Doğrulama): İşlem başarılı ama liste boş dönmeli.
        result.Succeeded.Should().BeTrue();
        result.Data.Should().BeEmpty();
    }

    /// <summary>
    /// Senaryo: Kullanıcının dosyaları varsa, en yeni oluşturulan dosya en başta olacak şekilde sıralanmalı.
    /// Neden: Kullanıcı arayüzünde dosyaların „en yeni“ önce görünmesini istiyoruz.
    /// Handler içindeki `OrderByDescending(f => f.CreatedAt)` ifadesinin doğru çalıştığını test ediyoruz.
    /// </summary>
    [Fact]
    public async Task Handle_ShouldReturnFilesOrderedByDateDescending_WhenUserHasFiles()
    {
        // Arrange (Hazırlık): Farklı CreatedAt değerlerine sahip 3 dosya oluşturuyoruz.
        // Beklenen sıralama: new.pdf (en yeni) > old.pdf > older.pdf (en eski)
        var userId = Guid.NewGuid();
        var query = new GetMyFilesQuery(userId);
        
        var files = new List<FileDocument>
        {
            new FileDocument { Id = Guid.NewGuid(), UserId = userId, FileName = "old.pdf", CreatedAt = DateTime.UtcNow.AddHours(-1) },
            new FileDocument { Id = Guid.NewGuid(), UserId = userId, FileName = "new.pdf", CreatedAt = DateTime.UtcNow },
            new FileDocument { Id = Guid.NewGuid(), UserId = userId, FileName = "older.pdf", CreatedAt = DateTime.UtcNow.AddDays(-1) }
        };

        _fileRepositoryMock.Setup(x => x.FindAsync(It.IsAny<Expression<Func<FileDocument, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(files);

        // Act (Eylem)
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert (Doğrulama): 3 dosya dönmeli ve yeniden eskiye doğru sıralanmış olmalı.
        result.Succeeded.Should().BeTrue();
        result.Data.Should().HaveCount(3);
        result.Data![0].FileName.Should().Be("new.pdf");
        result.Data![1].FileName.Should().Be("old.pdf");
        result.Data![2].FileName.Should().Be("older.pdf");
    }
}
