using System.Globalization;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using StackExchange.Redis;

const string QueueName = "rank-calculation-queue";

Console.WriteLine("RankCalculator started.");

IConnectionMultiplexer redis = await ConnectionMultiplexer.ConnectAsync("localhost:6379");
IDatabase database = redis.GetDatabase();

var factory = new ConnectionFactory
{
    HostName = "localhost"
};

await using IConnection connection = await factory.CreateConnectionAsync();
await using IChannel channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueName,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null
);

var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (_, eventArgs) =>
{
    try
    {
        byte[] body = eventArgs.Body.ToArray();
        string json = Encoding.UTF8.GetString(body);

        // RankCalculator получает из RabbitMQ задачу, которую отправил Valuator.
        RankCalculationMessage? message = JsonSerializer.Deserialize<RankCalculationMessage>(json);

        if (message is null)
        {
            Console.WriteLine("Invalid message received.");
            await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
            return;
        }

        Console.WriteLine($"Received task: {message.Id}");

        // Здесь теперь находится вычисление rank, которое раньше было в Valuator.
        double rank = CalculateRank(message.Text);

        string rankKey = "RANK-" + message.Id;

        // Результат rank сохраняется в Redis по тому же id, который был создан в Valuator.
        await database.StringSetAsync(rankKey, rank.ToString(CultureInfo.InvariantCulture));

        Console.WriteLine($"Rank calculated for {message.Id}: {rank}");

        // Подтверждаем RabbitMQ, что сообщение успешно обработано.
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
    }
    catch (Exception exception)
    {
        Console.WriteLine(exception);

        await channel.BasicNackAsync(
            deliveryTag: eventArgs.DeliveryTag,
            multiple: false,
            requeue: true
        );
    }
};

await channel.BasicConsumeAsync(
    queue: QueueName,
    autoAck: false,
    consumer: consumer
);

Console.WriteLine("Waiting for messages. Press Enter to exit.");
Console.ReadLine();

static double CalculateRank(string text)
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

static bool IsRussianOrEnglishLetter(char symbol)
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

public sealed class RankCalculationMessage
{
    public string Id { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}