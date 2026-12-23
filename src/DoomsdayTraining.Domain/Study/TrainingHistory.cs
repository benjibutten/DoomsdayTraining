using System.Text.Json.Serialization;

namespace DoomsdayTraining.Domain.Study;

// Persisted values. Keep the numbers stable across versions and add new topics last.
// The lesson order is defined by Course.Lessons.
public enum Topic { Counting, EvenMonths, OddMonths, Winter, Century, Parts, Year, FullDate, ThisYear }
public enum Activity { Lesson, Review, Flashcards, Steps, Guided, Months, Timed, SpeedRun }

public record Attempt(Guid Id, long Time, Topic Topic, Activity Activity, bool Correct,
    bool Assisted, string? QuestionId = null, int? Seconds = null)
{
    [JsonIgnore]
    public bool Independent => Correct && !Assisted;
}

public record HistorySnapshot(string Code, Attempt[] Recent);

public static class TrainingHistory
{
    public static Topic ForMonth(int month) => month <= 3 ? Topic.Winter :
        month % 2 == 0 ? Topic.EvenMonths : Topic.OddMonths;

    public static Topic ForQuestion(Question question) =>
        Course.Lessons.Single(lesson => lesson.Questions.Any(q => q.Id == question.Id)).Topic;

    // The latest five attempts per topic matter here. A single miss is
    // already handled by normal review, repeated difficulty merits a lesson.
    public static Topic? Recommend(IEnumerable<Attempt> history) => history
        .OrderByDescending(a => a.Time)
        .GroupBy(a => a.Topic)
        .Select(group => group.Take(5).ToArray())
        .Where(recent => recent.Count(a => !a.Independent) >= 2 && !recent.Take(2).All(a => a.Independent))
        // Whole dates combine the other topics. A weak step is the more useful thing to practise.
        .OrderBy(recent => recent[0].Topic is Topic.FullDate or Topic.ThisYear)
        .ThenByDescending(recent => recent.Count(a => !a.Independent))
        .ThenByDescending(recent => recent[0].Time)
        .Select(recent => (Topic?)recent[0].Topic)
        .FirstOrDefault();

    public static Question[] Focus(Topic topic, IEnumerable<Attempt> history)
    {
        var missed = history.Where(a => a.Topic == topic).OrderByDescending(a => a.Time)
            .Take(5).Where(a => !a.Independent).Select(a => a.QuestionId).ToHashSet();
        return Course.For(topic).Questions.OrderByDescending(q => missed.Contains(q.Id)).ToArray();
    }

    /// <summary>
    /// Returns the median time of the timed answers that were correct without help, or null if there are none.
    /// </summary>
    public static double? MedianSeconds(IEnumerable<Attempt> attempts)
    {
        var seconds = attempts.Where(a => a.Independent && a.Seconds is not null)
            .Select(a => a.Seconds!.Value).Order().ToArray();
        if (seconds.Length == 0) return null;
        return (seconds[(seconds.Length - 1) / 2] + seconds[seconds.Length / 2]) / 2.0;
    }
}
