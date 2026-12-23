using System.Security.Cryptography;
using DoomsdayTraining.Domain.Study;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace DoomsdayTraining.Api;

public static class HistoryApi
{
    private static readonly Dictionary<string, Topic> Topics = Course.Lessons
        .SelectMany(l => l.Questions).ToDictionary(q => q.Id, TrainingHistory.ForQuestion);

    public static void MapHistory(this WebApplication app)
    {
        var directory = Environment.GetEnvironmentVariable("STATE_DIRECTORY")
            ?? Path.Combine(app.Environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(directory);
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, "learning.db"),
            DefaultTimeout = 5
        }.ToString();

        SqliteConnection Open()
        {
            var connection = new SqliteConnection(connectionString);
            connection.Open();
            return connection;
        }

        using (var db = Open())
        using (var command = db.CreateCommand())
        {
            command.CommandText = """
                PRAGMA journal_mode = WAL;
                CREATE TABLE IF NOT EXISTS attempts (
                    profile TEXT NOT NULL, id TEXT NOT NULL, time INTEGER NOT NULL,
                    topic INTEGER NOT NULL, activity INTEGER NOT NULL,
                    correct INTEGER NOT NULL, assisted INTEGER NOT NULL,
                    question TEXT, seconds INTEGER,
                    PRIMARY KEY (profile, id)
                );
                CREATE INDEX IF NOT EXISTS recent_attempts ON attempts(profile, time DESC);
                """;
            command.ExecuteNonQuery();
        }

        var history = app.MapGroup("/api/history");
        history.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            http.Response.Headers.CacheControl = "private, no-store";
            var auth = http.Request.Headers.Authorization.ToString();
            if (!auth.StartsWith("Bearer ", StringComparison.Ordinal) ||
                !Guid.TryParseExact(auth[7..], "N", out var token) || token == Guid.Empty)
                return Results.Unauthorized();

            http.Items["profile"] = Convert.ToHexString(SHA256.HashData(token.ToByteArray()));
            return await next(context);
        });

        history.MapGet("", (HttpContext http) =>
        {
            var profile = (string)http.Items["profile"]!;
            using var db = Open();
            using var command = db.CreateCommand();
            command.CommandText = """
                SELECT id, time, topic, activity, correct, assisted, question, seconds FROM attempts
                WHERE profile = $profile ORDER BY time DESC, rowid DESC LIMIT 200
                """;
            command.Parameters.AddWithValue("$profile", profile);
            using var rows = command.ExecuteReader();
            List<Attempt> attempts = [];
            while (rows.Read())
                attempts.Add(new(rows.GetGuid(0), rows.GetInt64(1), (Topic)rows.GetInt32(2),
                    (Activity)rows.GetInt32(3), rows.GetBoolean(4), rows.GetBoolean(5),
                    rows.IsDBNull(6) ? null : rows.GetString(6), rows.IsDBNull(7) ? null : rows.GetInt32(7)));
            return new HistorySnapshot(profile[..12], attempts.ToArray());
        });

        history.MapPost("", (HttpContext http, Attempt[] attempts) =>
        {
            if (attempts.Length is < 1 or > 50 || attempts.Any(a => !Valid(a)))
                return Results.BadRequest();

            using var db = Open();
            using var transaction = db.BeginTransaction();
            using var command = db.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO attempts (profile, id, time, topic, activity, correct, assisted, question, seconds)
                VALUES ($profile, $id, $time, $topic, $activity, $correct, $assisted, $question, $seconds)
                ON CONFLICT(profile, id) DO NOTHING
                """;
            command.Parameters.AddWithValue("$profile", http.Items["profile"]);
            var id = command.Parameters.Add("$id", SqliteType.Text);
            var time = command.Parameters.Add("$time", SqliteType.Integer);
            var topic = command.Parameters.Add("$topic", SqliteType.Integer);
            var activity = command.Parameters.Add("$activity", SqliteType.Integer);
            var correct = command.Parameters.Add("$correct", SqliteType.Integer);
            var assisted = command.Parameters.Add("$assisted", SqliteType.Integer);
            var question = command.Parameters.Add("$question", SqliteType.Text);
            var seconds = command.Parameters.Add("$seconds", SqliteType.Integer);
            foreach (var a in attempts)
            {
                id.Value = a.Id;
                time.Value = a.Time;
                topic.Value = (int)a.Topic;
                activity.Value = (int)a.Activity;
                correct.Value = a.Correct;
                assisted.Value = a.Assisted;
                question.Value = (object?)a.QuestionId ?? DBNull.Value;
                seconds.Value = (object?)a.Seconds ?? DBNull.Value;
                command.ExecuteNonQuery();
            }
            transaction.Commit();
            return Results.NoContent();
        }).WithMetadata(new RequestSizeLimitAttribute(32_768)).RequireRateLimiting("history-writes");

        history.MapDelete("", (HttpContext http) =>
        {
            using var db = Open();
            using var command = db.CreateCommand();
            command.CommandText = "DELETE FROM attempts WHERE profile = $profile";
            command.Parameters.AddWithValue("$profile", http.Items["profile"]);
            command.ExecuteNonQuery();
            return Results.NoContent();
        });
    }

    private static bool Valid(Attempt? a) =>
        a != null && a.Id != Guid.Empty && Enum.IsDefined(a.Topic) && Enum.IsDefined(a.Activity)
        && a.Seconds is not (< 0 or > 3600) && a.Time is >= 946684800000 and <= 4102444800000
        && (a.QuestionId is null || Topics.TryGetValue(a.QuestionId, out var topic) && topic == a.Topic);
}
