using System.Net;
using Microsoft.AspNetCore.Mvc;
using StargateAPI.Controllers;

namespace StargateAPI.Specs.Controllers;

public sealed class ControllerBaseExtensionsSpecs
{
    [Fact]
    public void Uses_the_response_code_as_the_http_status_and_the_response_as_the_body()
    {
        var response = new BaseResponse
        {
            Success = false,
            Message = "Not found",
            ResponseCode = (int)HttpStatusCode.NotFound
        };

        IActionResult actionResult = new AnyController().GetResponse(response);

        ObjectResult objectResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(404, objectResult.StatusCode);
        Assert.Same(response, objectResult.Value);
    }

    [Fact]
    public void Defaults_to_a_successful_ok_response()
    {
        var response = new BaseResponse();

        Assert.True(response.Success);
        Assert.Equal("Successful", response.Message);
        Assert.Equal(200, response.ResponseCode);
    }

    private sealed class AnyController : ControllerBase
    {
    }
}
