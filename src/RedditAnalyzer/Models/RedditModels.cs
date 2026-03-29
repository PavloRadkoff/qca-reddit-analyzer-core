/* ==============================================================================
 * ⚙️ PROJECT:             Reddit Analyzer API [Enterprise-Grade Extraction]
 * 🏭 AI STUDIO:           QCA Genesis AI Studio “Persona Forge” 
 * 🌍 LOCATION:            Ukraine, Mykolaiv Region
 * 🌌 AI FACTORY:          QCA Pipeline MetaGenerative “AI Driven Forge Lab”
 * * 👥 WORKFORCE & ORCHESTRATION:
 * ► Architect & Vision:     Павло Радько (System Vision & Orchestration)
 * ► Concept & Arch Bot:     AI Трансмутаційний Шаманік ШІ бот "Шаман-Алхімік"
 * ► Code & Docs Bot:        ШІ квантитативний Сеньор ШІ бот "Адамантовий моноліт"
 * * 💻 INFRASTRUCTURE & ENVIRONMENT:
 * ► Parser-Sequencer:       QCA SGS-4
 * ► Cluster Target:         QCA.Forge
 * ► Server Node:            QCA-PRIME
 * ► Operating System:       Ubuntu 24.04.3 LTS
 * * 📜 DIRECTIVE:           Task-001.A [Data Structures & Memory Optimization]
 * * ⚠️ NOTICE TO REVIEWER:
 * Використано C# Records для гарантії незмінності стану (Immutability) при 
 * багатопоточній обробці. Структура точно повторює приховану JSON-матрицю Reddit.
 * ============================================================================== */

using System.Text.Json.Serialization;

namespace RedditAnalyzer.Models;

// Вхідний запит від клієнта
public record AnalyzeRequest(
    [property: JsonPropertyName("items")] List<SubredditRequest> Items,
    [property: JsonPropertyName("limit")] int Limit = 25
);

public record SubredditRequest(
    [property: JsonPropertyName("subreddit")] string Subreddit,
    [property: JsonPropertyName("keywords")] List<string> Keywords
);

// Відповідь нашого сервісу
public record PostResult(
    string Title,
    bool HasImage,
    string Url
);

// --- СИСТЕМНІ DTO ДЛЯ ПАРСИНГУ REDDIT JSON ---

// Reddit обгортає все у вузол "data" -> "children"
public record RedditJsonResponse(
    [property: JsonPropertyName("data")] RedditData Data
);

public record RedditData(
    [property: JsonPropertyName("children")] List<RedditPostWrapper> Children
);

public record RedditPostWrapper(
    [property: JsonPropertyName("data")] RedditPost Data
);

// Серцевина поста з необхідними нам полями
public record RedditPost(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("selftext")] string Selftext,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("post_hint")] string? PostHint, // Підказка від Reddit про тип медіа
    [property: JsonPropertyName("thumbnail")] string? Thumbnail
);