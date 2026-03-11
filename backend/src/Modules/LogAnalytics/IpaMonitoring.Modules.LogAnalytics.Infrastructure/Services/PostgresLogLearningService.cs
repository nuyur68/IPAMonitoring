using System.Text.Json;
using System.Text.RegularExpressions;
using Dapper;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Npgsql;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;

public sealed class PostgresLogLearningService(
    NpgsqlDataSource ipamDataSource,
    IDistributedCache distributedCache) : ILogLearningService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly Regex IpRegex = new(@"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b", RegexOptions.Compiled);
    private static readonly Regex NumberRegex = new(@"\b\d+\b", RegexOptions.Compiled);
    private static readonly Regex HexRegex = new(@"\b[0-9a-fA-F]{8,}\b", RegexOptions.Compiled);

    public async Task<LogLearnedPatternDto?> TryMatchAsync(
        string message,
        string vendor,
        string parser,
        CancellationToken cancellationToken = default)
    {
        var templateKey = BuildTemplateKey(message);
        var cacheKey = $"logs:learned:{vendor}:{parser}:{templateKey}";
        var cached = await distributedCache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cached))
        {
            return JsonSerializer.Deserialize<LogLearnedPatternDto>(cached, JsonOptions);
        }

        await using var connection = await ipamDataSource.OpenConnectionAsync(cancellationToken);
        await EnsureLearningObjectsAsync(connection, cancellationToken);

        var row = await connection.QueryFirstOrDefaultAsync<LogLearnedPatternDto>(new CommandDefinition(
            """
            SELECT
                template_key AS "TemplateKey",
                category AS "Category",
                summary AS "Summary",
                confidence AS "Confidence",
                hit_count AS "HitCount"
            FROM logs.learned_patterns
            WHERE template_key = @TemplateKey
              AND lower(vendor) = lower(@Vendor)
              AND lower(parser) = lower(@Parser)
            LIMIT 1;
            """,
            new
            {
                TemplateKey = templateKey,
                Vendor = vendor,
                Parser = parser
            },
            cancellationToken: cancellationToken));

        if (row is not null)
        {
            await distributedCache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(row, JsonOptions),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
                },
                cancellationToken);
        }

        return row;
    }

    public async Task SaveFeedbackAsync(LogFeedbackDto feedback, CancellationToken cancellationToken = default)
    {
        var normalizedMessage = feedback.Message?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedMessage))
        {
            throw new InvalidOperationException("Для обучения нужно передать исходное сообщение лога.");
        }

        if (string.IsNullOrWhiteSpace(feedback.CorrectedCategory))
        {
            throw new InvalidOperationException("Для обучения нужно указать исправленную категорию.");
        }

        var templateKey = BuildTemplateKey(normalizedMessage);
        var normalizedVendor = string.IsNullOrWhiteSpace(feedback.Vendor) ? "Generic" : feedback.Vendor.Trim();
        var normalizedParser = string.IsNullOrWhiteSpace(feedback.Parser) ? "generic-line" : feedback.Parser.Trim();
        var summary = string.IsNullOrWhiteSpace(feedback.CorrectedSummary)
            ? $"Обученный шаблон: {feedback.CorrectedCategory}"
            : feedback.CorrectedSummary.Trim();
        var userLogin = string.IsNullOrWhiteSpace(feedback.UserLogin) ? "system" : feedback.UserLogin.Trim();
        var userFullName = string.IsNullOrWhiteSpace(feedback.UserFullName) ? "System" : feedback.UserFullName.Trim();

        await using var connection = await ipamDataSource.OpenConnectionAsync(cancellationToken);
        await EnsureLearningObjectsAsync(connection, cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO logs.ai_feedback (
                id,
                created_at,
                event_id,
                message,
                template_key,
                vendor,
                parser,
                corrected_category,
                corrected_summary,
                corrected_device_id,
                corrected_device_name,
                user_login,
                user_full_name
            )
            VALUES (
                @Id,
                NOW(),
                @EventId,
                @Message,
                @TemplateKey,
                @Vendor,
                @Parser,
                @CorrectedCategory,
                @CorrectedSummary,
                @CorrectedDeviceId,
                @CorrectedDeviceName,
                @UserLogin,
                @UserFullName
            );
            """,
            new
            {
                Id = Guid.NewGuid(),
                feedback.EventId,
                Message = normalizedMessage,
                TemplateKey = templateKey,
                Vendor = normalizedVendor,
                Parser = normalizedParser,
                CorrectedCategory = feedback.CorrectedCategory.Trim(),
                CorrectedSummary = summary,
                feedback.CorrectedDeviceId,
                feedback.CorrectedDeviceName,
                UserLogin = userLogin,
                UserFullName = userFullName
            },
            transaction,
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO logs.learned_patterns (
                template_key,
                vendor,
                parser,
                category,
                summary,
                confidence,
                hit_count,
                updated_at,
                sample_message
            )
            VALUES (
                @TemplateKey,
                @Vendor,
                @Parser,
                @Category,
                @Summary,
                @Confidence,
                1,
                NOW(),
                @SampleMessage
            )
            ON CONFLICT (template_key, vendor, parser)
            DO UPDATE SET
                category = EXCLUDED.category,
                summary = EXCLUDED.summary,
                confidence = LEAST(1.0, logs.learned_patterns.confidence + 0.02),
                hit_count = logs.learned_patterns.hit_count + 1,
                updated_at = NOW(),
                sample_message = EXCLUDED.sample_message;
            """,
            new
            {
                TemplateKey = templateKey,
                Vendor = normalizedVendor,
                Parser = normalizedParser,
                Category = feedback.CorrectedCategory.Trim(),
                Summary = summary,
                Confidence = 0.88,
                SampleMessage = normalizedMessage
            },
            transaction,
            cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);

        await distributedCache.RemoveAsync($"logs:learned:{normalizedVendor}:{normalizedParser}:{templateKey}", cancellationToken);
    }

    private static string BuildTemplateKey(string message)
    {
        var normalized = message.Trim().ToLowerInvariant();
        normalized = IpRegex.Replace(normalized, "{ip}");
        normalized = HexRegex.Replace(normalized, "{hex}");
        normalized = NumberRegex.Replace(normalized, "{num}");
        normalized = Regex.Replace(normalized, @"\s+", " ");
        return normalized;
    }

    private static Task EnsureLearningObjectsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        return connection.ExecuteAsync(new CommandDefinition(
            """
            CREATE SCHEMA IF NOT EXISTS logs;

            CREATE TABLE IF NOT EXISTS logs.ai_feedback (
                id UUID PRIMARY KEY,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                event_id UUID NULL,
                message TEXT NOT NULL,
                template_key TEXT NOT NULL,
                vendor TEXT NOT NULL,
                parser TEXT NOT NULL,
                corrected_category TEXT NOT NULL,
                corrected_summary TEXT NOT NULL,
                corrected_device_id TEXT NULL,
                corrected_device_name TEXT NULL,
                user_login TEXT NOT NULL,
                user_full_name TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS logs.learned_patterns (
                template_key TEXT NOT NULL,
                vendor TEXT NOT NULL,
                parser TEXT NOT NULL,
                category TEXT NOT NULL,
                summary TEXT NOT NULL,
                confidence DOUBLE PRECISION NOT NULL,
                hit_count INTEGER NOT NULL DEFAULT 1,
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                sample_message TEXT NOT NULL,
                PRIMARY KEY (template_key, vendor, parser)
            );

            CREATE INDEX IF NOT EXISTS idx_ai_feedback_created_at ON logs.ai_feedback(created_at DESC);
            CREATE INDEX IF NOT EXISTS idx_learned_patterns_updated_at ON logs.learned_patterns(updated_at DESC);
            """,
            cancellationToken: cancellationToken));
    }
}
