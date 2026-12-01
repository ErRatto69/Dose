using Dose.Domain.Common;
using Dose.Application.Features.Friends.Dtos;
using FluentValidation;

namespace Dose.Application.Features.Friends.Commands;

public class SendFriendRequestByCodeValidator : AbstractValidator<SendFriendRequestByCodeDto>
{
    public SendFriendRequestByCodeValidator()
    {
        RuleFor(x => x.FriendCode)
            .NotEmpty().WithMessage("Friend code is required.")
            .MaximumLength(32).WithMessage("Friend code is too long.")
            .Must(code => FriendCodeGenerator.NormalizeAndFormat(code) is not null)
            .WithMessage("Friend code format is invalid.");
    }
}
