using Resend;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Shopify", policy =>
    {
        policy
            .WithOrigins(
                "https://bumvar.com",
                "https://www.bumvar.com",
                "https://newprojectdeal.myshopify.com"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddOptions();
builder.Services.AddHttpClient<ResendClient>();
builder.Services.Configure<ResendClientOptions>(options =>
{
    options.ApiToken = builder.Configuration["Resend:ApiKey"]!;
});
builder.Services.AddTransient<IResend, ResendClient>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Shopify");

app.MapPost("/api/blueprint-booking", async (
    BlueprintBookingRequest request,
    IResend resend) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerEmail))
        return Results.BadRequest("Customer email is required.");

    var selectionsHtml = string.Join("", request.Selections.Select(x => $"<li>{System.Net.WebUtility.HtmlEncode(x)}</li>"));

    await resend.EmailSendAsync(new EmailMessage
    {
        From = "Bumvar <blueprints@bumvar.com>",
        To = ["office@bumvar.com"],
        Subject = "New Blueprint Request",
        HtmlBody = $"""
            <h2>New Blueprint Request</h2>
            <p><strong>Name:</strong> {request.CustomerName}</p>
            <p><strong>Email:</strong> {request.CustomerEmail}</p>
            <p><strong>Phone:</strong> {request.Phone}</p>
            <p><strong>Message:</strong> {request.Message}</p>
            <h3>Selected Items</h3>
            <ul>{selectionsHtml}</ul>
        """
    });

    await resend.EmailSendAsync(new EmailMessage
    {
        From = "Bumvar <blueprints@bumvar.com>",
        To = [request.CustomerEmail],
        Subject = "We received your blueprint request",
        HtmlBody = $"""
            <h2>Thank you, {request.CustomerName}</h2>
            <p>We received your request. Our team will contact you shortly.</p>
            <p>Bumvar Team</p>
        """
    });

    return Results.Ok(new { success = true });
});

app.MapGet("/test-email", async (IResend resend) =>
{
    await resend.EmailSendAsync(new EmailMessage
    {
        From = "Bumvar <blueprints@bumvar.com>",
        To = ["office@bumvar.com"],
        Subject = "Resend Test",
        HtmlBody = "<h1>It works!</h1>"
    });

    return Results.Ok();
});

app.Run();

public record BlueprintBookingRequest(
    string CustomerName,
    string CustomerEmail,
    string? Phone,
    string? Message,
    string[] Selections
);