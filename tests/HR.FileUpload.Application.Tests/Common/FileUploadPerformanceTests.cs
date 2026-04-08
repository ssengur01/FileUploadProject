using System.Diagnostics;
using FluentAssertions;
using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Application.Features.Files.Queries.GetMyFiles;
using HR.FileUpload.Domain.Entities;
using Xunit;

namespace HR.FileUpload.Application.Tests.Common;

/// <summary>
/// Senior Test Developer Notu: Performans (Efficiency) Testleri.
/// Bu sınıf, kodun işlem hızını (Latency) ve bellek/CPU maliyeti yüksek işlemleri test eder.
/// Gerçek bir ortamda mapping (AutoMapper vb.) ve büyük koleksiyon işlemlerinin darboğaz oluşturmamasını sağlar.
/// </summary>
public class FileUploadPerformanceTests
{
    /// <summary>
    /// Senaryo: Çok sayıda FileDocument içeren bir listenin DTO'ya dönüştürülmesi (Mapping).
    /// Neden: Veritabanından binlerce kayıt geldiğinde mapping işleminin milisaniye mertebesinde kalması beklenir.
    /// Doğrulama: 10.000 kaydın mapping işlemi 100ms'nin altında gerçekleşmelidir.
    /// </summary>
    [Fact]
    public void Mapping_LargeCollection_ShouldBePerformant()
    {
        // Arrange
        var documents = new List<FileDocument>();
        for (int i = 0; i < 10000; i++)
        {
            documents.Add(new FileDocument
            {
                Id = Guid.NewGuid(),
                FileName = $"Performance_Test_File_{i}.pdf",
                FileSizeBytes = 1024 * i,
                UniqueId = Guid.NewGuid().ToString(),
                UserId = Guid.NewGuid(),
                BlockchainStatus = BlockchainStatusValues.Confirmed
            });
        }

        // Act
        var sw = Stopwatch.StartNew();
        var dtos = documents.Select(d => d.ToDto()).ToList();
        sw.Stop();

        // Assert
        // Senior Notu: 10.000 nesnenin basit bir mapping işlemi modern bir işlemcide genellikle <10ms sürer. 
        // 100ms'lik bir eşik (Threshold), CI/CD ortamları için oldukça güvenli ve kabul edilebilir bir performanstır.
        sw.ElapsedMilliseconds.Should().BeLessThan(100, "10 bin nesnenin mapping işlemi 100ms'den uzun sürerse optimizasyon gereklidir.");
        dtos.Count.Should().Be(10000);
    }

    /// <summary>
    /// Senaryo: Dosya UniqueId ve Path üretim algoritmasının hızı.
    /// Neden: Yüksek trafik altında GUID ve string manipülasyonları CPU maliyetini artırabilir.
    /// Doğrulama: 100.000 benzersiz ID üretimi 200ms'nin altında olmalıdır.
    /// </summary>
    [Fact]
    public void UniqueIdGeneration_Throughput_ShouldBePerformant()
    {
        // Arrange
        int count = 100000;
        
        // Act
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < count; i++)
        {
            var uniqueId = $"DOC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24];
        }
        sw.Stop();

        // Assert
        sw.ElapsedMilliseconds.Should().BeLessThan(200, "ID üretimi yüksek yoğunluklu trafik için optimize edilmelidir.");
    }
}
