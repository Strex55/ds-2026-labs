using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StackExchange.Redis;

namespace Valuator.Pages;

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;
    private readonly IDatabase _database;

    public IndexModel(ILogger<IndexModel> logger, IConnectionMultiplexer redis)
    {
        _logger = logger;
        _database = redis.GetDatabase();
    }

    public void OnGet() { }

    public IActionResult OnPost(string text)
    {
        _logger.LogDebug(text);

        string id = Guid.NewGuid().ToString();

        string textKey = "TEXT-" + id;
        // TODO: (pa1) сохранить в БД (Redis) text по ключу textKey
        _database.StringSet(textKey, text);

        string rankKey = "RANK-" + id;
        // TODO: (pa1) посчитать rank и сохранить в БД (Redis) по ключу rankKey
        double rank = CalculateRank(text);
        _database.StringSet(rankKey, rank.ToString(CultureInfo.InvariantCulture));

        string similarityKey = "SIMILARITY-" + id;
        // TODO: (pa1) посчитать similarity и сохранить в БД (Redis) по ключу similarityKey
        double similarity = CalculateSimilarity(text);
        _database.StringSet(similarityKey, similarity.ToString(CultureInfo.InvariantCulture));

        return Redirect($"summary?id={id}");
    }

    //новые методы
    private static double CalculateRank(string text)
    {
        if (text.Length == 0)
        {
            return 0;
        }

        int nonAlphabeticCount = 0;

        foreach (char symbol in text)
        {
            if (!IsRussianOrEnglishLetter(symbol))
            {
                nonAlphabeticCount++;
            }
        }

        return (double)nonAlphabeticCount / text.Length;
    }

    private double CalculateSimilarity(string text)
    {
        string textHash = GetSha256Hash(text);
        string seenTextKey = "SEEN-TEXT-" + textHash;

        bool textAlreadyExists = _database.KeyExists(seenTextKey);

        _database.StringSet(seenTextKey, "1");

        return textAlreadyExists ? 1 : 0;
    }

    private static bool IsRussianOrEnglishLetter(char symbol)
    {
        return symbol
            is >= 'a'
                and <= 'z'
                or >= 'A'
                and <= 'Z'
                or >= 'а'
                and <= 'я'
                or >= 'А'
                and <= 'Я'
                or 'ё'
                or 'Ё';
    }

    private static string GetSha256Hash(string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        byte[] hashBytes = SHA256.HashData(bytes);

        StringBuilder builder = new();

        foreach (byte hashByte in hashBytes)
        {
            builder.Append(hashByte.ToString("x2"));
        }

        return builder.ToString();
    }
}
