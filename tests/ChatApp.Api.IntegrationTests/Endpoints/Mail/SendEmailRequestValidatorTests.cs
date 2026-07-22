using ChatApp.WebApi.Endpoints.Mail;

namespace ChatApp.Api.IntegrationTests.Endpoints.Mail;

public sealed class SendEmailRequestValidatorTests
{
    private readonly SendEmailRequestValidator _validator = new();

    [Fact]
    public void Validate_WithRecipientSubjectAndBody_IsValid()
    {
        var request = new SendEmailRequest
        {
            RecipientEmail = "recipient@example.com",
            Subject = "Welcome",
            HtmlBody = "<p>Welcome to ChatApp.</p>"
        };

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithInvalidRecipientEmail_IsInvalid()
    {
        var request = new SendEmailRequest
        {
            RecipientEmail = "invalid-email",
            Subject = "Welcome",
            HtmlBody = "<p>Welcome to ChatApp.</p>"
        };

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }
}
