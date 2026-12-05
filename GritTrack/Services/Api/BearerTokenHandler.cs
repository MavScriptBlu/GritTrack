using System.Net.Http.Headers;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// Sits in the HttpClient's pipeline and adds "Authorization: Bearer &lt;token&gt;" to every request once you're signed in.
    /// reads (GET) still work without it, because browsing is public.
    /// </summary>
    // a write with no token goes out anyway: the server answers 401 and the
    // app sends the user to log in (see AuthService.RunWriteAsync)
    public class BearerTokenHandler : DelegatingHandler
    {
        private readonly IAuthService _authService;

        /// <summary>Dependency injection hands over the auth service, so this can grab the current token.</summary>
        public BearerTokenHandler(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Tacks the token onto the request (when there is one), then sends it on its way.</summary>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? token = await _authService.GetTokenAsync();
            if (token is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
