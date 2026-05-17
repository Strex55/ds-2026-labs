using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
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

    public double Rank { get; set; }
    public double Similarity { get; set; }

    public void OnGet(string id)
    {
        _logger.LogDebug(id);

        // TODO: (pa1) проинициализировать свойства Rank и Similarity значениями из БД (Redis)
        string rankKey = "RANK-" + id;
        string similarityKey = "SIMILARITY-" + id;

        RedisValue rankValue = _database.StringGet(rankKey);
        RedisValue similarityValue = _database.StringGet(similarityKey);

        Rank = ConvertRedisValueToDouble(rankValue);
        Similarity = ConvertRedisValueToDouble(similarityValue);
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
