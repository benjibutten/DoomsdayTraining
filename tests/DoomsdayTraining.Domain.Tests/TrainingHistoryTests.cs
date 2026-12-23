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
    public void EveryCourseQuestionMapsToItsLesson()
    {
        Assert.Equal(Course.Lessons.Length, Enum.GetValues<Topic>().Length);
        foreach (var lesson in Course.Lessons)
        foreach (var q in lesson.Questions)
        {
            var topic = TrainingHistory.ForQuestion(q);
            Assert.Equal(lesson, Course.Lessons[(int)topic]);
            if (q.Id.StartsWith("month-"))
                Assert.Equal(topic, TrainingHistory.ForMonth(int.Parse(q.Id.Split('-')[1])));
        }
    }
}
