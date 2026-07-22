using ChatApp.Application.Conversations.Commands.CreateConversation;
using ChatApp.WebApi.Authentication;
using ChatApp.WebApi.Endpoints.Conversations.Show;
using FastEndpoints;

namespace ChatApp.WebApi.Endpoints.Conversations.Store;

public sealed class StoreConversationEndpoint
    : Endpoint<StoreConversationRequest, ConversationResponse>
{
    public override void Configure()
    {
        Post("/");
        Group<ConversationsGroup>();
        EnableAntiforgery();
        Summary(summary =>
        {
            summary.Summary = "Create a conversation";
            summary.Description = "Creates a direct or group conversation and adds the creator as a participant.";
            summary.Response<ConversationResponse>(StatusCodes.Status201Created, "Conversation created.");
        });
    }

    public override async Task HandleAsync(
        StoreConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.User.TryGetUserId(out var userId))
        {
            await Send.UnauthorizedAsync(cancellationToken);
            return;
        }

        if (request.ParticipantIds.Contains(userId))
        {
            AddError(
                request => request.ParticipantIds,
                "Participant ids must not contain the authenticated user id.");
            await Send.ErrorsAsync(StatusCodes.Status400BadRequest, cancellationToken);
            return;
        }

        var result = await new CreateConversationCommand(
                request.Type,
                userId,
                request.Name,
                request.ParticipantIds)
            .ExecuteAsync(cancellationToken);

        var response = new ConversationResponse(
            result.Id,
            result.Name,
            result.Type,
            result.CreatorId,
            ConversationResponseMapper.MapParticipants(result.Participants),
            null,
            null,
            result.CreatedAt,
            result.CreatedAt);

        await Send.CreatedAtAsync<ShowConversationEndpoint>(
            new { conversationId = result.Id },
            response,
            cancellation: cancellationToken);
    }
}
