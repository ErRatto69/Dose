using Dose.Application.Features.BatchPlanner.Dtos;
using FluentValidation;

namespace Dose.Application.Features.BatchPlanner.Commands;

public class BatchRecommendRequestValidator : AbstractValidator<BatchRecommendRequestDto>
{
    public BatchRecommendRequestValidator()
    {
        RuleFor(x => x.Headcount)
            .InclusiveBetween(2, 50)
            .WithMessage("Group headcount must be between 2 and 50.");

        RuleFor(x => x.FriendUserIds)
            .NotEmpty()
            .When(x => x.Mode == BatchMode.Friends)
            .WithMessage("Select at least one accepted friend for Friends mode.");

        RuleFor(x => x.FriendUserIds)
            .Must(ids => ids == null || ids.Count <= 20)
            .WithMessage("You can analyze at most 20 friends per batch.");
    }
}
