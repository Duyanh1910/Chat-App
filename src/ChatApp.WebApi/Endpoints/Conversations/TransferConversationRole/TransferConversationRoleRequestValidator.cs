using ChatApp.Domain.Enums;
using FastEndpoints;
using FluentValidation;

namespace ChatApp.WebApi.Endpoints.Conversations.TransferConversationRole;

public sealed class TransferConversationRoleRequestValidator : Validator<TransferConversationRoleRequest>
{
    public TransferConversationRoleRequestValidator()
    {
        RuleFor(request => request.ConversationId)
            .NotEmpty();

        RuleFor(request => request.TargetUserId)
            .NotEmpty();

        RuleFor(request => request.Role)
            .IsInEnum();
    }
}
