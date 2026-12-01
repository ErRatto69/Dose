using Dose.Application.Features.Parties.Dtos;
using Dose.Domain.Common;
using FluentValidation;

namespace Dose.Application.Features.Parties.Commands;

public class CreatePartyRequestValidator : AbstractValidator<CreatePartyRequestDto>
{
    public CreatePartyRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Party name is required.")
            .MaximumLength(100).WithMessage("Party name must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(400).WithMessage("Description must not exceed 400 characters.");

        RuleFor(x => x.MaxParticipants)
            .InclusiveBetween(2, 200)
            .When(x => x.MaxParticipants.HasValue)
            .WithMessage("Max participants must be between 2 and 200.");
    }
}

public class UpdatePartyRequestValidator : AbstractValidator<UpdatePartyRequestDto>
{
    public UpdatePartyRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Party name is required.")
            .MaximumLength(100).WithMessage("Party name must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(400).WithMessage("Description must not exceed 400 characters.");
    }
}

public class JoinPartyByCodeRequestValidator : AbstractValidator<JoinPartyByCodeRequestDto>
{
    public JoinPartyByCodeRequestValidator()
    {
        RuleFor(x => x.InviteCode)
            .NotEmpty().WithMessage("Invite code is required.")
            .MaximumLength(32).WithMessage("Invite code is too long.")
            .Must(code => FriendCodeGenerator.NormalizeAndFormat(code) is not null)
            .WithMessage("Invite code format is invalid.");
    }
}
