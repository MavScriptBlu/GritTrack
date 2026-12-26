using System.Net;
using System.Text.Json;

namespace GritTrack.Services.Api
{
    /// <summary>
    /// Turns a failed HTTP answer into one of our own exceptions, and wraps the
    /// "couldn't reach the server" cases. shared by the course and login calls.
    /// </summary>
    public static class ApiResponseReader
    {
        // /* ---------- setup ---------- */

        /// <summary>JSON settings that match the API (camelCase names, the web defaults).</summary>
        public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        // /* ---------- sending ---------- */

        /// <summary>
        /// Sends the request. a dead network, a refused connection or a timeout
        /// all become the same friendly ApiUnreachableException (a kind of ApiRequestException).
        /// </summary>
        public static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage request)
        {
            try
            {
                return await client.SendAsync(request);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                throw new ApiUnreachableException("Couldn't reach the GritTrack server. Check that the API is running and try again.");
            }
        }

        // /* ---------- reading the answer ---------- */

        /// <summary>Does nothing for a 2xx answer, otherwise throws the matching exception.</summary>
        public static async Task EnsureSuccessAsync(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return;

            switch (response.StatusCode)
            {
                case HttpStatusCode.Unauthorized:
                    throw new AuthenticationRequiredException();

                case HttpStatusCode.BadRequest:
                    throw new ApiValidationException(await ReadProblemMessagesAsync(response, "Some of what you typed isn't valid."));

                case HttpStatusCode.Conflict:
                    throw new ApiValidationException(await ReadProblemMessagesAsync(response, "That course code is already in use."));

                case HttpStatusCode.TooManyRequests:
                    throw new ApiRequestException("That's a lot of tries in a row. Wait a minute, then try again.");

                case HttpStatusCode.NotFound:
                    throw new ApiNotFoundException("That course no longer exists. Pull down to refresh the list.");

                default:
                    throw new ApiRequestException($"The server had a problem (error {(int)response.StatusCode}). Try again in a moment.");
            }
        }

        /// <summary>
        /// Reads the ProblemDetails body. a 400 has an "errors" object (field name
        /// to a list of messages); a 409 has a "detail" sentence.
        /// </summary>
        private static async Task<IReadOnlyList<string>> ReadProblemMessagesAsync(HttpResponseMessage response, string fallbackMessage)
        {
            try
            {
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                List<string> messages = new List<string>();

                if (document.RootElement.TryGetProperty("errors", out JsonElement errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    foreach (JsonProperty field in errors.EnumerateObject())
                    {
                        foreach (JsonElement message in field.Value.EnumerateArray())
                        {
                            string? text = message.GetString();
                            if (!string.IsNullOrWhiteSpace(text))
                                messages.Add(text);
                        }
                    }
                }

                if (messages.Count == 0 && document.RootElement.TryGetProperty("detail", out JsonElement detail))
                {
                    string? text = detail.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                        messages.Add(text);
                }

                if (messages.Count > 0)
                    return messages;
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                // the body wasn't the shape we expected: fall through to the generic line
            }

            return new[] { fallbackMessage };
        }
    }
}
