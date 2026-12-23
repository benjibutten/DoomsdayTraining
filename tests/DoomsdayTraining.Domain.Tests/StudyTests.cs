using DoomsdayTraining.Domain.Models;
using DoomsdayTraining.Domain.Services;
using DoomsdayTraining.Domain.Study;

namespace DoomsdayTraining.Domain.Tests;

public class StudyTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);
    private static readonly Question First = Course.Lessons[0].Questions[0];

    [Fact]
    public void LessonsHaveUniqueKeysAndOneCorrectOptionPerQuestion()
    {
        var questions = Course.Lessons.SelectMany(l => l.Questions).ToList();
        Assert.Equal(questions.Count, questions.Select(q => q.Id).Distinct().Count());
        foreach (var q in questions)
        {
            Assert.Contains(q.Answer, q.Options);
            Assert.Equal(q.Options.Length, q.Options.Distinct().Count());
            Assert.NotEmpty(q.Hint);
            Assert.NotEmpty(q.Explanation);
            if (q.Date is DateOnly date)
                Assert.Equal((int)date.DayOfWeek, q.Answer);
        }
    }

    [Fact]
    public void MonthLessonsCoverEveryMonthAndTheTwoLeapExceptionsWithoutAmbiguousOptions()
    {
        var months = Course.Lessons.SelectMany(l => l.Questions).Where(q => q.Id.StartsWith("month-")).ToDictionary(q => q.Id);
        for (var month = 1; month <= 12; month++)
        {
            foreach (var leap in new[] { false, true })
            {
                var q = months[$"month-{month}-{leap && month < 3}"];
                var valid = MonthDoomsdayProvider.GetValidDoomsdayDatesForMonth(month, leap);
                Assert.Equal(q.Answer, Assert.Single(q.Options.Intersect(valid)));
            }
        }
    }

    [Fact]
    public void AidedOrMissedAnswersStayInTheLessonAndAreDueNow()
    {
        var progress = new StudyProgress();
        progress.Record(First, false, Today);
        Assert.False(progress.Learned(First));
        Assert.Equal(First, Assert.Single(progress.Due(Today)));
        Assert.Equal(First, progress.ForLesson(0).Last());
        progress.Record(First, true, Today);
        Assert.DoesNotContain(First, progress.ForLesson(0));
        Assert.Empty(progress.Due(Today));
        Assert.Equal(First, Assert.Single(progress.Due(Today.AddDays(1))));
    }

    [Fact]
    public void EarlyPracticeDoesNotDelayReviewAndMistakesResetTheInterval()
    {
        var progress = new StudyProgress();
        var day = Today;
        foreach (var interval in new[] { 1, 3, 7, 14, 30, 30 })
        {
            progress.Record(First, true, day);
            progress.Record(First, true, day);
            day = day.AddDays(interval);
            Assert.Empty(progress.Due(day.AddDays(-1)));
            Assert.Equal(First, Assert.Single(progress.Due(day)));
        }
        progress.Record(First, false, day);
        Assert.False(progress.Learned(First));
        progress.Record(First, true, day);
        Assert.Equal(First, Assert.Single(progress.Due(day.AddDays(1))));
    }

    [Fact]
    public void MoveToFirstUnfinishedLessonUnlessLearnerChoseAnother()
    {
        var progress = new StudyProgress();
        foreach (var question in Course.Lessons[0].Questions) progress.Record(question, true, Today);
        Assert.Equal(1, progress.NextLesson());
        progress.CurrentTopic = Topic.Parts;
        Assert.Equal(Topic.Parts, Course.Lessons[progress.NextLesson()].Topic);
        progress.CurrentTopic = (Topic)(-2);
        Assert.Equal(1, progress.NextLesson());
    }

    [Theory]
    [InlineData(7, "11/7")]
    [InlineData(11, "7/11")]
    [InlineData(5, "9/5")]
    [InlineData(9, "5/9")]
    public void ExplanationsUseDayBeforeMonth(int month, string reference)
    {
        var result = DoomsdayAlgorithm.Calculate(new DateOnly(2024, month, 1));
        Assert.StartsWith(reference, result.Steps[3].Calculation);
        Assert.Contains(reference, MonthDoomsdayProvider.GetInfoForMonth(month).Mnemonic);
    }

    [Theory]
    [InlineData(2024, 12, 4, "1 steg bakåt")]
    [InlineData(2023, 10, 19, "2 steg framåt")]
    [InlineData(2026, 8, 15, "Veckodagen blir densamma")]
    public void CountExplanationDropsFullWeeksAndPreservesDirection(int year, int month, int day, string expected)
    {
        var result = DoomsdayAlgorithm.Calculate(new DateOnly(year, month, day));
        Assert.Contains(expected, Course.CountExplanation(result));
    }

    [Theory]
    [InlineData(2027, 6, 30, "Hoppa 21 dagar framåt till 27 juni", "Gå 3 steg framåt")]
    [InlineData(2027, 6, 1, "Hoppa 7 dagar bakåt till 30 maj", "Gå 2 steg framåt")]
    [InlineData(2027, 12, 31, "Hoppa 21 dagar framåt till 2 januari", "Gå 2 steg bakåt")]
    public void CountExplanation_ShouldStartFromClosestMatchingWeekday_WhenDateIsFarFromKnownDate(
        int year, int month, int day, string jump, string steps)
    {
        var date = new DateOnly(year, month, day);

        var explanation = Course.CountExplanation(DoomsdayAlgorithm.Calculate(date));

        explanation.Should().Contain(jump).And.Contain(steps);
        explanation.Should().EndWith($"{((Weekday)date.DayOfWeek).ToString().ToLowerInvariant()}.");
    }

    [Fact]
    public void Fresh_ShouldKeepIdAndStayAnswerable_WhenNumbersChange()
    {
        foreach (var original in Course.Lessons.SelectMany(l => l.Questions))
        {
            var question = original;
            for (var i = 0; i < 300; i++)
            {
                question = question.Fresh();
                question.Id.Should().Be(original.Id);
                question.Options.Should().Contain(question.Answer).And.OnlyHaveUniqueItems();
                if (question.Date is DateOnly date)
                    question.Answer.Should().Be((int)date.DayOfWeek, "{0} should match the calendar", date);
            }
        }
    }

    [Theory]
    [InlineData(Topic.Counting)]
    [InlineData(Topic.Parts)]
    [InlineData(Topic.Year)]
    [InlineData(Topic.FullDate)]
    public void Fresh_ShouldChangeTheNumbers_WhenQuestionIsACalculation(Topic topic)
    {
        foreach (var question in Course.For(topic).Questions)
            Enumerable.Range(0, 50).Select(_ => question.Fresh().Context + question.Fresh().Prompt)
                .Distinct().Should().HaveCountGreaterThan(5);
    }

    [Theory]
    [InlineData(Topic.EvenMonths)]
    [InlineData(Topic.OddMonths)]
    [InlineData(Topic.Winter)]
    public void Fresh_ShouldReturnSameQuestion_WhenAnswerIsAFact(Topic topic)
    {
        foreach (var question in Course.For(topic).Questions)
            question.Fresh().Should().BeSameAs(question);
    }

    [Fact]
    public void Fresh_ShouldKeepTheSameAnchor_WhenQuestionIsAboutACentury()
    {
        foreach (var question in Course.For(Topic.Century).Questions)
            Enumerable.Range(0, 50).Select(_ => question.Fresh().Answer).Should().AllBeEquivalentTo(question.Answer);
    }

    [Fact]
    public void ThisYearLesson_ShouldOnlyAskAboutTheCurrentYear_WhenNumbersChange()
    {
        var dates = Course.For(Topic.ThisYear).Questions.Where(q => q.Date is not null)
            .SelectMany(q => Enumerable.Range(0, 50).Select(_ => q.Fresh().Date!.Value));

        dates.Should().OnlyContain(date => date.Year == DateTime.Today.Year);
    }

    [Fact]
    public void Present_ShouldUseNewNumbers_WhenQuestionHasBeenAnsweredBefore()
    {
        var _sut = new StudyProgress();
        _sut.Present(First).Should().BeSameAs(First);

        _sut.Record(First, false, Today);

        _sut.Present(First).Should().NotBeSameAs(First);
        _sut.Present(First).Id.Should().Be(First.Id);
    }
}
