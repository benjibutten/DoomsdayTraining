using System.Text.Json.Serialization;

namespace DoomsdayTraining.Domain.Study;

// Persisted values, in lesson order. Keep the numbers stable across versions.
public enum Topic { Counting, EvenMonths, OddMonths, Winter, Century, Parts, Year, FullDate }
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
        (Topic)Array.FindIndex(Course.Lessons, lesson => lesson.Questions.Contains(question));

    // The latest five attempts per topic matter here. A single miss is
    // already handled by normal review, repeated difficulty merits a lesson.
    public static Topic? Recommend(IEnumerable<Attempt> history) => history
        .OrderByDescending(a => a.Time)
        .GroupBy(a => a.Topic)
        .Select(group => group.Take(5).ToArray())
        .Where(recent => recent.Count(a => !a.Independent) >= 2 && !recent.Take(2).All(a => a.Independent))
        .OrderByDescending(recent => recent.Count(a => !a.Independent))
        .ThenByDescending(recent => recent[0].Time)
        .Select(recent => (Topic?)recent[0].Topic)
        .FirstOrDefault();

    public static Question[] Focus(Topic topic, IEnumerable<Attempt> history)
    {
        var missed = history.Where(a => a.Topic == topic).OrderByDescending(a => a.Time)
            .Take(5).Where(a => !a.Independent).Select(a => a.QuestionId).ToHashSet();
        return Course.Lessons[(int)topic].Questions.OrderByDescending(q => missed.Contains(q.Id)).ToArray();
    }
}
