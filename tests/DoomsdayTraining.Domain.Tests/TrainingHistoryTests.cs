using DoomsdayTraining.Domain.Study;

namespace DoomsdayTraining.Domain.Tests;

public class TrainingHistoryTests
{
    private static Attempt Answer(long time, Topic topic, bool correct, bool assisted = false, string? id = null) =>
        new(Guid.NewGuid(), time, topic, Activity.Lesson, correct, assisted, id);

    [Fact]
    public void RepeatedMissesAndHintsRecommendTheRightLessonAndPrioritizeSpecificQuestions()
    {
        var missed = Course.Lessons[(int)Topic.OddMonths].Questions[3];
        Attempt[] history =
        [
            Answer(4, Topic.Century, false),
            Answer(1, Topic.OddMonths, true, true),
            Answer(3, Topic.OddMonths, false, id: missed.Id),
            Answer(2, Topic.OddMonths, true)
        ];
        Assert.Equal(Topic.OddMonths, TrainingHistory.Recommend(history));
        Assert.Equal(missed, TrainingHistory.Focus(Topic.OddMonths, history)[0]);
    }

    [Fact]
    public void RecommendationClearsAfterTwoIndependentAnswers()
    {
        var history = new List<Attempt> { Answer(1, Topic.Year, false) };
        Assert.Null(TrainingHistory.Recommend(history));
        history.Add(Answer(2, Topic.Year, false));
        Assert.Equal(Topic.Year, TrainingHistory.Recommend(history));
        history.Add(Answer(3, Topic.Year, true));
        history.Add(Answer(4, Topic.Year, true));
        Assert.Null(TrainingHistory.Recommend(history));
    }

    [Fact]
    public void Recommend_ShouldPreferTheWeakStep_WhenWholeDatesAlsoFail()
    {
        Attempt[] history =
        [
            Answer(1, Topic.FullDate, false), Answer(2, Topic.Year, false),
            Answer(3, Topic.FullDate, false), Answer(4, Topic.Year, false),
            Answer(5, Topic.FullDate, false)
        ];

        TrainingHistory.Recommend(history).Should().Be(Topic.Year);
    }

    [Fact]
    public void MedianSeconds_ShouldIgnoreWrongAssistedAndUntimedAnswers_WhenHistoryIsMixed()
    {
        Attempt[] history =
        [
            Answer(1, Topic.Year, true) with { Seconds = 10 },
            Answer(2, Topic.Year, true) with { Seconds = 20 },
            Answer(3, Topic.Year, false) with { Seconds = 1 },
            Answer(4, Topic.Year, true, assisted: true) with { Seconds = 2 },
            Answer(5, Topic.Year, true)
        ];

        TrainingHistory.MedianSeconds(history).Should().Be(15);
        TrainingHistory.MedianSeconds(history[..1]).Should().Be(10);
        TrainingHistory.MedianSeconds(history[2..]).Should().BeNull();
    }

    [Fact]
    public void EveryCourseQuestionMapsToItsLesson()
    {
        Assert.Equal(Course.Lessons.Length, Enum.GetValues<Topic>().Length);
        foreach (var lesson in Course.Lessons)
        foreach (var q in lesson.Questions)
        {
            var topic = TrainingHistory.ForQuestion(q);
            Assert.Equal(lesson, Course.For(topic));
            Assert.Equal(topic, TrainingHistory.ForQuestion(q.Fresh()));
            if (q.Id.StartsWith("month-"))
                Assert.Equal(topic, TrainingHistory.ForMonth(int.Parse(q.Id.Split('-')[1])));
        }
    }
}
