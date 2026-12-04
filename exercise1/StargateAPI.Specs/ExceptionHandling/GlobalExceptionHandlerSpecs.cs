using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using StargateAPI.Controllers;
using StargateAPI.ExceptionHandling;

namespace StargateAPI.Specs.ExceptionHandling;

public sealed class GlobalExceptionHandlerSpecs
{
    private readonly GlobalExceptionHandler handler = new(NullLogger<GlobalExceptionHandler>.Instance);

    [Fact]
    public async Task Responds_with_the_status_code_and_message_of_a_bad_http_request_exception()
    {
        HttpContext context = CreateContext();

        await handler.TryHandleAsync(
            context, new BadHttpRequestException("Person not found", StatusCodes.Status404NotFound), CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        BaseResponse body = ReadBody(context);
        Assert.False(body.Success);
        Assert.Equal("Person not found", body.Message);
        Assert.Equal(StatusCodes.Status404NotFound, body.ResponseCode);
    }

    [Fact]
    public async Task Responds_with_bad_request_when_the_exception_has_no_status_code()
    {
        HttpContext context = CreateContext();

        await handler.TryHandleAsync(context, new BadHttpRequestException("Bad Request"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(StatusCodes.Status400BadRequest, ReadBody(context).ResponseCode);
    }

    [Fact]
    public async Task Responds_with_a_server_error_without_exposing_an_unexpected_exception()
    {
        HttpContext context = CreateContext();

        await handler.TryHandleAsync(
            context, new InvalidOperationException("Connection string contains secrets"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        BaseResponse body = ReadBody(context);
        Assert.False(body.Success);
        Assert.Equal("An unexpected error occurred", body.Message);
        Assert.Equal(StatusCodes.Status500InternalServerError, body.ResponseCode);
    }

    [Fact]
    public async Task Writes_the_response_as_json()
    {
        HttpContext context = CreateContext();

        await handler.TryHandleAsync(context, new BadHttpRequestException("Bad Request"), CancellationToken.None);

        Assert.StartsWith("application/json", context.Response.ContentType);
    }

    [Fact]
    public async Task Reports_every_exception_as_handled()
    {
        bool handled = await handler.TryHandleAsync(
            CreateContext(), new InvalidOperationException("Anything"), CancellationToken.None);

        Assert.True(handled);
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static BaseResponse ReadBody(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return JsonSerializer.Deserialize<BaseResponse>(context.Response.Body, JsonSerializerOptions.Web)!;
    }
}
