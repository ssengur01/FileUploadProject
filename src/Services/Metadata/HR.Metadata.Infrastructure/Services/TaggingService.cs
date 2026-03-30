using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using HR.Metadata.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace HR.Metadata.Infrastructure.Services;

public class TaggingService : ITaggingService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private const string GeminiModel = "gemini-2.5-flash";

    public TaggingService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Gemini:ApiKey"] ?? throw new ArgumentNullException("Gemini:ApiKey missing");
    }

    public async Task<List<string>> SuggestTagsAsync(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return new List<string>();

        try
        {
            var analysisText = content.Length > 1000 ? content.Substring(0, 1000) : content;

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = $"Aşağıdaki döküman metnini analiz et ve içeriğini en iyi tanımlayan en fazla 5 kategori/etiket adını virgülle ayrılmış olarak Türkçe ver (örneğin: Özgeçmiş, Sözleşme, Fatura, Teknik Döküman, Toplantı Notları vb.). Sadece etiketleri dön, başka hiçbir açıklama yapma: {analysisText}" }
                        }
                    }
                }
            };

            var jsonRequest = JsonSerializer.Serialize(requestBody);
            var contentString = new StringContent(jsonRequest, System.Text.Encoding.UTF8, "application/json");

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{GeminiModel}:generateContent?key={_apiKey}";
            var response = await _httpClient.PostAsync(url, contentString);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Gemini API Error: {error}");
                return new List<string> { "Unclassified" };
            }

            var jsonResponseString = await response.Content.ReadAsStringAsync();
            var jsonResponse = JsonSerializer.Deserialize<GeminiResponse>(jsonResponseString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            var aiResult = jsonResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;

            if (string.IsNullOrWhiteSpace(aiResult)) return new List<string> { "General" };

            return aiResult.Split(',')
                .Select(t => t.Trim().Trim('*', ' '))
                .Where(t => !string.IsNullOrEmpty(t))
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"AI Tagging Exception: {ex.Message}");
            return new List<string> { "General" };
        }
    }

    public async Task<string> GenerateSummaryAsync(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return "Özetlenecek içerik bulunamadı.";

        try
        {
            // Metin çok uzunsa kırp (yaklaşık 80.000 kelime / 100.000 karakter limiti)
            var analysisText = content.Length > 100000 ? content.Substring(0, 100000) : content;

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = $"Aşağıdaki döküman metnini oku ve en kritik, en önemli 3 ila 5 maddeyi çıkararak Türkçe bir özet oluştur. Özeti okuması kolay madde imleri (bullet points) şeklinde ver. Başka hiçbir gereksiz açıklama ekleme:\n\n{analysisText}" }
                        }
                    }
                }
            };

            var jsonRequest = JsonSerializer.Serialize(requestBody);
            var contentString = new StringContent(jsonRequest, System.Text.Encoding.UTF8, "application/json");

            int maxRetries = 3;
            int delayMs = 1500;
            HttpResponseMessage response = null;

            for (int i = 0; i < maxRetries; i++)
            {
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{GeminiModel}:generateContent?key={_apiKey}";
                response = await _httpClient.PostAsync(url, contentString);

                if (response.IsSuccessStatusCode)
                {
                    break;
                }

                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests) // 429
                {
                    if (i == maxRetries - 1) break; // Don't delay on the last attempt
                    Console.WriteLine($"Gemini API Throttled (429). Retrying in {delayMs}ms... (Attempt {i + 1}/{maxRetries})");
                    await Task.Delay(delayMs);
                    delayMs *= 2; // Exponential backoff
                    
                    // Re-create content stream
                    contentString = new StringContent(jsonRequest, System.Text.Encoding.UTF8, "application/json");
                }
                else
                {
                    break; // Break on other errors
                }
            }

            if (response == null || !response.IsSuccessStatusCode)
            {
                var error = response != null ? await response.Content.ReadAsStringAsync() : "No response";
                var statusCode = response?.StatusCode.ToString() ?? "Unknown";
                Console.WriteLine($"Gemini API Summary Error (Status: {statusCode}): {error}");
                
                // 400 hatası genellikle içerik çok uzun olduğunda veya güvenlik filtresine takıldığında gelir
                if (response?.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    return "Belge içeriği çok karmaşık veya çok uzun olduğu için yapay zeka tarafından özetlenemedi. (Hata: 400)";
                }

                if (response?.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    return "Yapay zeka servisinin geçici yoğunluğu nedeniyle özet oluşturulamadı (Limit aşıldı). Lütfen biraz bekleyip tekrar deneyin.";
                }

                return "Belge özetlenirken teknik bir sorun oluştu. Lütfen daha sonra tekrar deneyin.";
            }

            var jsonResponseString = await response.Content.ReadAsStringAsync();
            var jsonResponse = JsonSerializer.Deserialize<GeminiResponse>(jsonResponseString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            var aiResult = jsonResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;

            if (string.IsNullOrWhiteSpace(aiResult))
            {
                // Canditates boşsa genellikle güvenlik filtresi (HARM_CATEGORY) tetiklenmiştir
                return "Yapay zeka bu belge içeriğini güvenlik politikaları veya teknik kısıtlar nedeniyle özetleyemedi.";
            }

            return aiResult.Trim();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"AI Summary Exception: {ex.Message}");
            return "Özet oluşturulurken sistemsel bir hata meydana geldi.";
        }
    }

    private class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<Candidate> Candidates { get; set; }
    }

    private class Candidate
    {
        [JsonPropertyName("content")]
        public ResponseContent Content { get; set; }
    }

    private class ResponseContent
    {
        [JsonPropertyName("parts")]
        public List<Part> Parts { get; set; }
    }

    private class Part
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }
    }
}
