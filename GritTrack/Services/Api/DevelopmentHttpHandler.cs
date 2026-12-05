using System.Net.Security;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// Builds the HttpClientHandler for talking to the local API. in DEBUG builds only, it trusts
    /// the self-signed localhost certificate. release builds keep the normal checks.
    /// </summary>
    // the API's https certificate is a self-signed development one. Windows
    // trusts it after "dotnet dev-certs https --trust", but the Android emulator
    // and iOS simulator never will, so in DEBUG builds only we accept a
    // certificate issued to localhost
    // (this is the pattern from the Microsoft Learn local web services article)
    public static class DevelopmentHttpHandler
    {
        /// <summary>Makes a fresh handler, with the localhost certificate pass turned on in DEBUG builds.</summary>
        public static HttpClientHandler Create()
        {
            HttpClientHandler handler = new HttpClientHandler();

#if DEBUG
            handler.ServerCertificateCustomValidationCallback = (message, certificate, chain, errors) =>
            {
                if (certificate is not null && certificate.Issuer.Equals("CN=localhost"))
                    return true;

                return errors == SslPolicyErrors.None;
            };
#endif

            return handler;
        }
    }
}
