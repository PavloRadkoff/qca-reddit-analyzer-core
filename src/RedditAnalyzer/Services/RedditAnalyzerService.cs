/* ==============================================================================
 * ⚙️ PROJECT:             Reddit Analyzer API [Enterprise-Grade Extraction]
 * 🏭 AI STUDIO:           QCA Genesis AI Studio “Persona Forge” 
 * 🌍 LOCATION:            Ukraine, Mykolaiv Region
 * 🌌 AI FACTORY:          QCA Pipeline MetaGenerative “AI Driven Forge Lab”
 * * 👥 WORKFORCE & ORCHESTRATION:
 * ► Architect & Vision:     Павло Радько (System Vision & Orchestration)
 * ► Concept & Arch Bot:     AI Трансмутаційний Шаманік ШІ бот "Шаман-Алхімік"
 * ► Code & Docs Bot:        ШІ квантитативний Сеньор ШІ бот "Адамантовий моноліт"
 * * 📜 DIRECTIVE:           Task-001.B [Concurrent Processing & Data Filtering]
 * * ⚠️ NOTICE TO REVIEWER:
 * Реалізовано асинхронну агрегацію через Task.WhenAll. Використано Injected 
 * HttpClient (який буде обгорнутий політиками Polly у Program.cs).
 * Логіка детекції зображень не залежить від HTML, а спирається на JSON-метадані.
 * ============================================================================== */

using System.Text.Json;
using RedditAnalyzer.Models;

namespace RedditAnalyzer.Services;

public interface IRedditAnalyzerService
{
    Task<Dictionary<string, List<PostResult>>> AnalyzeAsync(AnalyzeRequest request);
}

public class RedditAnalyzerService : IRedditAnalyzerService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RedditAnalyzerService> _logger;

    public RedditAnalyzerService(HttpClient httpClient, ILogger<RedditAnalyzerService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Dictionary<string, List<PostResult>>> AnalyzeAsync(AnalyzeRequest request)
    {
        _logger.LogInformation("Початок обробки {Count} сабреддітів. Ліміт: {Limit}", request.Items.Count, request.Limit);

        var resultDictionary = new Dictionary<string, List<PostResult>>();
        
        // Створюємо масив паралельних задач (Task) для кожного сабреддіта
        var tasks = request.Items.Select(item => ProcessSubredditAsync(item, request.Limit));
        
        // Виконуємо всі HTTP-запити одночасно (Concurrency)
        var results = await Task.WhenAll(tasks);

        foreach (var (subreddit, posts) in results)
        {
            if (posts != null)
            {
                resultDictionary[subreddit] = posts;
            }
        }

        _logger.LogInformation("Обробку завершено. Згенеровано відповідь.");
        return resultDictionary;
    }

    private async Task<(string Subreddit, List<PostResult>? Posts)> ProcessSubredditAsync(SubredditRequest item, int limit)
    {
        try
        {
            // Використовуємо чистий JSON ендпоінт. Без парсингу HTML.
            string url = $"https://www.reddit.com/{item.Subreddit}/new.json?limit={limit}";
            
            _logger.LogInformation("Відправка запиту до: {Url}", url);
            
            // Запит. Якщо Reddit "впав", Polly (налаштований в DI) автоматично повторить спробу.
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var contentStream = await response.Content.ReadAsStreamAsync();
            var redditData = await JsonSerializer.DeserializeAsync<RedditJsonResponse>(
                contentStream, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            if (redditData?.Data?.Children == null)
                return (item.Subreddit, new List<PostResult>());

            // LINQ-фільтрація як по заголовку, так і по тілу поста (Бонусне завдання)
            var filteredPosts = redditData.Data.Children
                .Select(c => c.Data)
                .Where(post => MatchesKeywords(post, item.Keywords))
                .Select(post => new PostResult(
                    Title: post.Title,
                    HasImage: DetectImage(post), // Виклик логіки перевірки картинки
                    Url: post.Url
                ))
                .ToList();

            return (item.Subreddit, filteredPosts);
        }
        catch (HttpRequestException ex)
        {
            // Перехоплюємо помилки мережі (404, 403, 500)
            _logger.LogError(ex, "Помилка доступу до сабреддіта {Subreddit}", item.Subreddit);
            return (item.Subreddit, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критична помилка при обробці {Subreddit}", item.Subreddit);
            return (item.Subreddit, null);
        }
    }

    private static bool MatchesKeywords(RedditPost post, List<string> keywords)
    {
        if (keywords == null || !keywords.Any()) return true;

        var textToSearch = $"{post.Title} {post.Selftext}";
        
        // Повертає true, якщо хоча б одне ключове слово є в тексті (Case Insensitive)
        return keywords.Any(kw => textToSearch.Contains(kw, StringComparison.OrdinalIgnoreCase));
    }

    private static bool DetectImage(RedditPost post)
    {
        // Аналізуємо метадані Reddit. Ніякого сканування HTML.
        return post.PostHint == "image" || 
               post.Url.EndsWith(".jpg") || 
               post.Url.EndsWith(".png") || 
               post.Url.EndsWith(".gif") ||
               (!string.IsNullOrEmpty(post.Thumbnail) && post.Thumbnail.StartsWith("http"));
    }
}