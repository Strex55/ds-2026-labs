using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RabbitMQ.Client;
using StackExchange.Redis;

namespace Valuator.Pages;

public class IndexModel : PageModel
{
    private const string QueueName = "rank-calculation-queue";

    private readonly ILogger<IndexModel> _logger;
    private readonly IDatabase _database;

    public IndexModel(ILogger<IndexModel> logger, IConnectionMultiplexer redis)
    {
        _logger = logger;
        _database = redis.GetDatabase();
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPost(string text)
    {
        _logger.LogDebug(text);

        string id = Guid.NewGuid().ToString();

        string textKey = "TEXT-" + id;

        // Valuator сохраняет исходный text в Redis, чтобы его можно было найти по id.
        _database.StringSet(textKey, text);

        string similarityKey = "SIMILARITY-" + id;

        // Similarity считается в Valuator, как и раньше в PA1/PA2.
        double similarity = CalculateSimilarity(text);
        _database.StringSet(similarityKey, similarity.ToString(CultureInfo.InvariantCulture));

        // Rank больше не считается в Valuator: задача отправляется в RabbitMQ.
        await SendRankCalculationTask(id, text);

        return Redirect($"summary?id={id}");
    }

    private static async Task SendRankCalculationTask(string id, string text)
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost"
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        var message = new RankCalculationMessage
        {
            Id = id,
            Text = text
        };

        string json = JsonSerializer.Serialize(message);
        byte[] body = Encoding.UTF8.GetBytes(json);

        // В очередь RabbitMQ отправляются id и text для отдельного RankCalculator.
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            body: body
        );
    }

    private double CalculateSimilarity(string text)
    {
        string textHash = GetSha256Hash(text);
        string seenTextKey = "SEEN-TEXT-" + textHash;

        bool textAlreadyExists = _database.KeyExists(seenTextKey);

        _database.StringSet(seenTextKey, "1");

        return textAlreadyExists ? 1 : 0;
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

    private sealed class RankCalculationMessage
    {
        public string Id { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }
}