
using CarsShop.Db.Models;
using CarsShop.Dto.RequestsDto.Login;
using CarsShop.Dto.Responses.API;
using CarsShop.Interfeces.Services;
using CarsShop.Models.Requests;
using CarsShop.Services.Auth;
using CarsShop.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IDGCoreWebAPI.Extensions;

namespace IDGCoreWebAPI.Controllers
{
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;
        private readonly IJwtService _jwtService;
        private readonly IWebHostEnvironment _environment;

        public AuthController(
            ILogger<AuthController> logger,
            IAuthService authService,
            IRefreshTokenService refreshTokenService)
        {
            _logger = logger;
            _authService = authService;
        }

        // REGISTER
        [HttpPost("register")]
        public async Task<IActionResult> Register(
            [FromBody] RegisterUiDto request)
        {
            if (request == null)
                return BadRequest("Invalid data");

            var blRequest = new RegisterBl
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Password = request.Password,
                BirthDate = request.BirthDate,
                Phone = request.Phone,
                RoleId = request.RoleId
            };

            var result = await _authService.RegisterAsync(blRequest);

            if (!result)
                return BadRequest("Email already exists");

            return Ok(APIResponse.CreateOKWithData(
                "User registered successfully"));
        }

        // LOGIN
        [HttpPost("login")]
        public async Task<ActionResult<APIResponse>> Login(
            [FromBody] LoginUiDto request)
        {
            if (request == null)
            {
                return BadRequest(
                    APIResponse.CreateBadWithMessage<string>(
                        "Invalid data"));
            }

            var serviceModel = LoginUiDto.ConvertToServiceLogin(request);

            var authResponse = await _authService.LoginAsync(serviceModel);

            if (!authResponse.Success)
            {
                return BadRequest(
                    APIResponse.CreateBadWithMessage<string>(
                        authResponse.Message));
            }


            var refreshToken = await _authService.CreateRefreshToeknAsync(authResponse.UserId);


            //SetRefreshTokenCookie(refreshToken);
            Response.SetRefreshTokenCookie(refreshToken, Request.IsHttps);


            return Ok(APIResponse.CreateOKWithData(authResponse));
        }

        // REFRESH ACCESS TOKEN
        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken =
                Request.Cookies["refreshToken"];

            if (string.IsNullOrEmpty(refreshToken))
                return Unauthorized();

            var refreshTokenResult = await _authService.RefreshToken(refreshToken);

            if (refreshTokenResult.IsOK == false)
                return Unauthorized();

            Response.SetRefreshTokenCookie(
            refreshTokenResult.RefreshToken,
            Request.IsHttps);

            return Ok(new { token = refreshTokenResult.AccessToken });


        }
    }
}
