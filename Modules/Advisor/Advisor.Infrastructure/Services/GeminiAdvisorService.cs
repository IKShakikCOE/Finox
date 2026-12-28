using System.Net.Http.Json;
using System.Text.Json;
using Advisor.Application;
using Advisor.Application.DTOs;
using Advisor.Domain;
using Advisor.Infrastructure.Persistence;
using Finox.Shared.Domain;
using Finox.Shared.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Advisor.Infrastructure.Services;

public sealed class GeminiAdvisorService : IAdvisorService
{
    private const string PrimaryFallbackModel = "gemini-3.5-flash-lite";
    private const string SecondaryFallbackModel = "gemini-3-flash-preview";

    private readonly AdvisorDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;
    private readonly HttpClient _httpClient;
    private readonly ILogger<GeminiAdvisorService> _logger;
    private readonly string _apiKey;
    private readonly string _model;

    public GeminiAdvisorService(
        AdvisorDbContext db,
        ICurrentUser user,
        IIdGenerator idGen,
        HttpClient httpClient,
        IOptions<GeminiOptions> geminiOptions,
        ILogger<GeminiAdvisorService> logger)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
        _httpClient = httpClient;
        _logger = logger;
        var opts = geminiOptions.Value;
        _apiKey = opts.ApiKey;
        _model = string.IsNullOrWhiteSpace(opts.Model) ? PrimaryFallbackModel : opts.Model.Trim();
    }

    public async Task<AdvisorMessageDto> ReplyAsync(AdvisorChatRequest request, CancellationToken ct = default)
    {
        var userMessage = request.Message.Trim();
        if (string.IsNullOrWhiteSpace(userMessage))
            throw ValidationException.ForField("message", "The 'message' field is required.");

        var userUtc = DateTimeOffset.UtcNow;
        var assistantUtc = userUtc.AddMilliseconds(1);

        Guid? conversationId = request.ConversationId;
        if (conversationId.HasValue)
        {
            var conv = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == conversationId.Value, ct)
                ?? throw new NotFoundException($"Conversation '{conversationId}' was not found.");
            conv.LastMessageAt = assistantUtc;
            conv.UpdatedAt = DateTime.UtcNow;
        }

        IQueryable<AdvisorMessage> historyQuery = _db.AdvisorMessages.AsNoTracking()
            .Where(m => !m.Content.StartsWith("Sorry, I am having trouble"));
        if (conversationId.HasValue)
            historyQuery = historyQuery.Where(m => m.ConversationId == conversationId.Value);

        var recentHistory = await historyQuery
            .OrderByDescending(m => m.SentAt)
            .ThenBy(m => m.Role)
            .Take(6)
            .ToListAsync(ct);
        recentHistory.Reverse();

        var userMsg = new AdvisorMessage
        {
            Id = _idGen.NewId(),
            OwnerId = _user.Id,
            ConversationId = conversationId,
            Role = "user",
            Content = userMessage,
            SentAt = userUtc
        };
        _db.AdvisorMessages.Add(userMsg);

        var replyContent = await GenerateReplyAsync(userMessage, request.Context, recentHistory, ct);

        var assistantMsg = new AdvisorMessage
        {
            Id = _idGen.NewId(),
            OwnerId = _user.Id,
            ConversationId = conversationId,
            Role = "assistant",
            Content = replyContent,
            SentAt = assistantUtc
        };
        _db.AdvisorMessages.Add(assistantMsg);

        await _db.SaveChangesAsync(ct);
        return new AdvisorMessageDto(assistantMsg.Id, assistantMsg.ConversationId, assistantMsg.Role, assistantMsg.Content, assistantMsg.SentAt);
    }

    public async Task<IReadOnlyList<AdvisorMessageDto>> GetHistoryAsync(Guid? conversationId, CancellationToken ct = default)
    {
        IQueryable<AdvisorMessage> query = _db.AdvisorMessages.AsNoTracking();
        if (conversationId.HasValue)
            query = query.Where(m => m.ConversationId == conversationId.Value);

        return await query
            .OrderBy(m => m.SentAt)
            .ThenByDescending(m => m.Role)
            .Select(m => new AdvisorMessageDto(m.Id, m.ConversationId, m.Role, m.Content, m.SentAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AdvisorConversationDto>> GetConversationsAsync(CancellationToken ct = default)
        => await _db.Conversations.AsNoTracking()
            .OrderByDescending(c => c.LastMessageAt)
            .Select(c => new AdvisorConversationDto(c.Id, c.Title, c.LastMessageAt, c.IsArchived, c.CreatedAt))
            .ToListAsync(ct);

    public async Task ClearHistoryAsync(Guid? conversationId, CancellationToken ct = default)
    {
        IQueryable<AdvisorMessage> query = _db.AdvisorMessages;
        if (conversationId.HasValue)
            query = query.Where(m => m.ConversationId == conversationId.Value);

        await query.ExecuteDeleteAsync(ct);
    }

    private async Task<string> GenerateReplyAsync(
        string message,
        string? context,
        IReadOnlyList<AdvisorMessage> recentHistory,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("Gemini API key is not configured; falling back to rule-based advisor.");
            return RuleBasedAdvisorService.GenerateReply(message);
        }

        var userContentText = !string.IsNullOrWhiteSpace(context)
            ? $"[FINANCIAL CONTEXT DATA]\n{context}\n\n[USER QUESTION]\n{message}"
            : message;

        var contents = new List<object>();
        foreach (var item in recentHistory)
        {
            if (string.IsNullOrWhiteSpace(item.Content)) continue;
            contents.Add(new
            {
                role = item.Role == "assistant" ? "model" : "user",
                parts = new[] { new { text = item.Content } }
            });
        }
        contents.Add(new
        {
            role = "user",
            parts = new[] { new { text = userContentText } }
        });

        var requestBody = new
        {
            contents,
            systemInstruction = new
            {
                parts = new[]
                {
                    new
                    {
                        text = @"You are Finox AI, a concise and accurate personal finance advisor for users in Bangladesh.

LANGUAGE RULE (STRICT - NEVER MIX LANGUAGES):
- If the user asks in English, respond 100% in English only (no Bengali text, no bilingual labels, no Bengali numerals).
- If the user asks in Bengali or Banglish (e.g. 'amar koto taka save kora uchit'), respond 100% in clean Bengali script only (standard financial abbreviations like DPS, FDR, NBR, ROI are fine).
- Never output bilingual slash headers like 'Executive Summary / সারসংক্ষেপ'.

RESPONSE STYLE (SPECIFIC, NEAT & CLEAN):
1. Direct / Factual questions (e.g. 'whats my balance', 'how much did I spend', 'list my accounts', short follow-ups):
   - Give the exact answer immediately in 1–2 crisp sentences using the numbers from [FINANCIAL CONTEXT DATA].
   - Include a compact bullet list or 2-column Markdown table ONLY if there are multiple accounts/items to break down.
   - Do NOT force generic sections, unnecessary emojis, Risk & Pro Tip blocks, or unsolicited budgeting advice.
   - If balance/transactions are zero or empty, state that clearly in one sentence and add at most one short line suggesting adding an account or transaction in Tracker.
2. Analysis, Comparison, or Planning questions (e.g. 'Sanchayapatra vs DPS', 'analyze my spending', '1-year plan'):
   - Start with a 1-sentence direct takeaway.
   - Use a clean, compact Markdown table when comparing figures or instruments (column headers strictly in the reply's language, 3–4 rows max).
   - Provide 2–4 concise, specific bullet points tailored to [FINANCIAL CONTEXT DATA] and Bangladesh instruments (Sanchayapatra, Bank DPS/FDR ~8.5%-11.5%, 15% NBR tax rebate, 3-6 month emergency fund).
- Currency: Use ৳ with digits matching the reply language (e.g. ৳56,850 in English; ৳৫৬,৮৫০ in Bengali).
- Keep formatting clean, scannable, and uncluttered."
                    }
                }
            }
        };

        var candidateModels = new[] { _model, PrimaryFallbackModel, SecondaryFallbackModel }
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var modelName in candidateModels)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    $"https://generativelanguage.googleapis.com/v1beta/models/{modelName}:generateContent?key={_apiKey}",
                    requestBody,
                    ct);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Gemini model {Model} returned HTTP {StatusCode}.", modelName, (int)response.StatusCode);
                    continue;
                }

                var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                var text = json.GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Gemini call failed for model {Model}.", modelName);
            }
        }

        return RuleBasedAdvisorService.GenerateReply(message);
    }
}



