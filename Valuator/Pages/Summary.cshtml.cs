using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StackExchange.Redis;

namespace Valuator.Pages;

public class SummaryModel : PageModel
{
    private readonly ILogger<SummaryModel> _logger;
    private readonly IDatabase _database;

    public SummaryModel(ILogger<SummaryModel> logger, IConnectionMultiplexer redis)
    {
        _logger = logger;
        _database = redis.GetDatabase();
    }

    public double? Rank { get; set; }
    public double Similarity { get; set; }

    public void OnGet(string id)
    {
        _logger.LogDebug(id);

        string rankKey = "RANK-" + id;
        string similarityKey = "SIMILARITY-" + id;

        RedisValue rankValue = _database.StringGet(rankKey);
        RedisValue similarityValue = _database.StringGet(similarityKey);

        // Rank может быть null, если RankCalculator ещё не успел обработать задачу.
        Rank = ConvertRedisValueToNullableDouble(rankValue);

        // Similarity считается сразу в Valuator, поэтому для него оставляем обычный double.
        Similarity = ConvertRedisValueToDouble(similarityValue);
    }

    private static double? ConvertRedisValueToNullableDouble(RedisValue value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        bool success = double.TryParse(
            value.ToString(),
            CultureInfo.InvariantCulture,
            out double result
        );

        return success ? result : null;
    }

    private static double ConvertRedisValueToDouble(RedisValue value)
    {
        if (!value.HasValue)
        {
            return 0;
        }

        bool success = double.TryParse(
            value.ToString(),
            CultureInfo.InvariantCulture,
            out double result
        );

        return success ? result : 0;
    }
}