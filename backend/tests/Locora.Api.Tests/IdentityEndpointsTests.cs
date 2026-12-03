using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Locora.Identity.Application.Features.Auth.Dtos;
using Locora.Identity.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Locora.Api.Tests;

public sealed class IdentityEndpointsTests : IDisposable
{
    private readonly IdentityApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record RegisterBody(string Email, string Password, string? DisplayName = null, string Role = "customer");

    private sealed record LoginBody(string Email, string Password);

    [Fact]
    public async Task Register_creates_customer_and_returns_bearer_token()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("cara@register.test", "sup3rs3cret!", "Cara"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AuthResponseDto? auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        Assert.Equal("Bearer", auth.TokenType);
        Assert.NotEqual(Guid.Empty, auth.UserId);
        Assert.Equal("cara@register.test", auth.Email);
        Assert.Equal("customer", Assert.Single(auth.Roles));
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.True(auth.ExpiresInSeconds > 0);
    }

    [Fact]
    public async Task Register_mints_a_token_for_the_new_account()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("claims@register.test", "sup3rs3cret!", "Clair"));

        AuthResponseDto? auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        JwtSecurityToken token = handler.ReadJwtToken(auth.AccessToken);

        Assert.Equal(auth.UserId.ToString(), token.Subject);
        Assert.Equal("customer", token.Claims.Single(claim => claim.Type == "role").Value);
        Assert.Equal("claims@register.test", token.Claims.Single(claim => claim.Type == "email").Value);
        Assert.Equal(TestAuth.Issuer, token.Issuer);
        Assert.Equal(TestAuth.Audience, token.Audiences.Single());
    }

    [Theory]
    [InlineData("merchant")]
    [InlineData("courier")]
    [InlineData("admin")]
    public async Task Register_supports_every_account_role(string role)
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody($"{role}@register.test", "sup3rs3cret!", role, role));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AuthResponseDto? auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        Assert.Equal(role, Assert.Single(auth.Roles));
    }

    [Fact]
    public async Task Register_rejects_unknown_roles()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("driver@register.test", "sup3rs3cret!", "Dee", "driver"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_duplicate_emails()
    {
        HttpClient client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/identity/auth/register", new RegisterBody("dupe@register.test", "sup3rs3cret!"));

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("dupe@register.test", "another-pass-1"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("auth.email_taken", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Register_treats_email_case_insensitively()
    {
        HttpClient client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/identity/auth/register", new RegisterBody("Owner@Shop.test", "sup3rs3cret!"));

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("owner@shop.test", "sup3rs3cret!"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_token_for_valid_credentials()
    {
        HttpClient client = _factory.CreateClient();
        AuthResponseDto registered = await RegisterAsync("login@register.test");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/login",
            new LoginBody("login@register.test", "sup3rs3cret!"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AuthResponseDto? auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        Assert.Equal(registered.UserId, auth.UserId);
        Assert.Equal("customer", Assert.Single(auth.Roles));
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
    }

    [Fact]
    public async Task Login_accepts_different_email_casing()
    {
        HttpClient client = _factory.CreateClient();
        AuthResponseDto registered = await RegisterAsync("Diner@Test.test");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/login",
            new LoginBody("diner@test.test", "sup3rs3cret!"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AuthResponseDto? auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.Equal(registered.UserId, auth!.UserId);
    }

    [Fact]
    public async Task Login_rejects_wrong_passwords()
    {
        HttpClient client = _factory.CreateClient();
        await RegisterAsync("guarded@register.test");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/login",
            new LoginBody("guarded@register.test", "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("auth.invalid_credentials", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Login_does_not_reveal_unknown_accounts()
    {
        HttpClient client = _factory.CreateClient();
        await RegisterAsync("known@register.test");

        HttpResponseMessage wrongPassword = await client.PostAsJsonAsync(
            "/api/identity/auth/login",
            new LoginBody("known@register.test", "wrong-password"));
        HttpResponseMessage unknownEmail = await client.PostAsJsonAsync(
            "/api/identity/auth/login",
            new LoginBody("ghost@register.test", "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        ProblemDetails? wrongProblem = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        ProblemDetails? unknownProblem = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(wrongProblem?.Extensions["code"]?.ToString(), unknownProblem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Register_rejects_malformed_emails()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("not-an-email", "sup3rs3cret!"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_short_passwords()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody("weak@register.test", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_rejects_malformed_requests()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/login",
            new LoginBody("nope", "sup3rs3cret!"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_requires_an_authenticated_caller()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync("/api/identity/auth/logout", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_succeeds_for_authenticated_callers()
    {
        // Access tokens are self-contained JWTs, so sign-out completes client-side by
        // discarding the token; the endpoint acknowledges it for authenticated callers.
        AuthResponseDto auth = await RegisterAsync("leaver@register.test");
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        HttpResponseMessage response = await client.PostAsync("/api/identity/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Identity_issued_tokens_grant_access_to_the_order_service()
    {
        AuthResponseDto auth = await RegisterAsync("shopper@register.test");

        using OrderApiFactory orders = new();
        HttpClient client = orders.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        HttpResponseMessage response = await client.GetAsync("/api/cart");

        // Authenticated: an empty cart is 204, where an anonymous caller gets 401.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Identity_issued_tokens_grant_access_to_the_delivery_service()
    {
        AuthResponseDto auth = await RegisterAsync("rider@register.test", "courier");

        using DeliveryApiFactory deliveries = new();
        HttpClient client = deliveries.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        HttpResponseMessage response = await client.GetAsync("/api/couriers/me");

        // Authenticated but no courier profile yet: 404, where an anonymous caller gets 401.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<AuthResponseDto> RegisterAsync(string email, string role = "customer")
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/identity/auth/register",
            new RegisterBody(email, "sup3rs3cret!", null, role));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AuthResponseDto? auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        return auth;
    }
}

public sealed class IdentityApiFactory : ApiFactory<Identity.API.IdentityApiMarker, IdentityDbContext>
{
}
