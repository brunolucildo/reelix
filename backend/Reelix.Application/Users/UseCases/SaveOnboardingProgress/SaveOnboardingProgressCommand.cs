namespace Reelix.Application.Users;

public sealed record SaveOnboardingProgressCommand(Guid SubjectId, OnboardingProgress Progress);
