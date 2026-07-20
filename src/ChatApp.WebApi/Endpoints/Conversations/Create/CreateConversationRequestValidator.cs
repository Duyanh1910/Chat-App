using ChatApp.Domain.Entities;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.Create;

public sealed class CreateConversationRequestValidator : Validator<CreateConversationRequest>
{
    public CreateConversationRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Type)
            .IsInEnum();

        RuleFor(request => request.Name)
            .MaximumLength(Conversation.NameMaxLength);

        RuleFor(request => request.Name)
            .NotEmpty()
            .When(request => request.Type == ConversationType.Group)
            .WithMessage("A group conversation must have a name.");

        RuleFor(request => request.ParticipantIds)
            .NotNull()
            .NotEmpty();

        RuleForEach(request => request.ParticipantIds)
            .NotEmpty()
            .When(request => request.ParticipantIds is not null);

        RuleFor(request => request.ParticipantIds)
            .Must(participantIds => participantIds.Distinct().Count() == participantIds.Count)
            .When(request => request.ParticipantIds is not null)
            .WithMessage("Participant ids must be unique.");

        RuleFor(request => request.ParticipantIds)
            .Must(participantIds => participantIds.Count == 1)
            .When(request =>
                request.Type == ConversationType.Direct &&
                request.ParticipantIds is not null)
            .WithMessage("A direct conversation must have exactly one participant besides the creator.");

        RuleFor(request => request.ParticipantIds)
            .Must(participantIds => participantIds.Count >= 2)
            .When(request =>
                request.Type == ConversationType.Group &&
                request.ParticipantIds is not null)
            .WithMessage("A group conversation must have at least two participants besides the creator.");
    }
}
