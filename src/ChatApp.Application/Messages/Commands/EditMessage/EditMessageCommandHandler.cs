using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Common.Interfaces;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Messages.Commands.EditMessage;

public sealed class EditMessageCommandHandler(IApplicationDbContext db)
    : ICommandHandler<EditMessageCommand,EditMessageResult>
{
    public async Task<EditMessageResult> ExecuteAsync(EditMessageCommand command, CancellationToken ct)
    {
        var message = await db.Messages
            .Where(x => x.ConversationId == command.ConversationId
                        && x.Id == command.MessageId).SingleOrDefaultAsync(ct);

        if (message is null)
        {
            throw new ResourceNotFoundException("Message not found");
        }

        message.EditContent(command.Content);

        await db.SaveChangesAsync(ct);
        
        return new EditMessageResult(command.ConversationId, command.MessageId,command.Content);
    }
}