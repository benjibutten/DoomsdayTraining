namespace DoomsdayTraining.Domain.Study;

public record Review(int Level, DateOnly Due);

public sealed class StudyProgress
{
    private static readonly int[] Intervals = [1, 3, 7, 14, 30];

    public Dictionary<string, Review> Reviews { get; set; } = [];
    public Topic? CurrentTopic { get; set; }

    public bool Learned(Question question) => Reviews.GetValueOrDefault(question.Id) is { Level: > 0 };

    public int NextLesson()
    {
        var current = Array.FindIndex(Course.Lessons, lesson => lesson.Topic == CurrentTopic);
        if (current >= 0) return current;

        var firstUnfinished = Array.FindIndex(Course.Lessons, lesson => !lesson.Questions.All(Learned));
        return firstUnfinished < 0 ? Course.Lessons.Length - 1 : firstUnfinished;
    }

    public Question[] ForLesson(int index)
    {
        var questions = Course.Lessons[index].Questions;
        // Put previously missed questions after new material to give the learner a break.
        var remaining = questions.Where(q => !Learned(q)).OrderBy(q => Reviews.ContainsKey(q.Id)).ToArray();
        return remaining.Length == 0 ? questions : remaining;
    }

    /// <summary>
    /// Returns the question as written the first time the learner meets it, and with new numbers after that.
    /// </summary>
    public Question Present(Question question) => Reviews.ContainsKey(question.Id) ? question.Fresh() : question;

    public Question[] Due(DateOnly today) => Course.Lessons
        .SelectMany(lesson => lesson.Questions)
        .Where(q => Reviews.TryGetValue(q.Id, out var review) && review.Due <= today)
        .OrderBy(q => Reviews[q.Id].Due)
        .ToArray();

    public void Record(Question question, bool independent, DateOnly today)
    {
        if (!independent)
        {
            Reviews[question.Id] = new(0, today);
            return;
        }

        var previous = Reviews.GetValueOrDefault(question.Id);
        // Repeating a learned item early should not push back its next review.
        if (previous is { Level: > 0 } && previous.Due > today) return;

        int interval = Math.Clamp(previous?.Level ?? 0, 0, Intervals.Length - 1);
        Reviews[question.Id] = new(interval + 1, today.AddDays(Intervals[interval]));
    }
}
