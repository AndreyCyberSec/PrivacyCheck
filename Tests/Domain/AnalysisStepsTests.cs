using PrivacyCheck.Domain.Entities;
using PrivacyCheck.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Tests.Domain
{
    public class AnalysisStepsTests
    {
        private readonly Guid _analysisAttemptId = Guid.NewGuid();

        private AnalysisStep CreateStep()
        {
            return AnalysisStep.Create(
                _analysisAttemptId,
                "Análise de políticas",
                "Identificação e avaliação das políticas de privacidade.",
                1);
        }

        [Fact]
        public void Create_ShouldCreateStepSuccessfully()
        {
            // Act
            var step = CreateStep();

            // Assert
            Assert.NotEqual(Guid.Empty, step.IdAnalysisStep);
            Assert.Equal(_analysisAttemptId, step.AnalysisAttemptId);
            Assert.Equal("Análise de políticas", step.Name);
            Assert.Equal(
                "Identificação e avaliação das políticas de privacidade.",
                step.Description);
            Assert.Equal(1, step.Order);
            Assert.Equal(AnalysisStepStatus.Pending, step.Status);
            Assert.Null(step.StartedAt);
            Assert.Null(step.CompletedAt);
            Assert.Null(step.FailureReason);
        }

        [Fact]
        public void Create_ShouldRejectEmptyAnalysisAttemptId()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(() =>
                AnalysisStep.Create(
                    Guid.Empty,
                    "Análise",
                    "Descrição",
                    1));

            // Assert
            Assert.Equal("analysisAttemptId", exception.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_ShouldRejectEmptyName(string name)
        {
            // Act
            Assert.Throws<ArgumentException>(() =>
                AnalysisStep.Create(
                    _analysisAttemptId,
                    name,
                    "Descrição",
                    1));
        }

        [Fact]
        public void Create_ShouldRejectNameLongerThan100Characters()
        {
            // Arrange
            var name = new string('a', 101);

            // Act
            Assert.Throws<ArgumentException>(() =>
                AnalysisStep.Create(
                    _analysisAttemptId,
                    name,
                    "Descrição",
                    1));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_ShouldRejectEmptyDescription(string description)
        {
            // Act
            Assert.Throws<ArgumentException>(() =>
                AnalysisStep.Create(
                    _analysisAttemptId,
                    "Análise",
                    description,
                    1));
        }

        [Fact]
        public void Create_ShouldRejectDescriptionLongerThan500Characters()
        {
            // Arrange
            var description = new string('a', 501);

            // Act
            Assert.Throws<ArgumentException>(() =>
                AnalysisStep.Create(
                    _analysisAttemptId,
                    "Análise",
                    description,
                    1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Create_ShouldRejectInvalidOrder(int order)
        {
            // Act
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                AnalysisStep.Create(
                    _analysisAttemptId,
                    "Análise",
                    "Descrição",
                    order));
        }

        [Fact]
        public void Create_ShouldTrimNameAndDescription()
        {
            // Act
            var step = AnalysisStep.Create(
                _analysisAttemptId,
                "  Análise  ",
                "  Descrição da etapa  ",
                1);

            // Assert
            Assert.Equal("Análise", step.Name);
            Assert.Equal("Descrição da etapa", step.Description);
        }

        [Fact]
        public void Start_ShouldChangeStatusToRunning()
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;

            // Act
            step.Start(startedAt);

            // Assert
            Assert.Equal(AnalysisStepStatus.Running, step.Status);
            Assert.Equal(startedAt, step.StartedAt);
        }

        [Fact]
        public void Start_ShouldRejectStepThatIsNotPending()
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;

            step.Start(startedAt);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                step.Start(startedAt.AddMinutes(1)));
        }

        [Fact]
        public void Complete_ShouldChangeStatusToCompleted()
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;
            var completedAt = startedAt.AddMinutes(2);

            step.Start(startedAt);

            // Act
            step.Complete(completedAt);

            // Assert
            Assert.Equal(AnalysisStepStatus.Completed, step.Status);
            Assert.Equal(completedAt, step.CompletedAt);
        }

        [Fact]
        public void Complete_ShouldRejectStepThatIsNotRunning()
        {
            // Arrange
            var step = CreateStep();

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                step.Complete(DateTimeOffset.UtcNow));
        }

        [Fact]
        public void Complete_ShouldRejectDateBeforeStart()
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;

            step.Start(startedAt);

            // Act
            Assert.Throws<ArgumentException>(() =>
                step.Complete(startedAt.AddMinutes(-1)));
        }

        [Fact]
        public void MarkAsFailed_ShouldChangeStatusToFailed()
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;
            var failedAt = startedAt.AddMinutes(2);

            step.Start(startedAt);

            // Act
            step.MarkAsFailed(
                "Falha durante a análise.",
                failedAt);

            // Assert
            Assert.Equal(AnalysisStepStatus.Failed, step.Status);
            Assert.Equal("Falha durante a análise.", step.FailureReason);
            Assert.Equal(failedAt, step.CompletedAt);
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectStepThatIsNotRunning()
        {
            // Arrange
            var step = CreateStep();

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                step.MarkAsFailed(
                    "Falha.",
                    DateTimeOffset.UtcNow));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void MarkAsFailed_ShouldRejectEmptyFailureReason(
            string failureReason)
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;

            step.Start(startedAt);

            // Act
            Assert.Throws<ArgumentException>(() =>
                step.MarkAsFailed(
                    failureReason,
                    startedAt.AddMinutes(1)));
        }

        [Fact]
        public void MarkAsFailed_ShouldRejectFailureReasonLongerThan2000Characters()
        {
            // Arrange
            var step = CreateStep();
            var startedAt = DateTimeOffset.UtcNow;
            var failureReason = new string('a', 2001);

            step.Start(startedAt);

            // Act
            Assert.Throws<ArgumentException>(() =>
                step.MarkAsFailed(
                    failureReason,
                    startedAt.AddMinutes(1)));
        }

        [Fact]
        public void MarkAsSkipped_ShouldChangeStatusToSkipped()
        {
            // Arrange
            var step = CreateStep();
            var skippedAt = DateTimeOffset.UtcNow;

            // Act
            step.MarkAsSkipped(skippedAt);

            // Assert
            Assert.Equal(AnalysisStepStatus.Skipped, step.Status);
            Assert.Equal(skippedAt, step.CompletedAt);
        }

        [Fact]
        public void MarkAsSkipped_ShouldRejectStepThatIsNotPending()
        {
            // Arrange
            var step = CreateStep();
            step.Start(DateTimeOffset.UtcNow);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                step.MarkAsSkipped(DateTimeOffset.UtcNow.AddMinutes(1)));
        }
    }
}
