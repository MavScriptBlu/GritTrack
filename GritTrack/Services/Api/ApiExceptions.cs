namespace GritTrack.Services.Api
{
    // the ways talking to the API can go wrong. each one carries a message that
    // is safe to show on screen as is, so a PageModel never has to look at
    // HTTP status codes itself

    /// <summary>
    /// The server couldn't be reached, timed out, or answered with an error we
    /// can't do anything about. "Try Again" is the right response.
    /// </summary>
    public class ApiRequestException : Exception
    {
        /// <summary>Takes the message that's safe to show on screen.</summary>
        public ApiRequestException(string message) : base(message) { }
    }

    /// <summary>
    /// The server never answered: no network, API not running, or a timeout.
    /// offline mode catches this one and saves the change on the phone instead.
    /// </summary>
    public class ApiUnreachableException : ApiRequestException
    {
        /// <summary>Takes the message that's safe to show on screen.</summary>
        public ApiUnreachableException(string message) : base(message) { }
    }

    /// <summary>The server answered 404: that course is gone.</summary>
    public class ApiNotFoundException : ApiRequestException
    {
        /// <summary>Takes the message that's safe to show on screen.</summary>
        public ApiNotFoundException(string message) : base(message) { }
    }

    /// <summary>
    /// The server said the data was no good: 400 (a field rule broke) or 409
    /// (that course code is taken). Messages is one friendly line per problem.
    /// </summary>
    public class ApiValidationException : ApiRequestException
    {
        /// <summary>Takes the problem lines and joins them into one message too.</summary>
        public ApiValidationException(IReadOnlyList<string> messages)
            : base(string.Join(Environment.NewLine, messages))
        {
            Messages = messages;
        }

        /// <summary>One friendly line per problem the server found.</summary>
        public IReadOnlyList<string> Messages { get; }
    }

    /// <summary>The server answered 401: this needs a login (or the token ran out).</summary>
    public class AuthenticationRequiredException : Exception
    {
        /// <summary>Comes with a ready-made "sign in" message.</summary>
        public AuthenticationRequiredException() : base("Sign in to see and change your courses.") { }
    }

    /// <summary>The login page was closed without signing in.</summary>
    public class LoginCancelledException : Exception
    {
        /// <summary>Comes with a ready-made "sign in is needed" message.</summary>
        public LoginCancelledException() : base("Sign in is needed to save changes.") { }
    }
}
