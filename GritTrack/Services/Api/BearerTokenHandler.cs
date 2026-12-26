using System.Net.Http.Headers;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// Sits in the HttpClient's pipeline and adds "Authorization: Bearer &lt;token&gt;" to every request once signed in.
    /// it also makes sure a request that belongs to one account never goes out with somebody else's token.
    /// </summary>
    // a request with no token goes out anyway: the server answers 401 and the
    // app sends the user to log in (see AuthService.RunWriteAsync)
    public class BearerTokenHandler : DelegatingHandler
    {
        /// <summary>The tag on a request that says whose it is. ApiCourseRepository puts it on.</summary>
        public static readonly HttpRequestOptionsKey<Guid?> AccountIdKey = new("GritTrackAccountId");

        private readonly IAuthService _authService;

        /// <summary>Dependency injection hands over the auth service, so this can grab the current token.</summary>
        public BearerTokenHandler(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Tacks the token onto the request (when there is one), then sends it on its way.</summary>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // someone signed out (and maybe someone else signed in) while this was on its way out.
            // stop here, or my waiting changes could land in their account
            if (request.Options.TryGetValue(AccountIdKey, out Guid? accountId) && accountId != _authService.AccountId)
                throw new LoginCancelledException();

            string? token = await _authService.GetTokenAsync();
            if (token is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
